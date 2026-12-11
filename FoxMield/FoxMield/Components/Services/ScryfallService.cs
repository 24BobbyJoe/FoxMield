using System.Collections.Concurrent;
using System.Text.Json;
using System.Net;
using System.Net.Http.Json;
using FoxMield.Components.Models;

namespace FoxMield.Components.Services
{
    public class ScryfallService
    {
        private readonly HttpClient _http;

        private static readonly SemaphoreSlim RequestGate = new(1, 1);

        private static DateTimeOffset nextRequestAt =
            DateTimeOffset.MinValue;

        private static readonly ConcurrentDictionary<
            string,
            (DateTimeOffset Expires, List<string> Names)> SearchCache =
            new(StringComparer.OrdinalIgnoreCase);

        private static readonly ConcurrentDictionary<
            string,
            (DateTimeOffset Expires, List<Card> Cards)> CardSearchCache =
            new(StringComparer.OrdinalIgnoreCase);

        private static readonly ConcurrentDictionary<
            Guid,
            (DateTimeOffset Expires, Card Card)> CardCache = new();

        private static readonly ConcurrentDictionary<
            string,
            (DateTimeOffset Expires, Card Card)> CardNameCache =
            new(StringComparer.OrdinalIgnoreCase);

        public ScryfallService(HttpClient http)
        {
            _http = http;
        }

        private static async Task<HttpResponseMessage> SendLimitedAsync(
            Func<Task<HttpResponseMessage>> request)
        {
            await RequestGate.WaitAsync();

            try
            {
                TimeSpan remaining =
                    nextRequestAt - DateTimeOffset.UtcNow;

                if (remaining > TimeSpan.Zero)
                {
                    await Task.Delay(remaining);
                }

                nextRequestAt =
                    DateTimeOffset.UtcNow.AddMilliseconds(600);

                return await request();
            }
            finally
            {
                RequestGate.Release();
            }
        }

        public async Task<List<Card>> GetCardsByNames(
            List<string> names)
        {
            var results = new List<Card>();

            var missingNames = new List<string>();

            var uniqueNames = names
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => name.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (string name in uniqueNames)
            {
                if (TryGetCachedCardByName(name, out var cachedCard))
                {
                    results.Add(cachedCard);
                }
                else
                {
                    missingNames.Add(name);
                }
            }

            if (missingNames.Count == 0)
            {
                return results
                    .DistinctBy(card => card.Id)
                    .ToList();
            }

            var identifiers = missingNames
                .Select(name => new Dictionary<string, string>
                {
                    ["name"] = name
                })
                .ToList();

            var fetchedCards =
                await GetCardCollectionAsync(identifiers);

            foreach (string name in missingNames)
            {
                Card? card = fetchedCards.FirstOrDefault(candidate =>
                    string.Equals(
                        candidate.Name,
                        name,
                        StringComparison.OrdinalIgnoreCase));

                card ??= fetchedCards.FirstOrDefault(candidate =>
                    candidate.Faces.Any(face =>
                        string.Equals(
                            face.Name,
                            name,
                            StringComparison.OrdinalIgnoreCase)));

                if (card != null)
                {
                    CacheCardByName(name, card);
                }
            }

            results.AddRange(fetchedCards);

            return results
                .DistinctBy(card => card.Id)
                .ToList();
        }

        public async Task<Card?> GetCardByIdAsync(Guid id)
        {
            if (id == Guid.Empty)
            {
                return null;
            }

            if (CardCache.TryGetValue(id, out var cached) &&
                cached.Expires > DateTimeOffset.UtcNow)
            {
                return cached.Card;
            }

            using var response = await SendLimitedAsync(
                () => _http.GetAsync($"cards/{id}")
            );

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            using var document = JsonDocument.Parse(
                await response.Content.ReadAsStringAsync()
            );

            return ParseCard(document.RootElement);
        }

