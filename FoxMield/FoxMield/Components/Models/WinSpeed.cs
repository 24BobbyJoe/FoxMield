using System.ComponentModel.DataAnnotations;

namespace FoxMield.Components.Models
{
    public class WinSpeedResult
    {
        public int Simulations { get; set; }
        public int SuccessfulSimulations { get; set; }
        public int MaxTurns { get; set; }
        public int? EarliestWinTurn { get; set; }
        public int? MedianWinTurn { get; set; }
        public double? AverageWinTurn { get; set; }
        public List<TurnProbability> TurnProbabilities { get; set; } = new();
        public List<ComboSpeedResult> ComboResults { get; set; } = new();
        public double WinProbability => Simulations == 0 ? 0 : (double)SuccessfulSimulations / Simulations * 100;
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
    public class TurnProbability
    {
        public int Turn { get; set; }
        public int Wins { get; set; }
        public int CumulativeWins { get; set; }
        public double Probability { get; set; }
    }

    public class ComboSpeedResult
    {
        [Required]
        public string ComboId { get; set; }
        public List<string> RequiredCards { get; set; } = new();
        public List<string> Outcomes { get; set; } = new();

        public double CastingMana { get; set; }
        public int AdditionalMana { get; set; }
        public double TotalMana => CastingMana + AdditionalMana;

        public bool IsWinCondition { get; set; }

        public int? EarliestAssemblyTurn { get; set; }
        public double? AverageAssemblyTurn { get; set; }
        public double AssemblyProbability { get; set; }

        public List<string> RequiredCommanders { get; set; } = new();
        public List<string> RequiredLibraryCards { get; set; } = new();
        public List<string> MissingCardData { get; set; } = new();

        public bool HasCompleteCardData => MissingCardData.Count == 0;
    }
}
