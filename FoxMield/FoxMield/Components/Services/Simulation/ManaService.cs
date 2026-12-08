using System.Text.RegularExpressions;
using FoxMield.Components.Models.Simulation;

namespace FoxMield.Components.Services.Simulation
{
    public class ManaService
    {
        public ManaCost ParseManaCost(string manaCost)
        {
            ManaCost result = new();

            foreach (Match match in Regex.Matches(manaCost ?? "", @"\{([^{}]+)\}"))
            {
                string symbol = match.Groups[1].Value.ToUpperInvariant();

                if (int.TryParse(symbol, out int generic))
                {
                    result.Generic += generic;
                    continue;
                }

                switch (symbol)
                {
                    case "W":
                        result.White++;
                        break;
                    case "U":
                        result.Blue++;
                        break;
                    case "B":
                        result.Black++;
                        break;
                    case "R":
                        result.Red++;
                        break;
                    case "G":
                        result.Green++;
                        break;
                    case "C":
                        result.Colorless++;
                        break;
                    case "S":
                        result.Snow++;
                        break;
                    case "X":
                        result.VariableSymbols++;
                        break;
                    default:
                        if (symbol.Contains("/P"))
                        {
                            result.PhyrexianSymbols.Add(symbol);
                        }
                        else if (symbol.Contains('/'))
                        {
                            result.HybridSymbols.Add(symbol);
                        }
                        else
                        {
                            result.UnsupportedSymbols.Add(symbol);
                        }
                        break;
                }
            }

            return result;
        }

        public bool CanPay(ManaPool pool, ManaCost cost, int xValue = 0)
        {
            return TryPay(pool.Clone(), cost, xValue);
        }

        public bool TryPay(ManaPool pool, ManaCost cost, int xValue = 0)
        {
            if (!cost.IsSupported || xValue < 0)
                return false;

            ManaPool remaining = pool.Clone();

            if (remaining.White < cost.White ||
                remaining.Blue < cost.Blue ||
                remaining.Black < cost.Black ||
                remaining.Red < cost.Red ||
                remaining.Green < cost.Green ||
                remaining.Colorless < cost.Colorless)
            {
                return false;
            }

            remaining.White -= cost.White;
            remaining.Blue -= cost.Blue;
            remaining.Black -= cost.Black;
            remaining.Red -= cost.Red;
            remaining.Green -= cost.Green;
            remaining.Colorless -= cost.Colorless;

            int generic = cost.Generic + cost.VariableSymbols * xValue;

            if (remaining.Total < generic)
                return false;

            remaining.Colorless = SpendGeneric(remaining.Colorless, ref generic);
            remaining.White = SpendGeneric(remaining.White, ref generic);
            remaining.Blue = SpendGeneric(remaining.Blue, ref generic);
            remaining.Black = SpendGeneric(remaining.Black, ref generic);
            remaining.Red = SpendGeneric(remaining.Red, ref generic);
            remaining.Green = SpendGeneric(remaining.Green, ref generic);

            pool.White = remaining.White;
            pool.Blue = remaining.Blue;
            pool.Black = remaining.Black;
            pool.Red = remaining.Red;
            pool.Green = remaining.Green;
            pool.Colorless = remaining.Colorless;

            return true;
        }

        private int SpendGeneric(int available, ref int required)
        {
            int spent = Math.Min(available, required);

            required -= spent;

            return available - spent;
        }

        public List<string> GetBasicLandMana(SimulationCard card)
        {
            List<string> mana = new();

            string typeLine = card.Data.TypeLine;

            string[] typeParts = typeLine.Split('—', 2);

            if (typeParts.Length < 2)
                return mana;

            string[] subtypes = typeParts[1].Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (subtypes.Contains("Plains"))
                mana.Add("W");

            if (subtypes.Contains("Island"))
                mana.Add("U");

            if (subtypes.Contains("Swamp"))
                mana.Add("B");

            if (subtypes.Contains("Mountain"))
                mana.Add("R");

            if (subtypes.Contains("Forest"))
                mana.Add("G");

            return mana;
        }

