using FoxMield.App_Data;
using FoxMield.Components.Models;
using MongoDB.Driver;

namespace FoxMield.Components.Services
{
    public class DeckService
    {
        private readonly MongoDbContext _database;

        public DeckService(MongoDbContext database)
        {
            _database = database;
        }
        public async Task<List<Deck>> GetAllDecksAsync(string userId)
        {
            var decks = await _database.Decks
                .Find(d => d.UserId == userId)
                .SortByDescending(d => d.ImportedAt)
                .ToListAsync();

            return decks
                .OrderBy(d => d.PinnedAt == null)
                .ThenBy(d => d.PinnedAt)
                .ThenByDescending(d => d.ImportedAt)
                .ToList();
        }

        public async Task<bool> SetDeckPinnedAsync(
            Guid deckId,
            string userId,
            bool pinned)
        {
            ValidateUser(userId);

            var filter = Builders<Deck>.Filter.And(
                Builders<Deck>.Filter.Eq(d => d.Id, deckId),
                Builders<Deck>.Filter.Eq(d => d.UserId, userId)
            );

            var update = Builders<Deck>.Update.Set(
                d => d.PinnedAt,
                pinned ? DateTimeOffset.UtcNow : (DateTimeOffset?)null
            );

            var result = await _database.Decks
                .UpdateOneAsync(filter, update);

            return result.MatchedCount == 1;
        }

        public async Task<Deck?> GetDeckAsync(
            Guid id,
            string userId)
        {
            return await _database.Decks
                .Find(d => d.Id == id && d.UserId == userId)
                .FirstOrDefaultAsync();
        }

        public async Task<Deck> ImportDeckAsync(
            string name,
            string deckText,
            string userId)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new FormatException(
                    "Please enter a name for your deck.");
            }

            ValidateUser(userId);

            List<DeckEntry> cards =
                DeckTextParser.Parse(deckText);

            return await CreateDeckAsync(
                name,
                cards,
                userId
            );
        }

        public async Task<Deck> CreateDeckAsync(
            string name,
            List<DeckEntry> cards,
            string userId)
        {
            ValidateUser(userId);

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException(
                    "Please enter a name for your deck.");
            }

            List<DeckEntry> cleanedCards =
                NormalizeCards(cards);

            Deck deck = new Deck
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Name = name.Trim(),
                ImportedAt = DateTimeOffset.UtcNow,
                Cards = cleanedCards
            };

            await _database.Decks.InsertOneAsync(deck);

            return deck;
        }

        public async Task<bool> UpdateDeckAsync(
            Deck deck,
            string userId)
        {
            ArgumentNullException.ThrowIfNull(deck);

            ValidateUser(userId);

            if (string.IsNullOrWhiteSpace(deck.Name))
            {
                throw new ArgumentException(
                    "Please enter a name for your deck.");
            }

            List<DeckEntry> cleanedCards =
                NormalizeCards(deck.Cards);

            var filter = Builders<Deck>.Filter.And(
                Builders<Deck>.Filter.Eq(d => d.Id, deck.Id),
                Builders<Deck>.Filter.Eq(d => d.UserId, userId)
            );

            var update = Builders<Deck>.Update
                .Set(d => d.Name, deck.Name.Trim())
                .Set(d => d.Cards, cleanedCards);

            var result = await _database.Decks
                .UpdateOneAsync(filter, update);

            return result.MatchedCount == 1;
        }

        public async Task<bool> SaveDeckChangesAsync(
            Guid deckId,
            string userId,
            List<DeckEntry> updatedCards)
        {
            ValidateUser(userId);

            List<DeckEntry> cleanedCards =
                NormalizeCards(updatedCards);

            var filter = Builders<Deck>.Filter.And(
                Builders<Deck>.Filter.Eq(d => d.Id, deckId),
                Builders<Deck>.Filter.Eq(d => d.UserId, userId)
            );

            var update = Builders<Deck>.Update
                .Set(d => d.Cards, cleanedCards);

            var result = await _database.Decks
                .UpdateOneAsync(filter, update);

            return result.MatchedCount == 1;
        }

        private static void ValidateUser(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new UnauthorizedAccessException(
                    "You must be logged in to manage decks.");
            }
        }

        private static string GetCardIdentity(DeckEntry card)
        {
            if (card.CardId.HasValue &&
                card.CardId.Value != Guid.Empty)
            {
                return $"id:{card.CardId.Value}";
            }

            if (!string.IsNullOrWhiteSpace(card.SetCode) &&
                !string.IsNullOrWhiteSpace(card.CollectorNumber))
            {
                return $"printing:{card.SetCode.Trim().ToUpperInvariant()}:" +
                       card.CollectorNumber.Trim().ToUpperInvariant();
            }

            return $"name:{card.Name.Trim().ToUpperInvariant()}";
        }

        private static List<DeckEntry> NormalizeCards(
            List<DeckEntry> cards)
        {
            ArgumentNullException.ThrowIfNull(cards);

            string[] allowedSections =
            {
                "Commander",
                "Main Deck",
                "Sideboard",
                "Maybeboard",
                "Companion"
            };

            foreach (DeckEntry card in cards)
            {
                if (string.IsNullOrWhiteSpace(card.Name))
                {
                    throw new ArgumentException(
                        "Every card must have a name.");
                }

                if (card.Quantity < 1)
                {
                    throw new ArgumentException(
                        "Card quantities must be at least 1.");
                }

                if (!allowedSections.Contains(card.Section))
                {
                    throw new ArgumentException(
                        $"Invalid deck section: {card.Section}");
                }

                if (card.Section == "Commander" &&
                    card.Quantity != 1)
                {
                    throw new ArgumentException(
                        "Each commander must have exactly one copy.");
                }
            }

            List<DeckEntry> cleanedCards = cards
                .GroupBy(card => (
                    Identity: GetCardIdentity(card),
                    Section: card.Section
                ))
                .Select(group =>
                {
                    DeckEntry first = group.First();

                    return new DeckEntry
                    {
                        CardId = first.CardId,
                        OracleId = first.OracleId,
                        Name = first.Name.Trim(),
                        SetCode = first.SetCode?.Trim() ?? "",
                        CollectorNumber =
                            first.CollectorNumber?.Trim() ?? "",
                        Quantity = group.Sum(card => card.Quantity),
                        Section = group.Key.Section
                    };
                })
                .ToList();

            foreach (DeckEntry commander in cleanedCards
                .Where(card => card.Section == "Commander"))
            {
                if (commander.Quantity != 1)
                {
                    throw new ArgumentException(
                        "Each commander must have exactly one copy.");
                }
            }

            int commanderCount = cleanedCards
                .Where(card => card.Section == "Commander")
                .Sum(card => card.Quantity);

            if (commanderCount > 2)
            {
                throw new ArgumentException(
                    "A deck cannot have more than two commanders.");
            }

            return cleanedCards;
        }
        public async Task<bool> DeleteDeckAsync(
            Guid deckId,
            string userId)
        {
            ValidateUser(userId);

            var filter = Builders<Deck>.Filter.And(
                Builders<Deck>.Filter.Eq(d => d.Id, deckId),
                Builders<Deck>.Filter.Eq(d => d.UserId, userId)
            );

            var result = await _database.Decks
                .DeleteOneAsync(filter);

            return result.DeletedCount == 1;
        }
    }
}