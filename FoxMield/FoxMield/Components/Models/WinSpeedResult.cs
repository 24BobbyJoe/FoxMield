namespace FoxMield.Components.Models
{
    public class WinSpeedResult
    {
        public int GamesSimulated { get; set; }

        public int GamesWon { get; set; }

        public int EarliestWinTurn { get; set; }

        public double AverageWinTurn { get; set; }

        public double MedianWinTurn { get; set; }

        public Dictionary<int, int> WinsByTurn { get; set; } = new();

        public Dictionary<int, double> AverageManaByTurn { get; set; } = new();

        public Dictionary<int, double> AverageLandsByTurn { get; set; } = new();

        public Dictionary<int, double> ManaPerTurn { get; set; } = new();

        public Dictionary<int, double> LandsPerTurn { get; set; } = new();
    }
}