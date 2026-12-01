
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
            List<Card> library = new();

            foreach (DeckEntry entry in deck.Cards)
            {
                if (entry.Section != "Main Deck")
                    continue;

                Card? card = cards.FirstOrDefault(c =>
                    c.Name.Equals(
                        entry.Name,
                        StringComparison.OrdinalIgnoreCase));

                if (card == null)
                    continue;

                for (int i = 0; i < entry.Quantity; i++)
                {
                    library.Add(card);
                }
            }

            WinSpeedResult result = new()
            {
                GamesSimulated = gamesToSimulate
            };

            HashSet<Guid> directWinConditions = cards
                .Where(card => _cardAnalysisService
                    .AnalyzeCard(card).IsDirectWinCondition)
                .Select(card => card.Id)
                .ToHashSet();

            Dictionary<int, int> manaTotals = new();
            Dictionary<int, int> landTotals = new();

            List<int> winningTurns = new();

            for (int turn = 1; turn <= maximumTurns; turn++)
            {
                manaTotals[turn] = 0;
                landTotals[turn] = 0;
                result.WinsByTurn[turn] = 0;
            }

            for (int game = 0; game < gamesToSimulate; game++)
            {
                List<Card> shuffledLibrary = library.ToList();

                for (int i = shuffledLibrary.Count - 1; i > 0; i--)
                {
                    int j = Random.Shared.Next(i + 1);

                    (shuffledLibrary[i], shuffledLibrary[j]) =
                        (shuffledLibrary[j], shuffledLibrary[i]);
                }

                List<Card> hand = shuffledLibrary.Take(7).ToList();

                shuffledLibrary.RemoveRange(
                    0,
                    Math.Min(7, shuffledLibrary.Count));

                List<int> manaPermanents = new();

                int landsPlayed = 0;

                for (int turn = 1; turn <= maximumTurns; turn++)
                {
                    if (turn > 1 && shuffledLibrary.Count > 0)
                    {
                        hand.Add(shuffledLibrary[0]);
                        shuffledLibrary.RemoveAt(0);
                    }

                    Card? land = hand.FirstOrDefault(c =>
                        c.TypeLine.Contains(
                            "Land",
                            StringComparison.OrdinalIgnoreCase));

                    if (land != null)
                    {
                        hand.Remove(land);
                        landsPlayed++;
                    }

                    int manaAvailable = landsPlayed +
                        manaPermanents.Sum();

                    Card? manaSource = null;
                    int manaProduction = 0;

                    foreach (Card card in hand)
                    {
                        string type = card.TypeLine.ToLowerInvariant();

                        bool isPermanent =
                            type.Contains("artifact") ||
                            type.Contains("creature") ||
                            type.Contains("enchantment") ||
                            type.Contains("planeswalker") ||
                            type.Contains("battle");

                        if (!isPermanent ||
                            type.Contains("land") ||
                            card.Cmc > manaAvailable)
                        {
                            continue;
                        }

                        string oracle =
                            card.OracleText?.ToLowerInvariant() ?? "";

                        int cardProduction = 0;

                        foreach (string line in oracle.Split('\n'))
                        {
                            int addIndex = line.IndexOf(
                                "add ",
                                StringComparison.OrdinalIgnoreCase);

                            if (addIndex < 0)
                                continue;

                            int position = addIndex + 4;
                            int amount = 0;

                            while (position < line.Length &&
                                   line[position] == '{')
                            {
                                int closingBrace =
                                    line.IndexOf('}', position);

                                if (closingBrace < 0)
                                    break;

                                amount++;
                                position = closingBrace + 1;
                            }

                            if (amount == 0)
                            {
                                string effect = line[position..].TrimStart();

                                if (effect.StartsWith("one mana") ||
                                    effect.StartsWith("a mana") ||
                                    effect.StartsWith("an mana"))
                                    amount = 1;
                                else if (effect.StartsWith("two mana"))
                                    amount = 2;
                                else if (effect.StartsWith("three mana"))
                                    amount = 3;
                                else if (effect.StartsWith("four mana"))
                                    amount = 4;
                            }

                            cardProduction = Math.Max(
                                cardProduction,
                                amount);
                        }

                        if (cardProduction > manaProduction)
                        {
                            manaSource = card;
                            manaProduction = cardProduction;
                        }
                    }

                    if (manaSource != null)
                    {
                        manaAvailable -= (int)Math.Ceiling(manaSource.Cmc);

                        hand.Remove(manaSource);
                        manaPermanents.Add(manaProduction);
                    }

                    Card? winCondition = hand.FirstOrDefault(card =>
                        directWinConditions.Contains(card.Id) &&
                        card.Cmc <= manaAvailable);

                    if (winCondition != null)
                    {
                        result.GamesWon++;
                        result.WinsByTurn[turn]++;
                        winningTurns.Add(turn);

                        if (result.EarliestWinTurn == 0 ||
                            turn < result.EarliestWinTurn)
                        {
                            result.EarliestWinTurn = turn;
                        }

                        break;
                    }

                    manaTotals[turn] += manaAvailable;
                    landTotals[turn] += landsPlayed;
                }
            }

            for (int turn = 1; turn <= maximumTurns; turn++)
            {
                result.AverageManaByTurn[turn] =
                    manaTotals[turn] / (double)gamesToSimulate;

                result.AverageLandsByTurn[turn] =
                    landTotals[turn] / (double)gamesToSimulate;
            }

            if (winningTurns.Count > 0)
            {
                winningTurns.Sort();

                result.AverageWinTurn = winningTurns.Average();

                int middle = winningTurns.Count / 2;

                if (winningTurns.Count % 2 == 0)
                {
                    result.MedianWinTurn =
                        (winningTurns[middle - 1] +
                         winningTurns[middle]) / 2.0;
                }
                else
                {
                    result.MedianWinTurn = winningTurns[middle];
                }
            }

            return result;
        }
    }
}
