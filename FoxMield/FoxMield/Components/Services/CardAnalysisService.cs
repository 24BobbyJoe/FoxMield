
using FoxMield.Components.Models;

namespace FoxMield.Components.Services
{
    public class CardAnalysisService
    {
        public CardAnalysis AnalyzeCard(Card card)
        {
            CardAnalysis analysis = new CardAnalysis
            {
                CardId = card.Id,
                CardName = card.Name
            };

            string oracle = card.OracleText?.ToLowerInvariant() ?? "";
            string type = card.TypeLine.ToLowerInvariant();

            // Ramp
            if ((oracle.Contains("add") && oracle.Contains("mana")) ||
                (oracle.Contains("search your library") &&
                 (oracle.Contains("land card") || oracle.Contains("land type"))) ||
                (oracle.Contains("put") &&
                 oracle.Contains("land") &&
                 oracle.Contains("battlefield")) ||
                oracle.Contains("additional land") ||
                oracle.Contains("play an additional land"))
            {
                analysis.Roles.Add("Ramp");
                analysis.Reasons.Add("Accelerates mana production or land development.");
            }

            // Card draw
            if (oracle.Contains("draw"))
            {
                analysis.Roles.Add("Card Draw");
                analysis.Reasons.Add("Contains a card draw effect.");
            }

            // Tutors
            if (oracle.Contains("search your library"))
            {
                analysis.Roles.Add("Tutor");
                analysis.Reasons.Add("Searches the library for a card.");
            }


            /// Removal
            if (oracle.Contains("destroy target") ||
                oracle.Contains("exile target") ||
                oracle.Contains("counter target spell") ||
                oracle.Contains("deals") && oracle.Contains("damage to") ||
                oracle.Contains("gets -") && oracle.Contains("until end of turn"))
            {
                analysis.Roles.Add("Removal");
                analysis.Reasons.Add("Can remove or neutralize an opponent's card.");
            }


            // Board wipes
            if (oracle.Contains("destroy all") ||
                oracle.Contains("exile all") ||
                oracle.Contains("each creature") && oracle.Contains("damage") ||
                oracle.Contains("each creature") && oracle.Contains("-") ||
                oracle.Contains("all creatures get") ||
                oracle.Contains("each player sacrifices"))
            {
                analysis.Roles.Add("Board Wipe");
                analysis.Reasons.Add("Can affect multiple permanents or players' boards.");
            }

            // Reanimation
            if (oracle.Contains("return") &&
                oracle.Contains("graveyard") &&
                (oracle.Contains("battlefield") || oracle.Contains("hand")))
            {
                analysis.Roles.Add("Reanimation");
                analysis.Reasons.Add("Moves cards from a graveyard to another zone.");
            }



            // Win Conditions
            string[] winSentences = oracle
                .Split(new[] { '.', '\n', '\r' },
                    StringSplitOptions.RemoveEmptyEntries)
                .Where(sentence =>
                    sentence.Contains("win the game") ||
                    sentence.Contains("wins the game") ||
                    sentence.Contains("lose the game") ||
                    sentence.Contains("loses the game"))
                .ToArray();

            if (winSentences.Length > 0)
            {
                analysis.IsWinCondition = true;

                analysis.IsConditionalWinCondition = winSentences.Any(sentence =>
                    sentence.Contains("if ") ||
                    sentence.Contains("unless ") ||
                    sentence.Contains("as long as") ||
                    sentence.Contains("for each") ||
                    sentence.Contains("when ") ||
                    sentence.Contains("whenever ") ||
                    sentence.Contains("at the beginning of") ||
                    sentence.Contains("at the end of"));

                analysis.IsDirectWinCondition =
                    !analysis.IsConditionalWinCondition;

                if (analysis.IsDirectWinCondition)
                {
                    analysis.WinConditionTypes.Add("Direct");
                    analysis.Reasons.Add("Contains a direct game-winning effect.");
                }
                else
                {
                    analysis.Reasons.Add("Contains a game-winning effect with additional conditions.");
                }
            }

            // Empty library draw win
            if (oracle.Contains("draw a card") &&
                (oracle.Contains("library has no cards") ||
                 oracle.Contains("no cards in your library") ||
                 oracle.Contains("would draw a card") &&
                 oracle.Contains("library")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("EmptyLibraryDraw");
                analysis.Reasons.Add("Can win when a card would be drawn from an empty library.");
            }

            // Devotion compared to library size
            if (oracle.Contains("devotion") &&
                oracle.Contains("library") &&
                oracle.Contains("win the game"))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("DevotionVsLibrary");
                analysis.Reasons.Add("Can win by having sufficient devotion compared to library size.");
            }



            // Keywords and mechanics
            foreach (string keyword in card.Keywords)
            {
                if (keyword.Equals("Cascade", StringComparison.OrdinalIgnoreCase))
                {
                    analysis.Mechanics.Add("Cascade");
                }

                if (keyword.Equals("Storm", StringComparison.OrdinalIgnoreCase))
                {
                    analysis.Mechanics.Add("Storm");
                }

                if (keyword.Equals("Discover", StringComparison.OrdinalIgnoreCase))
                {
                    analysis.Mechanics.Add("Discover");
                }
            }

            // Creature identification
            if (type.Contains("creature"))
            {
                analysis.Roles.Add("Creature");
            }

            // Land identification
            if (type.Contains("land"))
            {
                analysis.Roles.Add("Land");
            }

            return analysis;
        }

        public List<CardAnalysis> AnalyzeDeck(List<Card> cards)
        {
            List<CardAnalysis> analyses = new();

            foreach (Card card in cards)
            {
                CardAnalysis analysis = AnalyzeCard(card);
                analyses.Add(analysis);
            }

            return analyses;
        }


        public DeckAnalysis CreateDeckAnalysis(
            Guid deckId,
            string deckName,
            List<Card> cards,
            List<DeckEntry> deckEntries)
        {
            List<CardAnalysis> analyses = AnalyzeDeck(cards);

            FoxMield.Components.Models.DeckAnalysis result =
                new FoxMield.Components.Models.DeckAnalysis
                {
                    DeckId = deckId,
                    DeckName = deckName,
                    Cards = analyses,
                    TotalCardCopiesAnalyzed = deckEntries.Sum(entry => entry.Quantity)
                };

            Dictionary<string, int> quantities = deckEntries
                .GroupBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    group => group.Key,
                    group => group.Sum(entry => entry.Quantity),
                    StringComparer.OrdinalIgnoreCase
                );

            foreach (CardAnalysis card in analyses)
            {
                int quantity = quantities.TryGetValue(card.CardName, out int count)
                    ? count
                    : 0;

                foreach (string role in card.Roles)
                {
                    if (!result.RoleCounts.ContainsKey(role))
                    {
                        result.RoleCounts[role] = 0;
                    }

                    result.RoleCounts[role] += quantity;
                }

                foreach (string mechanic in card.Mechanics)
                {
                    if (!result.MechanicCounts.ContainsKey(mechanic))
                    {
                        result.MechanicCounts[mechanic] = 0;
                    }

                    result.MechanicCounts[mechanic] += quantity;
                }
            }

            return result;
        }
    }
}
    
