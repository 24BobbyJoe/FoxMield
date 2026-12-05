using FoxMield.Components.Models;

namespace FoxMield.Components.Services
{
    public class WinSpeedSimulator
    {
        private readonly CardAnalysisService _cardAnalysisService;

        public WinSpeedSimulator(CardAnalysisService cardAnalysisService)
        {
            _cardAnalysisService = cardAnalysisService;
        }

        public WinSpeedResult Simulate(
            Deck deck,
            List<Card> cards,
            int gamesToSimulate = 10000,
            int maximumTurns = 15)
        {
            WinSpeedResult result = new WinSpeedResult
            {
                GamesSimulated = gamesToSimulate,
                EarliestWinTurn = 0
            };

            foreach (Card card in cards)
            {
                CardAnalysis analysis = _cardAnalysisService.AnalyzeCard(card);

                Console.WriteLine(
                    $"{card.Name} | " +
                    $"Win: {analysis.IsWinCondition} | " +
                    $"Direct: {analysis.IsDirectWinCondition} | " +
                    $"Conditional: {analysis.IsConditionalWinCondition} | " +
                    $"Types: {string.Join(", ", analysis.WinConditionTypes)}"
                );
            }

            List<int> winTurns = new();

            // Initialize turn statistics
            for (int turn = 1; turn <= maximumTurns; turn++)
            {
                result.WinsByTurn[turn] = 0;
                result.AverageManaByTurn[turn] = 0;
                result.AverageLandsByTurn[turn] = 0;
                result.ManaPerTurn[turn] = 0;
                result.LandsPerTurn[turn] = 0;
            }

            // Analyze cards once instead of repeatedly during every game
            Dictionary<string, CardAnalysis> cardAnalyses = cards
                .ToDictionary(
                    card => card.Name,
                    card => _cardAnalysisService.AnalyzeCard(card));

            for (int i = 0; i < gamesToSimulate; i++)
            {
                List<Card> library = new();
                List<Card> hand = new();
                List<Card> battlefield = new();
                List<Card> graveyard = new();

                // Build the library using deck quantities
                foreach (var card in cards)
                {
                    DeckEntry cardData = deck.Cards
                        .FirstOrDefault(c => c.Name == card.Name);

                    if (cardData == null || cardData.Section == "Commander")
                        continue;

                    for (int j = 0; j < cardData.Quantity; j++)
                    {
                        library.Add(card);
                    }
                }

                // Shuffle library
                for (int j = library.Count - 1; j > 0; j--)
                {
                    int randomIndex = Random.Shared.Next(j + 1);

                    (library[j], library[randomIndex]) =
                        (library[randomIndex], library[j]);
                }

                // Draw opening hand
                int openingHandSize = Math.Min(7, library.Count);

                hand.AddRange(library.Take(openingHandSize));
                library.RemoveRange(0, openingHandSize);

                int landCount = 0;
                int manaAvailable = 0;
                int spellsCast = 0;

                bool gameWon = false;

                WinConditionState state = new();

                // Simulate turns
                for (int turn = 1; turn <= maximumTurns; turn++)
                {
                    // Refresh mana
                    manaAvailable = landCount;

                    // Draw a card
                    if (library.Count > 0)
                    {
                        hand.Add(library[0]);
                        library.RemoveAt(0);
                    }

                    // Play a land
                    Card land = hand.FirstOrDefault(card =>
                        card.TypeLine?.Contains("Land") == true);

                    if (land != null)
                    {
                        hand.Remove(land);
                        battlefield.Add(land);
                        landCount++;
                    }

                    manaAvailable = landCount;

                    // Update game state
                    state.ManaAvailable = manaAvailable;
                    state.HandSize = hand.Count;
                    state.LibrarySize = library.Count;
                    state.GraveyardSize = graveyard.Count;
                    state.SpellsCast = spellsCast;
                    state.LandCount = landCount;

                    state.CreatureCount = battlefield.Count(card =>
                        card.TypeLine?.Contains("Creature") == true);

                    state.ArtifactCount = battlefield.Count(card =>
                        card.TypeLine?.Contains("Artifact") == true);

                    state.TokenCount = 0;

                    // Record turn statistics
                    result.ManaPerTurn[turn] += manaAvailable;
                    result.LandsPerTurn[turn] += landCount;

                    // Attempt to cast affordable spells
                    foreach (Card card in hand.ToList())
                    {
                        CardAnalysis analysis = cardAnalyses[card.Name];

                        if (card.Cmc > manaAvailable)
                            continue;

                        // Check direct win conditions
                        if (analysis.IsDirectWinCondition)
                        {
                            gameWon = true;
                            break;
                        }

                        // Check conditional win conditions
                        if (analysis.IsConditionalWinCondition)
                        {
                            state.ManaAvailable = manaAvailable;

                            if (CheckWinCondition(card, analysis, state))
                            {
                                gameWon = true;
                                break;
                            }
                        }

                        // Cast the spell
                        manaAvailable -= (int)card.Cmc;
                        spellsCast++;

                        hand.Remove(card);

                        if (card.TypeLine?.Contains("Instant") == true ||
                            card.TypeLine?.Contains("Sorcery") == true)
                        {
                            graveyard.Add(card);
                        }
                        else
                        {
                            battlefield.Add(card);
                        }

                        // Refresh battlefield information
                        state.CreatureCount = battlefield.Count(c =>
                            c.TypeLine?.Contains("Creature") == true);

                        state.ArtifactCount = battlefield.Count(c =>
                            c.TypeLine?.Contains("Artifact") == true);

                        state.ManaAvailable = manaAvailable;
                        state.HandSize = hand.Count;
                        state.GraveyardSize = graveyard.Count;
                        state.SpellsCast = spellsCast;
                    }

                    // Record a win
                    if (gameWon)
                    {
                        result.GamesWon++;
                        result.WinsByTurn[turn]++;

                        winTurns.Add(turn);

                        if (result.EarliestWinTurn == 0 ||
                            turn < result.EarliestWinTurn)
                        {
                            result.EarliestWinTurn = turn;
                        }

                        break;
                    }
                }
            }

            // Calculate average mana and lands per turn
            for (int turn = 1; turn <= maximumTurns; turn++)
            {
                result.AverageManaByTurn[turn] =
                    result.ManaPerTurn[turn] / gamesToSimulate;

                result.AverageLandsByTurn[turn] =
                    result.LandsPerTurn[turn] / gamesToSimulate;
            }

            // Calculate average and median win turns
            if (winTurns.Count > 0)
            {
                result.AverageWinTurn = winTurns.Average();

                winTurns.Sort();

                int middle = winTurns.Count / 2;

                result.MedianWinTurn = winTurns.Count % 2 == 0
                    ? (winTurns[middle - 1] + winTurns[middle]) / 2.0
                    : winTurns[middle];
            }

            return result;
        }

