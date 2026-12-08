namespace FoxMield.Components.Models.Simulation
{
    public class ManaCost
    {
        public int Generic { get; set; }
        public int White { get; set; }
        public int Blue { get; set; }
        public int Black { get; set; }
        public int Red { get; set; }
        public int Green { get; set; }
        public int Colorless { get; set; }
        public int Snow { get; set; }
        public int VariableSymbols { get; set; }

        public List<string> HybridSymbols { get; set; } = new();
        public List<string> PhyrexianSymbols { get; set; } = new();
        public List<string> UnsupportedSymbols { get; set; } = new();

        public int FixedManaValue =>
            Generic + White + Blue + Black + Red + Green + Colorless + Snow;

        public bool IsSupported =>
            Snow == 0 &&
            HybridSymbols.Count == 0 &&
            PhyrexianSymbols.Count == 0 &&
            UnsupportedSymbols.Count == 0;
    }
}