        public List<ManaAbility> GetManaAbilities(SimulationCard card)
        {
            List<ManaAbility> abilities = new();

            foreach (string symbol in GetBasicLandMana(card))
            {
                abilities.Add(CreateManaAbility(symbol, 1));
            }

            foreach (Match match in Regex.Matches(card.OracleText, @"(?:^|\n)\s*\{T\}:\s*Add\s+((?:\{[WUBRGC]\})+)\.[ \t]*(?=\r?\n|$|\()", RegexOptions.IgnoreCase))
            {
                ManaAbility ability = new()
                {
                    Description = match.Value.Trim()
                };

                foreach (Match symbolMatch in Regex.Matches(match.Groups[1].Value, @"\{([WUBRGC])\}", RegexOptions.IgnoreCase))
                {
                    string symbol = symbolMatch.Groups[1].Value.ToUpperInvariant();

                    ability.ProducedMana[symbol] = ability.ProducedMana.GetValueOrDefault(symbol) + 1;
                }

                abilities.Add(ability);
            }

            if (Regex.IsMatch(card.OracleText, @"(?:^|\n)\s*\{T\}:\s*Add one mana of any color\.", RegexOptions.IgnoreCase))
            {
                foreach (string symbol in new[] { "W", "U", "B", "R", "G" })
                {
                    abilities.Add(CreateManaAbility(symbol, 1));
                }
            }

            AddConditionalManaAbilities(card, abilities);
            return abilities;
        }

        private ManaAbility CreateManaAbility(string symbol, int quantity)
        {
            return new ManaAbility
            {
                ProducedMana = new Dictionary<string, int>
                {
                    [symbol] = quantity
                },
                Description = $"Add {quantity} {symbol} mana"
            };
        }

        private void AddConditionalManaAbilities(SimulationCard card, List<ManaAbility> abilities)
        {
            string oracleText = card.OracleText;

            foreach (Match match in Regex.Matches(oracleText, @"(?:^|\n)\s*\{T\}:\s*Add\s+(\w+)\s+mana of any one color\.", RegexOptions.IgnoreCase))
            {
                int quantity = ParseQuantity(match.Groups[1].Value);

                if (quantity <= 0)
                    continue;

                foreach (string symbol in new[] { "W", "U", "B", "R", "G" })
                {
                    abilities.Add(CreateManaAbility(symbol, quantity));
                }
            }

            foreach (Match match in Regex.Matches(oracleText, @"(?:^|\n)\s*\{T\}:\s*Add\s+((?:\{[WUBRGC]\})+)\.\s*[^.\n]+ deals (\d+) damage to you\.", RegexOptions.IgnoreCase))
            {
                ManaAbility ability = new()
                {
                    Description = match.Value.Trim(),
                    SelfDamage = int.Parse(match.Groups[2].Value)
                };

                foreach (Match symbolMatch in Regex.Matches(match.Groups[1].Value, @"\{([WUBRGC])\}", RegexOptions.IgnoreCase))
                {
                    string symbol = symbolMatch.Groups[1].Value.ToUpperInvariant();

                    ability.ProducedMana[symbol] = ability.ProducedMana.GetValueOrDefault(symbol) + 1;
                }

                abilities.Add(ability);
            }

            if (Regex.IsMatch(oracleText, @"(?:^|\n)\s*\{T\}:\s*Add one mana of any color in your commander's color identity\.", RegexOptions.IgnoreCase))
            {
                foreach (string symbol in new[] { "W", "U", "B", "R", "G" })
                {
                    ManaAbility ability = CreateManaAbility(symbol, 1);

                    ability.RequiresCommanderColor = true;

                    abilities.Add(ability);
                }
            }

            foreach (Match match in Regex.Matches(oracleText, @"(?:^|\n)\s*\{T\},\s*Pay (\d+) life:\s*Add one mana of any color\.", RegexOptions.IgnoreCase))
            {
                int lifePayment = int.Parse(match.Groups[1].Value);

                foreach (string symbol in new[] { "W", "U", "B", "R", "G" })
                {
                    ManaAbility ability = CreateManaAbility(symbol, 1);

                    ability.LifePayment = lifePayment;

                    abilities.Add(ability);
                }
            }
        }

        private int ParseQuantity(string value)
        {
            if (int.TryParse(value, out int quantity))
                return quantity;

            return value.ToLowerInvariant() switch
            {
                "one" => 1,
                "two" => 2,
                "three" => 3,
                "four" => 4,
                "five" => 5,
                "six" => 6,
                "seven" => 7,
                "eight" => 8,
                "nine" => 9,
                "ten" => 10,
                _ => 0
            };
        }
    }
}