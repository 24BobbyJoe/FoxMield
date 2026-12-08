using FoxMield.Components.Models.Simulation;

namespace FoxMield.Components.Services.Simulation
{
    public class SpellCastingService
    {
        private readonly SimulationEngine simulationEngine;
        private readonly ManaPlanner manaPlanner;

        public SpellCastingService(SimulationEngine simulationEngine, ManaPlanner manaPlanner)
        {
            this.simulationEngine = simulationEngine;
            this.manaPlanner = manaPlanner;
        }

        public bool CanAutoCast(SimulationState state, SimulationCard card, int xValue = 0)
        {
            if (state.HasWon || state.HasLost || state.Turn == 0)
                return false;

            if (!state.Hand.Contains(card) && !state.CommandZone.Contains(card))
                return false;

            if (simulationEngine.IsLand(card))
                return false;

            ManaCost? cost = simulationEngine.GetCastingCost(state, card);

            if (cost == null)
                return false;

            ManaPaymentPlan plan = manaPlanner.CreatePaymentPlan(state, cost, xValue);

            return plan.CanPay;
        }

        public bool AutoCast(SimulationState state, SimulationCard card, int xValue = 0)
        {
            if (!CanAutoCast(state, card, xValue))
                return false;

            ManaCost? cost = simulationEngine.GetCastingCost(state, card);

            if (cost == null)
                return false;

            ManaPaymentPlan plan = manaPlanner.CreatePaymentPlan(state, cost, xValue);

            if (!manaPlanner.ExecutePaymentPlan(state, plan))
                return false;

            return simulationEngine.CastSpell(state, card, xValue);
        }

        public List<SimulationCard> GetCastableCards(SimulationState state)
        {
            return state.Hand
                .Concat(state.CommandZone)
                .Where(c => CanAutoCast(state, c))
                .ToList();
        }
    }
}