        public async Task<List<Card>> GetCardsByIdsAsync(
            IEnumerable<Guid> ids)
        {
            var cards = new List<Card>();

            var identifiers =
                new List<Dictionary<string, string>>();

            foreach (Guid id in ids.Distinct())
            {
                if (id == Guid.Empty)
                {
                    continue;
                }

                if (CardCache.TryGetValue(id, out var cached) &&
                    cached.Expires > DateTimeOffset.UtcNow)
                {
                    cards.Add(cached.Card);
                }
                else
                {
                    identifiers.Add(new Dictionary<string, string>
                    {
                        ["id"] = id.ToString()
                    });
                }
            }

            cards.AddRange(
                await GetCardCollectionAsync(identifiers)
            );

            return cards
                .DistinctBy(card => card.Id)
                .ToList();
        }

        public async Task<Card?> GetCardBySetAsync(
            string setCode,
            string collectorNumber)
        {
            if (string.IsNullOrWhiteSpace(setCode) ||
                string.IsNullOrWhiteSpace(collectorNumber))
            {
                return null;
            }

            string url =
                $"cards/{Uri.EscapeDataString(setCode.Trim().ToLowerInvariant())}/" +
                Uri.EscapeDataString(collectorNumber.Trim());

            using var response = await SendLimitedAsync(
                () => _http.GetAsync(url)
            );

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            using var document = JsonDocument.Parse(
                await response.Content.ReadAsStringAsync()
            );

            return ParseCard(document.RootElement);
        }

        private async Task<List<Card>> GetCardCollectionAsync(
            List<Dictionary<string, string>> identifiers)
        {
            var cards = new List<Card>();

            for (int i = 0; i < identifiers.Count; i += 75)
            {
                var batch = identifiers
                    .Skip(i)
                    .Take(75)
                    .ToList();

                using var response = await SendLimitedAsync(
                    () => _http.PostAsJsonAsync(
                        "cards/collection",
                        new { identifiers = batch }
                    )
                );

                response.EnsureSuccessStatusCode();

                using var document = JsonDocument.Parse(
                    await response.Content.ReadAsStringAsync()
                );

                if (document.RootElement.TryGetProperty(
                    "data", out var data))
                {
                    foreach (var item in data.EnumerateArray())
                    {
                        Card card = new()
                        {
                            Id = item.GetProperty("id").GetGuid(),

                            Name = GetString(item, "name"),

                            ManaCost = GetString(item, "mana_cost"),

                            ProducedMana = GetStringArray(item, "produced_mana"),

                            Cmc = item.TryGetProperty("cmc", out var cmc) ? cmc.GetDouble() : 0,

                            TypeLine = GetString(item, "type_line"),

                            Color = string.Join("", GetStringArray(item, "colors")),

                            ColorIdentity = string.Join("", GetStringArray(item, "color_identity")),

                            Keywords = GetStringArray(item, "keywords"),

                            Power = GetNullableString(item, "power"),

                            Toughness = GetNullableString(item, "toughness"),

                            Loyalty = GetNullableString(item, "loyalty"),

                            Rarity = GetString(item, "rarity"),

                            OracleText = GetNullableString(item, "oracle_text"),

                            ImageUris = GetImageUris(item),

                            Legality = item.TryGetProperty("legalities", out var legalities) && legalities.TryGetProperty("commander", out var commander) && commander.GetString() == "legal"
                        };

                        cards.Add(card);
                    }

                    if (i + 75 < identifiers.Count)
                    {
                        await Task.Delay(500);
                    }
                }
            }
            return cards;
        }

        public async Task<List<Card>> SearchCardsAsync(
            string query,
            bool includeAllPrintings = false,
            bool includeExtras = false,
            int maxResults = 100,
            bool useScryfallSyntax = false)
        {
            query = query.Trim();

            if (query.Length < 3 || maxResults <= 0)
            {
                return new List<Card>();
            }

            string cacheKey =
                $"{useScryfallSyntax}|{query}|{includeAllPrintings}|{includeExtras}|{maxResults}";

            if (CardSearchCache.TryGetValue(
                    cacheKey, out var cached) &&
                cached.Expires > DateTimeOffset.UtcNow)
            {
                return cached.Cards.ToList();
            }

            string uniqueness =
                includeAllPrintings ? "prints" : "cards";

            string safeQuery = query
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"");

            string searchQuery = useScryfallSyntax
                ? query
                : $"name:\"{safeQuery}\"";

