namespace FoxMield.Components.Models.Simulation
{
    public class ManaAbility
    {
        public Dictionary<string, int> ProducedMana { get; set; } = new();

        public bool RequiresTap { get; set; } = true;

        public int TotalMana => ProducedMana.Values.Sum();

        public string Description { get; set; } = "";

        public int LifePayment { get; set; }
        public int SelfDamage { get; set; }

        public bool RequiresSacrifice { get; set; }
        public bool RequiresCommanderColor { get; set; }
        public bool RequiresUnrestrictedMana { get; set; }

        public ManaCost? ActivationCost { get; set; }
    }
}