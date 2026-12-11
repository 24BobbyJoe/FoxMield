namespace FoxMield.Components.Models
{
    public class ScryfallSearchFilters
    {
        public string Colors { get; set; } = "";
        public string ColorMode { get; set; } = "contains";

        public string ColorIdentity { get; set; } = "";
        public string IdentityMode { get; set; } = "within";

        public int? MinimumManaValue { get; set; }
        public int? MaximumManaValue { get; set; }

        public string ManaCost { get; set; } = "";
        public string CardType { get; set; } = "";
        public string Rarity { get; set; } = "";
        public string SetCode { get; set; } = "";
        public string OracleText { get; set; } = "";
        public string Format { get; set; } = "";

        public bool HasFilters => BuildQuery().Length > 0;

        public string BuildQuery(string? cardName = null)
        {
            var parts = new List<string>();

            if (!string.IsNullOrWhiteSpace(cardName))
            {
                parts.Add($"name:\"{Escape(cardName)}\"");
            }

            AddColorFilter(parts, "c", Colors, ColorMode);
            AddColorFilter(parts, "id", ColorIdentity, IdentityMode);

            if (MinimumManaValue >= 0)
            {
                parts.Add($"mv>={MinimumManaValue}");
            }

            if (MaximumManaValue >= 0)
            {
                parts.Add($"mv<={MaximumManaValue}");
            }

            if (!string.IsNullOrWhiteSpace(ManaCost))
            {
                parts.Add($"m:\"{Escape(ManaCost)}\"");
            }

            if (!string.IsNullOrWhiteSpace(CardType))
            {
                parts.Add($"t:\"{Escape(CardType)}\"");
            }

            if (!string.IsNullOrWhiteSpace(Rarity))
            {
                parts.Add($"r:{Rarity}");
            }

            if (!string.IsNullOrWhiteSpace(SetCode))
            {
                string code = new string(
                    SetCode.ToLowerInvariant()
                        .Where(c => c >= 'a' && c <= 'z' ||
                                    c >= '0' && c <= '9')
                        .ToArray()
                );

                if (code.Length > 0)
                {
                    parts.Add($"set:{code}");
                }
            }

            if (!string.IsNullOrWhiteSpace(OracleText))
            {
                parts.Add($"o:\"{Escape(OracleText)}\"");
            }

            if (!string.IsNullOrWhiteSpace(Format))
            {
                parts.Add($"f:{Format}");
            }

            return string.Join(" ", parts);
        }

        private static void AddColorFilter(
            List<string> parts,
            string prefix,
            string value,
            string mode)
        {
            string input = value.Trim().ToUpperInvariant();

            if (input == "C")
            {
                parts.Add($"{prefix}=c");
                return;
            }

            string letters = new string(
                input.Where(c => "WUBRG".Contains(c))
                    .Distinct()
                    .ToArray()
            ).ToLowerInvariant();

            if (letters.Length == 0)
            {
                return;
            }

            string operation = mode switch
            {
                "exact" => "=",
                "within" => "<=",
                _ => ">="
            };

            parts.Add($"{prefix}{operation}{letters}");
        }

        private static string Escape(string value)
        {
            return value.Trim()
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"");
        }

        public void Clear()
        {
            Colors = "";
            ColorMode = "contains";
            ColorIdentity = "";
            IdentityMode = "within";
            MinimumManaValue = null;
            MaximumManaValue = null;
            ManaCost = "";
            CardType = "";
            Rarity = "";
            SetCode = "";
            OracleText = "";
            Format = "";
        }
    }
}