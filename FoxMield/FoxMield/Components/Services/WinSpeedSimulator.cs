
using FoxMield.Components.Models;
using FoxMield.Components.Models.Simulation;
using FoxMield.Components.Services.Simulation;

namespace FoxMield.Components.Services
{
    public class WinSpeedSimulator
    {
        private readonly SimulationEngine simulationEngine;
        private readonly SpellCastingService spellCastingService;
        private readonly CombatService combatService;
        private readonly PermanentService permanentService;

        public WinSpeedSimulator(SimulationEngine simulationEngine, SpellCastingService spellCastingService, CombatService combatService, PermanentService permanentService)
        {
            this.simulationEngine = simulationEngine;
            this.spellCastingService = spellCastingService;
            this.combatService = combatService;
            this.permanentService = permanentService;
        }

        public WinSpeedResult Simulate(Deck deck, List<Card> cards, int gamesToSimulate = 10000, int maximumTurns = 15)
        {
            if (gamesToSimulate <= 0)
                throw new ArgumentOutOfRangeException(nameof(gamesToSimulate));

            if (maximumTurns <= 0)
                throw new ArgumentOutOfRangeException(nameof(maximumTurns));

            Dictionary<DeckEntry, Card> cardDetails = BuildCardDetails(deck, cards);

            SimulationSettings settings = new()
            {
                Simulations = gamesToSimulate,
                MaxTurns = maximumTurns,
                OpponentCount = 3,
                StartingLife = 40,
                OpeningHandSize = 7,
                DrawOnFirstTurn = true,
                AllowMulligans = true,
                FreeFirstMulligan = true,
                EnableCombatWins = true,
                EnableCommanderDamage = true
            };

            WinSpeedResult result = new()
            {
                GamesSimulated = gamesToSimulate,
                EarliestWinTurn = 0
            };

            Dictionary<int, int> gamesReachingTurn = new();

            List<int> winTurns = new();

            Random random = new();

            for (int turn = 1; turn <= maximumTurns; turn++)
            {
                result.WinsByTurn[turn] = 0;
                result.ManaPerTurn[turn] = 0;
                result.LandsPerTurn[turn] = 0;
                result.AverageManaByTurn[turn] = 0;
                result.AverageLandsByTurn[turn] = 0;

                gamesReachingTurn[turn] = 0;
            }

            for (int game = 0; game < gamesToSimulate; game++)
            {
                SimulationState state = simulationEngine.CreateSimulation(cardDetails, settings, random);

                HandleOpeningHand(state, settings, random);

                while (state.Turn < maximumTurns && !state.HasWon && !state.HasLost)
                {
                    simulationEngine.BeginTurn(state, settings);

                    if (state.HasWon || state.HasLost)
                        break;

                    PlayAvailableLands(state);

                    int turn = state.Turn;

                    gamesReachingTurn[turn]++;

                    result.ManaPerTurn[turn] += EstimateAvailableMana(state);

                    result.LandsPerTurn[turn] += state.Battlefield.Count(simulationEngine.IsLand);

                    ExecuteMainPhase(state);

                    if (!state.HasWon && !state.HasLost)
                    {
                        state.Mana.Clear();

                        ExecuteCombatPhase(state, settings);
                    }

                    if (!state.HasWon && !state.HasLost)
                    {
                        state.Mana.Clear();

                        ExecuteMainPhase(state);
                    }

                    state.Mana.Clear();
                }

                if (state.HasWon && !state.HasLost)
                {
                    result.GamesWon++;

                    result.WinsByTurn[state.Turn]++;

                    winTurns.Add(state.Turn);
                }
            }

            for (int turn = 1; turn <= maximumTurns; turn++)
            {
                int games = gamesReachingTurn[turn];

                if (games == 0)
                    continue;

                result.AverageManaByTurn[turn] = (double)result.ManaPerTurn[turn] / games;

                result.AverageLandsByTurn[turn] = (double)result.LandsPerTurn[turn] / games;
            }

            if (winTurns.Count > 0)
            {
                winTurns.Sort();

                result.EarliestWinTurn = winTurns[0];

                result.AverageWinTurn = winTurns.Average();

                int middle = winTurns.Count / 2;

                result.MedianWinTurn = winTurns.Count % 2 == 0
                    ? (winTurns[middle - 1] + winTurns[middle]) / 2.0
                    : winTurns[middle];
            }

            return result;
        }