        private bool CheckWinCondition(
            Card card,
            CardAnalysis analysis,
            WinConditionState state)
        {
            if (state.CannotWin)
                return false;

            foreach (string winConditionType in analysis.WinConditionTypes)
            {
                bool canWin = winConditionType switch
                {
                    "Direct" => true,

                    "ManaThreshold" => state.TowerCounters >= 100,
                    "ManaRequirement" => state.ManaAvailable >= card.Cmc,

                    "SpellCount" => state.SpellsCast >= 10,
                    "SpellRecurrence" => state.SpellRecurrenceRequirementsMet,

                    "HandSize" => state.HandSize >= 13,

                    "LifeTotalHigh" => state.LifeTotal >= 50,
                    "LifeTotalExact" => state.LifeTotal == 1,
                    "LifeTotalComparison" =>
                        state.LifeTotal > state.OpponentLifeTotal,

                    "EmptyLibraryDraw" => state.EmptyLibrary,
                    "DevotionVsLibrary" =>
                        state.BlueDevotion >= state.LibrarySize,
                    "LibrarySize" => state.LibrarySize >= 200,
                    "GraveyardCount" => state.GraveyardSize >= 20,
                    "ZoneDistribution" => state.ZoneRequirementsMet,

                    "CreatureCount" => state.CreatureCount >= 20,
                    "CreatureTypeCount" =>
                        state.CreatureTypeRequirementsMet,
                    "PermanentCopies" =>
                        state.PermanentCopiesRequirementsMet,
                    "ArtifactCount" => state.ArtifactCount >= 20,
                    "TokenCount" => state.TokenCount >= 10,
                    "LandTypeCount" => state.LandTypeRequirementsMet,

                    "ColorRequirement" => state.ColorRequirementsMet,
                    "CardTypeRequirement" =>
                        state.CardTypeRequirementsMet,
                    "BoardStateRequirements" =>
                        state.CompositeRequirementsMet,
                    "CompositeBoardState" =>
                        state.CompositeRequirementsMet,

                    "CreaturePower" => state.CreaturePower >= 20,

                    "CounterThreshold" => state.CounterCount >= 20,
                    "PlusOneCounterThreshold" =>
                        state.PlusOneCounters >= 20,
                    "CombatCounterThreshold" =>
                        state.CombatCounters >= 10,

                    "CombatDamageLoss" => state.CombatDamage >= 21,
                    "CombatDamageConditional" =>
                        state.CombatRequirementsMet,
                    "CombatLifeThreshold" =>
                        state.CombatRequirementsMet &&
                        state.LifeTotal > state.OpponentLifeTotal,
                    "RepeatedCombatThreshold" =>
                        state.RepeatedCombatHits >= 3,

                    "RandomEventThreshold" =>
                        state.RandomEventRequirementsMet,
                    "RandomOutcome" =>
                        state.RandomEventRequirementsMet,

                    "AbilityActivation" =>
                        state.AbilityActivationRequirementsMet,
                    "CardSpecificCombination" =>
                        state.CardCombinationRequirementsMet,

                    "OpponentElimination" => state.OpponentEliminated,
                    "LifeLoss" => state.OpponentLifeTotal <= 0,
                    "PoisonThreshold" =>
                        state.OpponentPoisonCounters >= 10,

                    "ForcedDraw" => state.ForcedDraw,

                    _ => false
                };

                if (canWin)
                    return true;
            }

            return false;
        }
    }
}