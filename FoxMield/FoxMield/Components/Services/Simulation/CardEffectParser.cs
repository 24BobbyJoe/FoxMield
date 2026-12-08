using System.Text.RegularExpressions;
using FoxMield.Components.Models.Simulation;

namespace FoxMield.Components.Services.Simulation
{
    public class CardEffectParser
    {
        public List<CardEffect> ParseEffects(SimulationCard card)
        {
            List<CardEffect> effects = new();

            foreach (string line in card.OracleText.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                string text = line.Trim();

                ParseDrawEffects(text, effects);
                ParseLifeEffects(text, effects);
                ParseDamageEffects(text, effects);
                ParseLandDropEffects(text, effects);
                ParseManaEffects(text, effects);
                ParseWinEffects(text, effects);
            }

            return effects;
        }

        private void ParseDrawEffects(string text, List<CardEffect> effects)
        {
            Match match = Regex.Match(text, @"^(?:You )?draw (a|one|two|three|four|five|six|seven|eight|nine|ten|\d+) cards?\.$", RegexOptions.IgnoreCase);

            if (!match.Success)
                return;

            int quantity = ParseQuantity(match.Groups[1].Value);

            if (quantity <= 0)
                return;

            effects.Add(new CardEffect
            {
                Type = EffectType.DrawCards,
                Trigger = EffectTrigger.SpellResolution,
                Target = EffectTarget.Controller,
                Quantity = quantity,
                OriginalText = text
            });
        }

        private int ParseQuantity(string value)
        {
            if (int.TryParse(value, out int quantity))
                return quantity;

            return value.ToLowerInvariant() switch
            {
                "a" or "one" => 1,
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

        private void ParseLifeEffects(string text, List<CardEffect> effects)
        {
            Match match = Regex.Match(text, @"^(?:You )?(gain|lose) (\d+) life\.$", RegexOptions.IgnoreCase);

            if (!match.Success)
                return;

            effects.Add(new CardEffect
            {
                Type = match.Groups[1].Value.Equals("gain", StringComparison.OrdinalIgnoreCase)
                    ? EffectType.GainLife
                    : EffectType.LoseLife,

                Trigger = EffectTrigger.SpellResolution,
                Target = EffectTarget.Controller,
                Quantity = int.Parse(match.Groups[2].Value),
                OriginalText = text
            });
        }

        private void ParseDamageEffects(string text, List<CardEffect> effects)
        {
            Match match = Regex.Match(text, @"^Each opponent loses (\d+) life\.$", RegexOptions.IgnoreCase);

            if (!match.Success)
                return;

            effects.Add(new CardEffect
            {
                Type = EffectType.LoseLife,
                Trigger = EffectTrigger.SpellResolution,
                Target = EffectTarget.EachOpponent,
                Quantity = int.Parse(match.Groups[1].Value),
                OriginalText = text
            });
        }

        private void ParseLandDropEffects(string text, List<CardEffect> effects)
        {
            Match match = Regex.Match(text, @"^You may play (an|one|two|three|\d+) additional lands? (on each of your turns|this turn)\.$", RegexOptions.IgnoreCase);

            if (!match.Success)
                return;

            string quantityText = match.Groups[1].Value.ToLowerInvariant();

            int quantity = quantityText == "an"
                ? 1
                : ParseQuantity(quantityText);

            bool isStatic = match.Groups[2].Value.Equals("on each of your turns", StringComparison.OrdinalIgnoreCase);

            effects.Add(new CardEffect
            {
                Type = EffectType.AdditionalLandDrops,
                Trigger = isStatic ? EffectTrigger.Static : EffectTrigger.SpellResolution,
                Target = EffectTarget.Controller,
                Quantity = quantity,
                OriginalText = text
            });
        }

        private void ParseManaEffects(string text, List<CardEffect> effects)
        {
            Match match = Regex.Match(text, @"^Add ((?:\{[WUBRGC]\})+)\.$", RegexOptions.IgnoreCase);

            if (!match.Success)
                return;

            CardEffect effect = new()
            {
                Type = EffectType.AddMana,
                Trigger = EffectTrigger.SpellResolution,
                Target = EffectTarget.Controller,
                OriginalText = text
            };

            foreach (Match symbolMatch in Regex.Matches(match.Groups[1].Value, @"\{([WUBRGC])\}", RegexOptions.IgnoreCase))
            {
                string symbol = symbolMatch.Groups[1].Value.ToUpperInvariant();

                int quantity = int.TryParse(effect.Parameters.GetValueOrDefault(symbol), out int existing)
                    ? existing
                    : 0;

                effect.Parameters[symbol] = (quantity + 1).ToString();
                effect.Quantity++;
            }

            effects.Add(effect);
        }

        private void ParseWinEffects(string text, List<CardEffect> effects)
        {
            if (!text.Equals("You win the game.", StringComparison.OrdinalIgnoreCase))
                return;

            effects.Add(new CardEffect
            {
                Type = EffectType.WinGame,
                Trigger = EffectTrigger.SpellResolution,
                Target = EffectTarget.Controller,
                OriginalText = text
            });
        }
    }
}