using System.Text;
using System.Text.Json;
using FoxMield.Components.Models;

namespace FoxMield.Components.Services
{
    public class DeckImportResult
    {
        public string? DeckName { get; set; }

        public string Format { get; set; } = "";

        public List<DeckEntry> Cards { get; set; } = new();
    }

    public static class DeckImportParser
    {
        public static DeckImportResult Parse(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                throw new FormatException(
                    "Please paste a deck or upload a file.");
            }

            string content =
                input.Trim().TrimStart('\uFEFF');

            if (content.StartsWith("{") ||
                content.StartsWith("["))
            {
                return ParseJson(content);
            }

            if (IsCsv(content))
            {
                return ParseCsv(content);
            }

            var entries = DeckTextParser.Parse(content);

            return new DeckImportResult
            {
                Format = HasPrintings(entries)
                    ? "Plain Text — With Printings"
                    : "Plain Text",

                Cards = entries
            };
        }

        private static bool HasPrintings(
            IEnumerable<DeckEntry> entries)
        {
            return entries.Any(entry =>
                entry.CardId.HasValue ||
                (!string.IsNullOrWhiteSpace(entry.SetCode) &&
                 !string.IsNullOrWhiteSpace(
                     entry.CollectorNumber)));
        }

        private static bool IsCsv(string content)
        {
            string header = content
                .Split('\n', 2)[0]
                .Trim();

            string[] columns = header
                .Split(',')
                .Select(column =>
                    column.Trim().Trim('"').Trim())
                .ToArray();

            return columns.Contains(
                       "Section",
                       StringComparer.OrdinalIgnoreCase) &&
                   columns.Contains(
                       "Quantity",
                       StringComparer.OrdinalIgnoreCase) &&
                   columns.Contains(
                       "Name",
                       StringComparer.OrdinalIgnoreCase);
        }