            string? url =
                "cards/search?q=" +
                Uri.EscapeDataString(searchQuery) +
                $"&unique={uniqueness}" +
                "&order=name" +
                $"&include_extras={includeExtras.ToString().ToLowerInvariant()}";

            var cards = new List<Card>();

            while (!string.IsNullOrWhiteSpace(url) &&
                   cards.Count < maxResults)
            {
                string requestUrl = url;

                using var response = await SendLimitedAsync(
                    () => _http.GetAsync(requestUrl)
                );

                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    break;
                }

                response.EnsureSuccessStatusCode();

                using var document = JsonDocument.Parse(
                    await response.Content.ReadAsStringAsync()
                );

                var root = document.RootElement;

                if (root.TryGetProperty("data", out var data))
                {
                    foreach (var item in data.EnumerateArray())
                    {
                        cards.Add(ParseCard(item));

                        if (cards.Count >= maxResults)
                        {
                            break;
                        }
                    }
                }

                bool hasMore =
                    root.TryGetProperty("has_more", out var more) &&
                    more.ValueKind == JsonValueKind.True;

                url = hasMore
                    ? GetNullableString(root, "next_page")
                    : null;
            }

            cards = cards
                .DistinctBy(card => card.Id)
                .ToList();

            CardSearchCache[cacheKey] = (
                DateTimeOffset.UtcNow.AddHours(24),
                cards
            );

