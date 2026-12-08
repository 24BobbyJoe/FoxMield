namespace FoxMield.Components.Models.Simulation
{
    public class CombatResult
    {
        public bool Successful { get; set; }

        public int DamageDealt { get; set; }
        public int CommanderDamageDealt { get; set; }
        public int PoisonCountersAdded { get; set; }
        public int LifeGained { get; set; }

        public bool OpponentDefeated { get; set; }
        public bool GameWon { get; set; }

        public string ErrorMessage { get; set; } = "";
    }
}