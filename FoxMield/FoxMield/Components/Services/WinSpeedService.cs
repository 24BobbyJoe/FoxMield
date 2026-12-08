using FoxMield.Components.Models;
using FoxMield.Components.Models.Simulation;
using FoxMield.Components.Services.Simulation;


namespace FoxMield.Components.Services
{
    public class WinSpeedService
    {
        public const int DefaultSimulations = 10000;
        public const int DefaultMaxTurns = 20;
        public const int OpeningHandSize = 7;

        private readonly SimulationEngine simulationEngine;

        public WinSpeedService(SimulationEngine simulationEngine)
        {
            this.simulationEngine = simulationEngine;
        }

        public ComboSpeedResult AnalyzeCombo(SpellbookCombo combo, Dictionary<DeckEntry, Card> cardDetails)
        {
            ComboSpeedResult result = new()
            {
                ComboId = combo.Id,
                AdditionalMana = combo.ManaValueNeeded,
                IsWinCondition = IsWinningCombo(combo),
                Outcomes = combo.Produces.Select(p => p.Feature.Name).ToList()
            };

            foreach (SpellbookCardUse use in combo.Uses)
            {
                for (int i = 0; i < use.Quantity; i++)
                {
                    result.RequiredCards.Add(use.Card.Name);
                }

                var matchingCards = cardDetails
                    .Where(c => c.Key.Section == "Commander" || c.Key.Section == "Main Deck")
                    .Where(c => string.Equals(c.Key.Name, use.Card.Name, StringComparison.OrdinalIgnoreCase))
                    .Where(c => !use.MustBeCommander || c.Key.Section == "Commander")
                    .OrderByDescending(c => c.Key.Section == "Commander")
                    .ToList();

                int remaining = use.Quantity;

                foreach (var match in matchingCards)
                {
                    int quantity = Math.Min(remaining, match.Key.Quantity);

                    for (int i = 0; i < quantity; i++)
                    {
                        if (match.Key.Section == "Commander")
                        {
                            result.RequiredCommanders.Add(match.Key.Name);
                        }
                        else
                        {
                            result.RequiredLibraryCards.Add(match.Key.Name);
                        }
                    }

                    result.CastingMana += match.Value.Cmc * quantity;

                    remaining -= quantity;

                    if (remaining == 0)
                        break;
                }

                if (remaining > 0)
                {
                    result.MissingCardData.Add(use.Card.Name);
                }
            }

            return result;
        }

        public List<ComboSpeedResult> AnalyzeCombos(SpellbookResults combos, Dictionary<DeckEntry, Card> cardDetails)
        {
            return combos.Included
                .Select(c => AnalyzeCombo(c, cardDetails))
                .OrderByDescending(c => c.IsWinCondition)
                .ThenBy(c => c.TotalMana)
                .ToList();
        }

        

        private bool IsWinningCombo(SpellbookCombo combo)
        {
            return combo.Produces.Any(p => IsWinningOutcome(p.Feature.Name));
        }

        private bool IsWinningOutcome(string outcome)
        {
            string normalized = outcome.Trim().ToLowerInvariant();

            return normalized == "win the game"
                || normalized == "you win the game"
                || normalized == "wins the game"
                || normalized == "all opponents lose the game"
                || normalized == "infinite damage to all opponents"
                || normalized == "infinite life loss for all opponents"
                || normalized == "infinite lifeloss for all opponents";
        }
    }
}