        private Dictionary<DeckEntry, Card> BuildCardDetails(Deck deck, List<Card> cards)
        {
            Dictionary<DeckEntry, Card> cardDetails = new();

            Dictionary<string, Card> cardsByName = new(StringComparer.OrdinalIgnoreCase);

            foreach (Card card in cards)
            {
                cardsByName.TryAdd(card.Name.Trim(), card);

                string[] faceNames = card.Name.Split("//", StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

                if (faceNames.Length > 1)
                {
                    foreach (string faceName in faceNames)
                    {
                        cardsByName.TryAdd(faceName, card);
                    }
                }
            }

            List<string> missingCards = new();

            foreach (DeckEntry entry in deck.Cards)
            {
                if (entry.Section != "Commander" && entry.Section != "Main Deck")
                    continue;

                if (!cardsByName.TryGetValue(entry.Name.Trim(), out Card? card))
                {
                    missingCards.Add(entry.Name);
                    continue;
                }

                cardDetails.Add(entry, card);
            }

            if (missingCards.Count > 0)
            {
                throw new InvalidOperationException($"Missing card data: {string.Join(", ", missingCards)}");
            }

            return cardDetails;
        }

        private void HandleOpeningHand(SimulationState state, SimulationSettings settings, Random random)
        {
            const int maximumMulligans = 3;

            while (settings.AllowMulligans && state.MulligansTaken < maximumMulligans)
            {
                int lands = state.Hand.Count(simulationEngine.IsLand);

                int ramp = state.Hand.Count(c => IsRampCard(c) && c.Data.Cmc <= 3);

                bool acceptableHand = lands >= 2 && lands <= 5;

                if (lands == 2 && ramp > 0)
                    acceptableHand = true;

                if (acceptableHand)
                    break;

                if (!simulationEngine.Mulligan(state, settings, random))
                    break;
            }

            while (state.CardsToBottom > 0 && state.Hand.Count > 0)
            {
                SimulationCard card = state.Hand
                    .OrderBy(c => GetOpeningCardPriority(state, c))
                    .First();

                if (!simulationEngine.BottomOpeningCard(state, card))
                    throw new InvalidOperationException("Unable to bottom opening hand card.");
            }

            if (!simulationEngine.KeepOpeningHand(state))
                throw new InvalidOperationException("Unable to keep opening hand.");
        }

        private double GetOpeningCardPriority(SimulationState state, SimulationCard card)
        {
            if (simulationEngine.IsLand(card))
            {
                int lands = state.Hand.Count(simulationEngine.IsLand);

                return lands > 4 ? 5 : 100;
            }

            double priority = 20 - card.Data.Cmc;

            if (IsRampCard(card))
                priority += 30;

            if (IsCardDraw(card))
                priority += 15;

            return priority;
        }

        private bool IsRampCard(SimulationCard card)
        {
            if (simulationEngine.IsLand(card))
                return false;

            string text = card.OracleText;

            return text.Contains("Add {", StringComparison.OrdinalIgnoreCase)
                || text.Contains("mana of any", StringComparison.OrdinalIgnoreCase)
                || text.Contains("additional land", StringComparison.OrdinalIgnoreCase)
                || (text.Contains("search your library", StringComparison.OrdinalIgnoreCase)
                    && text.Contains("land card", StringComparison.OrdinalIgnoreCase)
                    && text.Contains("battlefield", StringComparison.OrdinalIgnoreCase));
        }

        private bool IsCardDraw(SimulationCard card)
        {
            string text = card.OracleText;

            return text.Contains("draw a card", StringComparison.OrdinalIgnoreCase)
                || text.Contains("draw two cards", StringComparison.OrdinalIgnoreCase)
                || text.Contains("draw three cards", StringComparison.OrdinalIgnoreCase)
                || text.Contains("draw X cards", StringComparison.OrdinalIgnoreCase);
        }

        private void PlayAvailableLands(SimulationState state)
        {
            while (!state.HasWon && !state.HasLost && state.LandsPlayedThisTurn < state.AllowedLandDrops)
            {
                SimulationCard? land = state.Hand
                    .Where(simulationEngine.IsLand)
                    .Where(c => simulationEngine.CanPlayLand(state, c))
                    .OrderByDescending(GetLandPriority)
                    .FirstOrDefault();

                if (land == null)
                    break;

                if (!simulationEngine.PlayLand(state, land))
                    break;
            }
        }

        private double GetLandPriority(SimulationCard card)
        {
            double priority = 10;

            string text = card.OracleText;

            if (text.Contains("enters tapped", StringComparison.OrdinalIgnoreCase)
                || text.Contains("enters the battlefield tapped", StringComparison.OrdinalIgnoreCase))
            {
                priority -= 10;
            }

            if (text.Contains("Add {C}{C}{C}", StringComparison.OrdinalIgnoreCase))
                priority += 20;
            else if (text.Contains("Add {C}{C}", StringComparison.OrdinalIgnoreCase))
                priority += 10;

            if (text.Contains("deals 2 damage to you", StringComparison.OrdinalIgnoreCase))
                priority -= 2;

            return priority;
        }

        private int EstimateAvailableMana(SimulationState state)
        {
            int total = state.Mana.Total;

            foreach (SimulationCard card in state.Battlefield)
            {
                int availableMana = simulationEngine.GetAvailableManaAbilities(state, card)
                    .Where(a => a.RequiresTap && !a.RequiresSacrifice && a.ActivationCost == null)
                    .Select(a => a.TotalMana)
                    .DefaultIfEmpty(0)
                    .Max();

                total += availableMana;
            }

            return total;
        }

        private double GetSpellPriority(SimulationState state, SimulationCard card)
        {
            double priority = 10;

            if (IsRampCard(card))
                priority += state.Turn <= 5 ? 40 : 15;

            if (IsCardDraw(card))
                priority += 25;

            if (card.IsCommander)
                priority += 30;

            if (simulationEngine.IsCreature(card))
            {
                priority += 15;

                priority += Math.Max(0, permanentService.GetPower(card)) * 2;
            }

            if (card.Data.TypeLine.Contains("Equipment", StringComparison.OrdinalIgnoreCase))
                priority += 10;

            priority -= card.Data.Cmc;

            return priority;
        }

        private void ExecuteMainPhase(SimulationState state)
        {
            const int maximumActions = 100;

            int actions = 0;

            PlayAvailableLands(state);

            while (!state.HasWon && !state.HasLost && actions < maximumActions)
            {
                SimulationCard? card = spellCastingService.GetCastableCards(state)
                    .OrderByDescending(c => GetSpellPriority(state, c))
                    .FirstOrDefault();

                if (card == null)
                    break;

                if (!spellCastingService.AutoCast(state, card))
                    break;

                actions++;

                PlayAvailableLands(state);
            }
        }

        private void ExecuteCombatPhase(SimulationState state, SimulationSettings settings)
        {
            List<SimulationCard> attackers = combatService.GetAvailableAttackers(state)
                .OrderByDescending(c => c.IsCommander)
                .ThenByDescending(c => permanentService.GetPower(c))
                .ToList();

            foreach (SimulationCard attacker in attackers)
            {
                if (state.HasWon || state.HasLost)
                    break;

                if (permanentService.GetPower(attacker) <= 0)
                    continue;

                SimulationOpponent? opponent = SelectAttackTarget(state, attacker, settings);

                if (opponent == null)
                    break;

                combatService.Attack(state, attacker, opponent, settings);
            }

            combatService.EndCombat(state);
        }

        private SimulationOpponent? SelectAttackTarget(SimulationState state, SimulationCard attacker, SimulationSettings settings)
        {
            IEnumerable<SimulationOpponent> opponents = state.Opponents
                .Where(o => !o.IsDefeated);

            if (attacker.Data.Keywords.Contains("Infect", StringComparer.OrdinalIgnoreCase))
            {
                return opponents
                    .OrderByDescending(o => o.PoisonCounters)
                    .ThenBy(o => o.Life)
                    .FirstOrDefault();
            }

            if (attacker.IsCommander && settings.EnableCommanderDamage)
            {
                return opponents
                    .OrderByDescending(o => o.CommanderDamage.GetValueOrDefault(attacker.InstanceId))
                    .ThenBy(o => o.Life)
                    .FirstOrDefault();
            }

            return opponents
                .OrderBy(o => o.Life)
                .FirstOrDefault();
        }
    }
}
