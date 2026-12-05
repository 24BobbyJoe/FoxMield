using FoxMield.Components.Models.Simulation;

namespace FoxMield.Components.Services.Simulation
{
    public class ManaPlanner
    {
        private readonly ManaService manaService;
        private readonly SimulationEngine simulationEngine;

        public ManaPlanner(ManaService manaService, SimulationEngine simulationEngine)
        {
            this.manaService = manaService;
            this.simulationEngine = simulationEngine;
        }

        public ManaPaymentPlan CreatePaymentPlan(SimulationState state, ManaCost cost, int xValue = 0)
        {
            ManaPaymentPlan plan = new();
            ManaPool availableMana = state.Mana.Clone();

            if (!cost.IsSupported || xValue < 0)
                return plan;

            if (manaService.CanPay(availableMana, cost, xValue))
            {
                plan.CanPay = true;
                return plan;
            }

            List<SimulationCard> sources = state.Battlefield.ToList();

            int remainingLife = state.Life;

            while (sources.Count > 0)
            {
                ManaActivation? bestActivation = null;
                int bestScore = int.MinValue;

                foreach (SimulationCard source in sources)
                {
                    foreach (ManaAbility ability in simulationEngine.GetAvailableManaAbilities(state, source))
                    {
                        if (ability.ActivationCost != null || ability.RequiresSacrifice || !ability.RequiresTap)
                            continue;

                        if (ability.LifePayment + ability.SelfDamage >= remainingLife)
                            continue;

                        int score = ScoreAbility(availableMana, cost, ability);

                        if (score > bestScore)
                        {
                            bestScore = score;

                            bestActivation = new ManaActivation
                            {
                                Source = source,
                                Ability = ability
                            };
                        }
                    }
                }

                if (bestActivation == null)
                    break;

                foreach (var mana in bestActivation.Ability.ProducedMana)
                {
                    availableMana.AddMana(mana.Key, mana.Value);
                }

                remainingLife -= bestActivation.Ability.LifePayment;
                remainingLife -= bestActivation.Ability.SelfDamage;

                plan.Activations.Add(bestActivation);

                sources.Remove(bestActivation.Source);

                if (manaService.CanPay(availableMana, cost, xValue))
                {
                    plan.CanPay = true;
                    return plan;
                }
            }

            plan.Activations.Clear();

            return plan;
        }

        private int ScoreAbility(ManaPool pool, ManaCost cost, ManaAbility ability)
        {
            int score = ability.TotalMana * 10;

            score += GetRequirementScore(pool, ability, "W", cost.White);
            score += GetRequirementScore(pool, ability, "U", cost.Blue);
            score += GetRequirementScore(pool, ability, "B", cost.Black);
            score += GetRequirementScore(pool, ability, "R", cost.Red);
            score += GetRequirementScore(pool, ability, "G", cost.Green);
            score += GetRequirementScore(pool, ability, "C", cost.Colorless);

            score -= ability.LifePayment * 5;
            score -= ability.SelfDamage * 5;

            return score;
        }

        private int GetRequirementScore(ManaPool pool, ManaAbility ability, string symbol, int required)
        {
            int deficit = Math.Max(0, required - pool.GetMana(symbol));

            int produced = ability.ProducedMana.GetValueOrDefault(symbol);

            return Math.Min(deficit, produced) * 100;
        }

        private bool AreEquivalent(ManaAbility first, ManaAbility second)
        {
            return first.RequiresTap == second.RequiresTap &&
                   first.RequiresSacrifice == second.RequiresSacrifice &&
                   first.RequiresCommanderColor == second.RequiresCommanderColor &&
                   first.LifePayment == second.LifePayment &&
                   first.SelfDamage == second.SelfDamage &&
                   first.ActivationCost == null &&
                   second.ActivationCost == null &&
                   first.ProducedMana.Count == second.ProducedMana.Count &&
                   first.ProducedMana.All(m => second.ProducedMana.GetValueOrDefault(m.Key) == m.Value);
        }

        public bool ExecutePaymentPlan(SimulationState state, ManaPaymentPlan plan)
        {
            if (!plan.CanPay || state.HasWon || state.HasLost)
                return false;

            List<(SimulationCard Source, int AbilityIndex)> activations = new();

            HashSet<Guid> usedSources = new();

            int remainingLife = state.Life;

            foreach (ManaActivation activation in plan.Activations)
            {
                if (!usedSources.Add(activation.Source.InstanceId))
                    return false;

                List<ManaAbility> abilities = simulationEngine.GetAvailableManaAbilities(state, activation.Source);

                int abilityIndex = abilities.FindIndex(a => AreEquivalent(a, activation.Ability));

                if (abilityIndex < 0)
                    return false;

                remainingLife -= activation.Ability.LifePayment;
                remainingLife -= activation.Ability.SelfDamage;

                if (remainingLife <= 0)
                    return false;

                activations.Add((activation.Source, abilityIndex));
            }

            foreach (var activation in activations)
            {
                if (!simulationEngine.TapForMana(state, activation.Source, activation.AbilityIndex))
                    return false;
            }

            return true;
        }


    }
}