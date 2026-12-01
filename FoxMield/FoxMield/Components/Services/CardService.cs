using FoxMield.Components.Models;

namespace FoxMield.Components.Services
{
    public class CardService
    {
        private readonly ScryfallService _scryfall;

        public List<Card> Cards { get; } = new();

        public CardService(ScryfallService scryfall)
        {
            _scryfall = scryfall;
        }

        public void AddCard(Card card)
        {
            Cards.Add(card);
        }

        public void DeleteCard(string name)
        {
            Card? card = GetCard(name);

            if (card != null)
            {
                Cards.Remove(card);
            }
        }

        public void DeleteCard(Guid id)
        {
            Card? card = GetCard(id);

            if (card != null)
            {
                Cards.Remove(card);
            }
        }

        public Card? GetCard(string name)
        {
            return Cards.FirstOrDefault(c =>
                string.Equals(
                    c.Name,
                    name,
                    StringComparison.OrdinalIgnoreCase
                ) ||
                c.Faces.Any(face =>
                    string.Equals(
                        face.Name,
                        name,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
            );
        }

        public Card? GetCard(Guid id)
        {
            return Cards.FirstOrDefault(c => c.Id == id);
        }

        public async Task<Card?> GetCardByIdAsync(Guid id)
        {
            return GetCard(id)
                ?? await _scryfall.GetCardByIdAsync(id);
        }

        public async Task<Card?> GetCardByNameAsync(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            var existing = GetCard(name);

            if (existing != null)
            {
                return existing;
            }

            var card = await _scryfall.GetCardByNameAsync(name);

            if (card != null && GetCard(card.Id) == null)
            {
                Cards.Add(card);
            }

            return card;
        }

        public async Task ImportDeck(List<string> names)
        {
            List<Card> foundCards =
                await _scryfall.GetCardsByNames(names);

            Cards.AddRange(foundCards);
        }
    }
}