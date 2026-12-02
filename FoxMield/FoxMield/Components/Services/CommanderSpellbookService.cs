using System.Net.Http.Json;
using FoxMield.Components.Models;
using Microsoft.AspNetCore.Mvc.Routing;

namespace FoxMield.Components.Services
{
    public class CommanderSpellbookService
    {
        private readonly HttpClient clientRO;

        public CommanderSpellbookService(HttpClient client)
        {
            clientRO = client;
        }

        private SpellbookDeckRequest BuildRequest(Deck deck)
        {
            return new SpellbookDeckRequest
            {
                Commanders = deck.Cards.Where(c => c.Section == "Commander").Select(c => new SpellbookCardEntry
                {
                    Card = c.Name,
                    Quantity = c.Quantity,
                }).ToList(),

                Main = deck.Cards.Where(c => c.Section == "Main Deck").Select(c => new SpellbookCardEntry
                {
                    Card = c.Name,
                    Quantity = c.Quantity
                }).ToList()
            };
        }

        public async Task<SpellbookResults> FindCombosAsync(Deck deck)
        {
            SpellbookDeckRequest request = BuildRequest(deck);

            using var response = await clientRO.PostAsJsonAsync("find-my-combos", request);

            response.EnsureSuccessStatusCode();

            SpellbookResponse? result = await response.Content.ReadFromJsonAsync<SpellbookResponse>();

            return result?.Results ?? throw new InvalidOperationException("Invalid Commander Spellbook response.");
        }

        public List<SpellbookCardUse> GetMissingCards(SpellbookCombo combo, Deck deck)
        {
            List<SpellbookCardUse> missingCards = new();

            foreach (var use in combo.Uses)
            {
                int ownedQuantity = deck.Cards
                    .Where(c => c.Section == "Commander" || c.Section == "Main Deck")
                    .Where(c => string.Equals(c.Name, use.Card.Name, StringComparison.OrdinalIgnoreCase))
                    .Where(c => !use.MustBeCommander || c.Section == "Commander")
                    .Sum(c => c.Quantity);

                int missingQuantity = use.Quantity - ownedQuantity;

                if (missingQuantity > 0)
                {
                    missingCards.Add(new SpellbookCardUse
                    {
                        Card = use.Card,
                        Quantity = missingQuantity,
                        ZoneLocations = use.ZoneLocations,
                        MustBeCommander = use.MustBeCommander
                    });
                }
            }

            return missingCards;
        }
    }
}
