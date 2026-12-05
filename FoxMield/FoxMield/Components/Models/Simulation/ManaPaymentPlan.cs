namespace FoxMield.Components.Models.Simulation
{
    public class ManaPaymentPlan
    {
        public List<ManaActivation> Activations { get; set; } = new();

        public bool CanPay { get; set; }

        public int TotalLifePayment =>
            Activations.Sum(a => a.Ability.LifePayment);

        public int TotalSelfDamage =>
            Activations.Sum(a => a.Ability.SelfDamage);

        public int TotalManaGenerated =>
            Activations.Sum(a => a.Ability.TotalMana);
    }

    public class ManaActivation
    {
        public SimulationCard Source { get; set; } = new();

        public ManaAbility Ability { get; set; } = new();
    }
}