        private static DeckImportResult ParseJson(
            string content)
        {
            try
            {
                using JsonDocument document =
                    JsonDocument.Parse(content);

                JsonElement root = document.RootElement;

                if (root.ValueKind != JsonValueKind.Object)
                {
                    throw new FormatException(
                        "The JSON must contain a deck object.");
                }

                if (!TryGetProperty(
                        root, "Cards", out var cards) ||
                    cards.ValueKind != JsonValueKind.Array)
                {
                    throw new FormatException(
                        "The JSON deck must contain a Cards array.");
                }

                string? deckName =
                    GetJsonString(root, "Name");

                List<DeckEntry> entries = new();

                foreach (JsonElement item
                    in cards.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.Object ||
                        !TryGetProperty(
                            item, "Quantity", out var quantity) ||
                        quantity.ValueKind !=
                            JsonValueKind.Number ||
                        !quantity.TryGetInt32(out int amount))
                    {
                        throw new FormatException(
                            "A JSON card entry has an invalid quantity.");
                    }

                    string? name =
                        GetJsonString(item, "Name");

                    string? section =
                        GetJsonString(item, "Section");

                    if (string.IsNullOrWhiteSpace(name) ||
                        string.IsNullOrWhiteSpace(section))
                    {
                        throw new FormatException(
                            "A JSON card entry is missing its name or section.");
                    }

                    entries.Add(new DeckEntry
                    {
                        Name = name,

                        Quantity = amount,

                        Section = NormalizeSection(section),

                        CardId = ParseGuid(
                            GetJsonString(item, "CardId")
                            ?? GetJsonString(item, "ScryfallId")),

                        OracleId = ParseGuid(
                            GetJsonString(item, "OracleId")),

                        SetCode =
                            GetJsonString(item, "SetCode")
                            ?? "",

                        CollectorNumber =
                            GetJsonString(item, "CollectorNumber")
                            ?? ""
                    });
                }

                return new DeckImportResult
                {
                    DeckName = deckName,

                    Format = HasPrintings(entries)
                        ? "JSON — With Printings"
                        : "JSON",

                    Cards = ValidateAndCombine(entries)
                };
            }
            catch (JsonException)
            {
                throw new FormatException(
                    "The JSON file contains invalid JSON.");
            }
        }

        private static bool TryGetProperty(
            JsonElement element,
            string name,
            out JsonElement value)
        {
            if (element.ValueKind == JsonValueKind.Object)
            {
                foreach (var property
                    in element.EnumerateObject())
                {
                    if (property.Name.Equals(
                        name,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        value = property.Value;
                        return true;
                    }
                }
            }

            value = default;
            return false;
        }

        private static string? GetJsonString(
            JsonElement element,
            string name)
        {
            if (TryGetProperty(
                element, name, out var value))
            {
                if (value.ValueKind == JsonValueKind.String)
                {
                    return value.GetString();
                }

                if (value.ValueKind == JsonValueKind.Number)
                {
                    return value.GetRawText();
                }
            }

            return null;
        }

        private static Guid? ParseGuid(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            if (!Guid.TryParse(value, out Guid id) ||
                id == Guid.Empty)
            {
                throw new FormatException(
                    $"Invalid card identifier: {value}");
            }

            return id;
        }

        private static DeckImportResult ParseCsv(
            string content)
        {
            List<string[]> rows = ReadCsvRows(content);

            if (rows.Count < 2)
            {
                throw new FormatException(
                    "The CSV must contain a header and at least one card.");
            }

            string[] headers = rows[0]
                .Select(header => header.Trim())
                .ToArray();

            int sectionIndex = FindColumn(
                headers, "Section");

            int quantityIndex = FindColumn(
                headers, "Quantity");

            int nameIndex = FindColumn(
                headers, "Name");

            int setIndex = FindColumn(
                headers, "SetCode");

            int collectorIndex = FindColumn(
                headers, "CollectorNumber");

            int cardIdIndex = FindColumn(
                headers, "CardId");

            if (cardIdIndex < 0)
            {
                cardIdIndex = FindColumn(
                    headers, "ScryfallId");
            }

            int oracleIdIndex = FindColumn(
                headers, "OracleId");

            if (sectionIndex < 0 ||
                quantityIndex < 0 ||
                nameIndex < 0)
            {
                throw new FormatException(
                    "CSV requires Section, Quantity and Name columns.");
            }

            List<DeckEntry> entries = new();

            for (int i = 1; i < rows.Count; i++)
            {
                string[] row = rows[i];

                if (row.Length != headers.Length)
                {
                    throw new FormatException(
                        $"Invalid CSV row {i + 1}.");
                }

                if (!int.TryParse(
                    GetColumn(row, quantityIndex),
                    out int quantity))
                {
                    throw new FormatException(
                        $"Invalid quantity on CSV row {i + 1}.");
                }

                entries.Add(new DeckEntry
                {
                    Section = NormalizeSection(
                        GetColumn(row, sectionIndex)),

                    Quantity = quantity,

                    Name = GetColumn(row, nameIndex),

                    SetCode = GetColumn(row, setIndex),

                    CollectorNumber =
                        GetColumn(row, collectorIndex),

                    CardId = ParseGuid(
                        GetColumn(row, cardIdIndex)),

                    OracleId = ParseGuid(
                        GetColumn(row, oracleIdIndex))
                });
            }

            return new DeckImportResult
            {
                Format = HasPrintings(entries)
                    ? "CSV — With Printings"
                    : "CSV",

                Cards = ValidateAndCombine(entries)
            };
        }

        private static int FindColumn(
            string[] headers,
            string name)
        {
            return Array.FindIndex(
                headers,
                header => header.Equals(
                    name,
                    StringComparison.OrdinalIgnoreCase)
            );
        }

        private static string GetColumn(
            string[] row,
            int index)
        {
            return index >= 0 && index < row.Length
                ? row[index].Trim()
                : "";
        }

        private static List<string[]> ReadCsvRows(
            string content)
        {
            List<string[]> rows = new();
            List<string> columns = new();
            StringBuilder field = new();

            bool inQuotes = false;

            for (int i = 0; i < content.Length; i++)
            {
                char character = content[i];

                if (character == '"')
                {
                    if (inQuotes &&
                        i + 1 < content.Length &&
                        content[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = !inQuotes;
                    }
                }
                else if (character == ',' && !inQuotes)
                {
                    columns.Add(field.ToString());
                    field.Clear();
                }
                else if (
                    (character == '\n' ||
                     character == '\r') &&
                    !inQuotes)
                {
                    if (character == '\r' &&
                        i + 1 < content.Length &&
                        content[i + 1] == '\n')
                    {
                        i++;
                    }

                    columns.Add(field.ToString());
                    field.Clear();

                    if (columns.Any(column =>
                        !string.IsNullOrWhiteSpace(column)))
                    {
                        rows.Add(columns.ToArray());
                    }

                    columns.Clear();
                }
                else
                {
                    field.Append(character);
                }
            }

            if (inQuotes)
            {
                throw new FormatException(
                    "The CSV contains an unclosed quotation mark.");
            }

            columns.Add(field.ToString());

            if (columns.Any(column =>
                !string.IsNullOrWhiteSpace(column)))
            {
                rows.Add(columns.ToArray());
            }

            return rows;
        }

        private static string NormalizeSection(
            string section)
        {
            return section.Trim().ToLowerInvariant() switch
            {
                "commander" or "commanders" =>
                    "Commander",

                "deck" or "main deck" or "main" or
                "mainboard" => "Main Deck",

                "sideboard" => "Sideboard",

                "maybeboard" or "considering" =>
                    "Maybeboard",

                "companion" => "Companion",

                _ => throw new FormatException(
                    $"Unknown deck section: {section}")
            };
        }

        public static string GetCardIdentity(
            DeckEntry entry)
        {
            if (entry.CardId.HasValue &&
                entry.CardId.Value != Guid.Empty)
            {
                return $"id:{entry.CardId.Value}";
            }

            if (!string.IsNullOrWhiteSpace(entry.SetCode) &&
                !string.IsNullOrWhiteSpace(
                    entry.CollectorNumber))
            {
                return
                    $"printing:{entry.SetCode.Trim().ToUpperInvariant()}:" +
                    entry.CollectorNumber.Trim()
                        .ToUpperInvariant();
            }

            return
                $"name:{entry.Name.Trim().ToUpperInvariant()}";
        }

        public static List<DeckEntry> ValidateAndCombine(
            List<DeckEntry> entries)
        {
            List<DeckEntry> result = new();

            foreach (DeckEntry entry in entries)
            {
                if (string.IsNullOrWhiteSpace(entry.Name))
                {
                    throw new FormatException(
                        "A card entry has no name.");
                }

                if (entry.Quantity <= 0)
                {
                    throw new FormatException(
                        $"Invalid quantity for {entry.Name}.");
                }

                entry.Section =
                    NormalizeSection(entry.Section);

                string identity = GetCardIdentity(entry);

                DeckEntry? existing = result
                    .FirstOrDefault(card =>
                        GetCardIdentity(card) == identity &&
                        card.Section == entry.Section);

                if (existing != null)
                {
                    existing.Quantity = checked(
                        existing.Quantity + entry.Quantity);
                }
                else
                {
                    result.Add(new DeckEntry
                    {
                        CardId = entry.CardId,

                        OracleId = entry.OracleId,

                        Name = entry.Name.Trim(),

                        SetCode =
                            entry.SetCode?.Trim() ?? "",

                        CollectorNumber =
                            entry.CollectorNumber?.Trim() ?? "",

                        Quantity = entry.Quantity,

                        Section = entry.Section
                    });
                }
            }

            if (result.Count == 0)
            {
                throw new FormatException(
                    "No cards were found in the imported deck.");
            }

            return result;
        }
    }
}