            return cards.ToList();
        }

        public async Task<List<Card>> SearchAdvancedCardsAsync(
            string scryfallQuery,
            bool showAllPrintings = false)
        {
            if (string.IsNullOrWhiteSpace(scryfallQuery))
            {
                return new List<Card>();
            }

            var results = await SearchCardsAsync(
                scryfallQuery,
                includeAllPrintings: showAllPrintings,
                includeExtras: true,
                maxResults: 100,
                useScryfallSyntax: true
            );

            return results
                .OrderBy(card => card.Name)
                .ThenBy(card => card.SetCode)
                .ThenBy(card => card.CollectorNumber)
                .ToList();
        }

        public async Task<List<Card>> GetCardPrintingsAsync(
            string name)
        {
            name = name.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                return new List<Card>();
            }

            var cards = await SearchCardsAsync(
                name,
                includeAllPrintings: true,
                includeExtras: true,
                maxResults: int.MaxValue
            );

            return cards
                .Where(card =>
                    string.Equals(
                        card.Name,
                        name,
                        StringComparison.OrdinalIgnoreCase
                    ) ||
                    card.Faces.Any(face =>
                        string.Equals(
                            face.Name,
                            name,
                            StringComparison.OrdinalIgnoreCase
                        )
                    )
                )
                .ToList();
        }

        public async Task<List<string>> SearchCardNamesAsync(
            string query)
        {
            query = query.Trim();

            if (query.Length < 3)
            {
                return new List<string>();
            }

            if (SearchCache.TryGetValue(query, out var cached) &&
                cached.Expires > DateTimeOffset.UtcNow)
            {
                return cached.Names.ToList();
            }

            string url =
                "cards/autocomplete?q=" +
                Uri.EscapeDataString(query);

            using var response = await SendLimitedAsync(
                () => _http.GetAsync(url)
            );

            response.EnsureSuccessStatusCode();

            using var document = JsonDocument.Parse(
                await response.Content.ReadAsStringAsync()
            );

            List<string> names = document.RootElement
                .GetProperty("data")
                .EnumerateArray()
                .Where(item =>
                    item.ValueKind == JsonValueKind.String)
                .Select(item => item.GetString()!)
                .ToList();

            SearchCache[query] = (
                DateTimeOffset.UtcNow.AddHours(24),
                names
            );

            return names.ToList();
        }

        private static Card ParseCard(JsonElement item)
        {
            var faces = GetCardFaces(item);

            var relatedCards = GetRelatedCards(item);

            var images = GetImageUris(item);

            var firstFace = faces.FirstOrDefault();

            if (images.Count == 0 && firstFace != null)
            {
                images = new Dictionary<string, Uri>(
                    firstFace.ImageUris
                );
            }

            string manaCost = GetString(item, "mana_cost");

            if (string.IsNullOrWhiteSpace(manaCost) &&
                firstFace != null)
            {
                manaCost = firstFace.ManaCost;
            }

            string? oracleText =
                GetNullableString(item, "oracle_text");

            if (string.IsNullOrWhiteSpace(oracleText) &&
                faces.Count > 0)
            {
                oracleText = string.Join(
                    "\n\n",
                    faces
                        .Where(face =>
                            !string.IsNullOrWhiteSpace(
                                face.OracleText))
                        .Select(face =>
                            $"{face.Name}\n{face.OracleText}")
                );
            }

            string colors = string.Join(
                "",
                GetStringArray(item, "colors")
            );

            if (!item.TryGetProperty("colors", out _) &&
                firstFace != null)
            {
                colors = firstFace.Color;
            }

            var card = new Card
            {
                Id = GetGuid(item, "id") ?? Guid.Empty,

                OracleId = GetGuid(item, "oracle_id"),

                Name = GetString(item, "name"),

                SetCode = GetString(item, "set"),

                SetName = GetString(item, "set_name"),

                CollectorNumber =
                    GetString(item, "collector_number"),

                Layout = GetString(item, "layout"),

                ManaCost = manaCost,

                Cmc = GetDouble(item, "cmc")
                    ?? firstFace?.Cmc
                    ?? 0,

                TypeLine = GetString(item, "type_line"),

                Color = colors,

                ColorIdentity = string.Join(
                    "",
                    GetStringArray(item, "color_identity")
                ),

                Keywords = GetStringArray(item, "keywords"),

                Power = GetNullableString(item, "power")
                    ?? firstFace?.Power,

                Toughness = GetNullableString(item, "toughness")
                    ?? firstFace?.Toughness,

                Loyalty = GetNullableString(item, "loyalty")
                    ?? firstFace?.Loyalty,

                Defense = GetNullableString(item, "defense")
                    ?? firstFace?.Defense,

                Rarity = GetString(item, "rarity"),

                OracleText = oracleText,

                ImageUris = images,

                Faces = faces,

                RelatedCards = relatedCards,

                Legality =
                    item.TryGetProperty(
                        "legalities", out var legalities) &&
                    legalities.TryGetProperty(
                        "commander", out var commander) &&
                    commander.GetString() == "legal"
            };

            if (string.IsNullOrWhiteSpace(card.Layout))
            {
                card.Layout = "normal";
            }

            if (card.Id != Guid.Empty)
            {
                CardCache[card.Id] = (
                    DateTimeOffset.UtcNow.AddHours(24),
                    card
                );
            }

            return card;
        }

        private static List<CardFace> GetCardFaces(
            JsonElement item)
        {
            var faces = new List<CardFace>();

            if (!item.TryGetProperty(
                    "card_faces", out var faceArray) ||
                faceArray.ValueKind != JsonValueKind.Array)
            {
                return faces;
            }

            foreach (var face in faceArray.EnumerateArray())
            {
                faces.Add(new CardFace
                {
                    Name = GetString(face, "name"),

                    ManaCost = GetString(face, "mana_cost"),

                    Cmc = GetDouble(face, "cmc"),

                    TypeLine = GetString(face, "type_line"),

                    Color = string.Join(
                        "",
                        GetStringArray(face, "colors")
                    ),

                    OracleText =
                        GetNullableString(face, "oracle_text"),

                    Power =
                        GetNullableString(face, "power"),

                    Toughness =
                        GetNullableString(face, "toughness"),

                    Loyalty =
                        GetNullableString(face, "loyalty"),

                    Defense =
                        GetNullableString(face, "defense"),

                    ImageUris = GetImageUris(face)
                });
            }

            return faces;
        }

        private static List<RelatedCard> GetRelatedCards(
            JsonElement item)
        {
            var relatedCards = new List<RelatedCard>();

            if (!item.TryGetProperty(
                    "all_parts", out var parts) ||
                parts.ValueKind != JsonValueKind.Array)
            {
                return relatedCards;
            }

            foreach (var part in parts.EnumerateArray())
            {
                relatedCards.Add(new RelatedCard
                {
                    Id = GetGuid(part, "id") ?? Guid.Empty,

                    Name = GetString(part, "name"),

                    Component = GetString(part, "component"),

                    TypeLine = GetString(part, "type_line"),

                    Uri = GetUri(part, "uri")
                });
            }

            return relatedCards;
        }

        private static string GetString(
            JsonElement item,
            string property)
        {
            return item.TryGetProperty(property, out var value) &&
                   value.ValueKind == JsonValueKind.String
                ? value.GetString() ?? ""
                : "";
        }

        private static string? GetNullableString(
            JsonElement item,
            string property)
        {
            return item.TryGetProperty(property, out var value) &&
                   value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
        }

        private static Guid? GetGuid(
            JsonElement item,
            string property)
        {
            if (item.TryGetProperty(property, out var value) &&
                value.ValueKind == JsonValueKind.String &&
                value.TryGetGuid(out var id))
            {
                return id;
            }

            return null;
        }

        private static double? GetDouble(
            JsonElement item,
            string property)
        {
            if (item.TryGetProperty(property, out var value) &&
                value.ValueKind == JsonValueKind.Number &&
                value.TryGetDouble(out var number))
            {
                return number;
            }

            return null;
        }

        private static Uri? GetUri(
            JsonElement item,
            string property)
        {
            string value = GetString(item, property);

            return Uri.TryCreate(
                value,
                UriKind.Absolute,
                out var uri)
                ? uri
                : null;
        }

        private static string[] GetStringArray(
            JsonElement item,
            string property)
        {
            if (!item.TryGetProperty(property, out var value) ||
                value.ValueKind != JsonValueKind.Array)
            {
                return Array.Empty<string>();
            }

            return value.EnumerateArray()
                .Where(element =>
                    element.ValueKind == JsonValueKind.String)
                .Select(element => element.GetString() ?? "")
                .ToArray();
        }

        private static Dictionary<string, Uri> GetImageUris(
            JsonElement item)
        {
            var images = new Dictionary<string, Uri>();

            if (!item.TryGetProperty(
                    "image_uris", out var imageUris) ||
                imageUris.ValueKind != JsonValueKind.Object)
            {
                return images;
            }

            foreach (var image in imageUris.EnumerateObject())
            {
                if (image.Value.ValueKind ==
                        JsonValueKind.String &&
                    Uri.TryCreate(
                        image.Value.GetString(),
                        UriKind.Absolute,
                        out var uri))
                {
                    images[image.Name] = uri;
                }
            }

            return images;
        }
        public async Task<Card?> GetCardByNameAsync(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            name = name.Trim();

            if (TryGetCachedCardByName(name, out var cachedCard))
            {
                return cachedCard;
            }

            foreach (string mode in new[] { "exact", "fuzzy" })
            {
                string url =
                    $"cards/named?{mode}={Uri.EscapeDataString(name)}";

                using var response = await SendLimitedAsync(
                    () => _http.GetAsync(url)
                );

                if (response.StatusCode ==
                    System.Net.HttpStatusCode.NotFound)
                {
                    continue;
                }

                response.EnsureSuccessStatusCode();

                using var document = JsonDocument.Parse(
                    await response.Content.ReadAsStringAsync()
                );

                Card card = ParseCard(document.RootElement);

                CacheCardByName(name, card);

                return card;
            }

            var matches = await SearchCardsAsync(
                name,
                includeAllPrintings: false,
                includeExtras: true
            );

            Card? matchedCard = matches.FirstOrDefault(card =>
                string.Equals(
                    card.Name,
                    name,
                    StringComparison.OrdinalIgnoreCase
                ) ||
                card.Faces.Any(face =>
                    string.Equals(
                        face.Name,
                        name,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
            );

            if (matchedCard != null)
            {
                CacheCardByName(name, matchedCard);
            }

            return matchedCard;
        }
        public async Task<List<Card>> SearchSelectableCardsAsync(
            string query,
            bool showAllPrintings = false)
        {
            if (string.IsNullOrWhiteSpace(query) ||
                query.Trim().Length < 3)
            {
                return new List<Card>();
            }

            var cards = await SearchCardsAsync(
                query.Trim(),
                includeAllPrintings: true,
                includeExtras: true,
                maxResults: int.MaxValue
            );

            if (showAllPrintings)
            {
                return cards
                    .OrderBy(card => card.Name)
                    .ThenBy(card => card.SetCode)
                    .ThenBy(card => card.CollectorNumber)
                    .ToList();
            }

            return cards
                .GroupBy(card => (
                    Identity: card.OracleId ?? card.Id,
                    Name: card.Name,
                    Layout: card.Layout,
                    OracleText: card.OracleText
                ))
                .Select(group => group.First())
                .OrderBy(card => card.Name)
                .ToList();
        }
        public async Task<Dictionary<DeckEntry, Card>> GetDeckCardsAsync(
            IEnumerable<DeckEntry> entries)
        {
            var deckEntries = entries.ToList();

            var results = new Dictionary<DeckEntry, Card>();

            var entriesWithIds = deckEntries
                .Where(entry =>
                    entry.CardId.HasValue &&
                    entry.CardId.Value != Guid.Empty)
                .ToList();

            var ids = entriesWithIds
                .Select(entry => entry.CardId!.Value)
                .Distinct()
                .ToList();

            var cardsById = await GetCardsByIdsAsync(ids);

            var idLookup = cardsById
                .ToDictionary(card => card.Id);

            foreach (var entry in entriesWithIds)
            {
                if (idLookup.TryGetValue(
                    entry.CardId!.Value, out var card))
                {
                    results[entry] = card;
                }
            }

            var entriesWithPrintings = deckEntries
                .Where(entry =>
                    !results.ContainsKey(entry) &&
                    !string.IsNullOrWhiteSpace(entry.SetCode) &&
                    !string.IsNullOrWhiteSpace(entry.CollectorNumber))
                .ToList();

            var printingGroups = entriesWithPrintings
                .GroupBy(entry => (
                    Set: entry.SetCode.Trim().ToLowerInvariant(),
                    Number: entry.CollectorNumber.Trim()
                ));

            foreach (var group in printingGroups)
            {
                var card = await GetCardBySetAsync(
                    group.Key.Set,
                    group.Key.Number
                );

                if (card == null)
                {
                    continue;
                }

                foreach (var entry in group)
                {
                    results[entry] = card;
                }
            }

            var legacyEntries = deckEntries
                .Where(entry =>
                    !results.ContainsKey(entry) &&
                    (!entry.CardId.HasValue ||
                     entry.CardId.Value == Guid.Empty) &&
                    (string.IsNullOrWhiteSpace(entry.SetCode) ||
                     string.IsNullOrWhiteSpace(entry.CollectorNumber)))
                .ToList();

            var names = legacyEntries
                .Select(entry => entry.Name)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var cardsByName = await GetCardsByNames(names);

            foreach (var group in legacyEntries.GroupBy(
                entry => entry.Name,
                StringComparer.OrdinalIgnoreCase))
            {
                Card? card = cardsByName.FirstOrDefault(candidate =>
                    string.Equals(
                        candidate.Name,
                        group.Key,
                        StringComparison.OrdinalIgnoreCase));

                card ??= cardsByName.FirstOrDefault(candidate =>
                    candidate.Faces.Any(face =>
                        string.Equals(
                            face.Name,
                            group.Key,
                            StringComparison.OrdinalIgnoreCase)));

                card ??= await GetCardByNameAsync(group.Key);

                if (card == null)
                {
                    continue;
                }

                foreach (var entry in group)
                {
                    results[entry] = card;
                }
            }

            return results;
        }

        private static bool TryGetCachedCardByName(
            string name,
            out Card card)
        {
            name = name.Trim();

            if (CardNameCache.TryGetValue(name, out var cached) &&
                cached.Expires > DateTimeOffset.UtcNow)
            {
                card = cached.Card;
                return true;
            }

            card = null!;
            return false;
        }

        private static void CacheCardByName(
            string name,
            Card card)
        {
            if (string.IsNullOrWhiteSpace(name) ||
                card.Id == Guid.Empty)
            {
                return;
            }

            CardNameCache[name.Trim()] = (
                DateTimeOffset.UtcNow.AddHours(24),
                card
            );
        }
    }
}