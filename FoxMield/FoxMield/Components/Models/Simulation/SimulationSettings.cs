namespace FoxMield.Components.Models.Simulation
{
    public class SimulationSettings
    {
        public int Simulations { get; set; } = 10000;
        public int MaxTurns { get; set; } = 20;

        public int OpponentCount { get; set; } = 3;
        public int StartingLife { get; set; } = 40;
        public int OpeningHandSize { get; set; } = 7;

        public int CardsPerTurn { get; set; } = 1;

        public bool DrawOnFirstTurn { get; set; } = true;
        public bool AllowMulligans { get; set; } = true;
        public bool FreeFirstMulligan { get; set; } = true;

        public bool EnableComboWins { get; set; } = true;
        public bool EnableCombatWins { get; set; } = true;
        public bool EnableCommanderDamage { get; set; } = true;
        public bool EnableAlternateWins { get; set; } = true;

        public int? RandomSeed { get; set; }
    }
}