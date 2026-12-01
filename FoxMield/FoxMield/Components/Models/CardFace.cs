namespace FoxMield.Components.Models
{
    public class CardFace
    {
        public string Name { get; set; } = "";

        public string ManaCost { get; set; } = "";

        public double? Cmc { get; set; }

        public string TypeLine { get; set; } = "";

        public string Color { get; set; } = "";

        public string? OracleText { get; set; }

        public string? Power { get; set; }

        public string? Toughness { get; set; }

        public string? Loyalty { get; set; }

        public string? Defense { get; set; }

        public Dictionary<string, Uri> ImageUris { get; set; } = new();
    }
}