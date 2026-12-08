namespace FoxMield.Components.Models
{
    public class SimulatedGameResult
    {
        public bool Won { get; set; }

        public int WinningTurn { get; set; }

        public int LandsPlayed { get; set; }

        public int RampCardsPlayed { get; set; }

        public int TotalManaProduced { get; set; }
    }
}