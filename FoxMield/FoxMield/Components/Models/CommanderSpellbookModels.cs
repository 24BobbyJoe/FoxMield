using System.Text.Json.Serialization;

namespace FoxMield.Components.Models
{
    public class SpellbookDeckRequest
    {
        [JsonPropertyName("commanders")]
        public List<SpellbookCardEntry> Commanders { get; set; } = new();

        [JsonPropertyName("main")]
        public List<SpellbookCardEntry> Main { get; set; } = new();
    }

    public class SpellbookCardEntry
    {
        [JsonPropertyName("card")]
        public string Card { get; set; } = "";

        [JsonPropertyName("quantity")]
        public int Quantity { get; set; } = 1;
    }

    public class SpellbookResponse
    {
        public SpellbookResults Results { get; set; } = new();
    }

    public class SpellbookResults
    {
        public List<SpellbookCombo> Included { get; set; } = new();
        public List<SpellbookCombo> AlmostIncluded { get; set; } = new();
    }

    public class SpellbookCombo
    {
        public string Id { get; set; } = "";
        public List<SpellbookCardUse> Uses { get; set; } = new();
        public List<SpellbookOutcome> Produces { get; set; } = new();
        public string Description { get; set; } = "";
        public string ManaNeeded { get; set; } = "";
        public int ManaValueNeeded { get; set; }
        public string EasyPrerequisites { get; set; } = "";
        public string NotablePrerequisites { get; set; } = "";
        public int CardCount => Uses.Sum(c => c.Quantity);
        public int UniqueCardCount => Uses.Select(c => c.Card.Id).Distinct().Count();
    }

    public class SpellbookCardUse
    {
        public SpellbookCard Card { get; set; } = new();
        public int Quantity { get; set; }
        public List<string> ZoneLocations { get; set; } = new();
        public bool MustBeCommander { get; set; }
    }

    public class SpellbookCard
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public Guid OracleId { get; set; }
        public string TypeLine { get; set; } = "";
        public string? ImageUriFrontNormal { get; set; }
    }

    public class SpellbookOutcome
    {
        public SpellbookFeature Feature { get; set; } = new();
        public int Quantity { get; set; }
    }

    public class SpellbookFeature
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public bool Uncountable { get; set; }
    }
}
