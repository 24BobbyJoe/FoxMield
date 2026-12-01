namespace FoxMield.Components.Models
{
    public class RelatedCard
    {
        public Guid Id { get; set; }

        public string Name { get; set; } = "";

        public string Component { get; set; } = "";

        public string TypeLine { get; set; } = "";

        public Uri? Uri { get; set; }
    }
}