using FoxMield.Components.Models.Simulation;

namespace FoxMield.Components.Services.Simulation
{
    public class CombatService
    {
        private readonly SimulationEngine simulationEngine;
        private readonly PermanentService permanentService;
        private readonly CardEffectExecutor cardEffectExecutor;

        public CombatService(SimulationEngine simulationEngine, PermanentService permanentService, CardEffectExecutor cardEffectExecutor)
        {
            this.simulationEngine = simulationEngine;
            this.permanentService = permanentService;
            this.cardEffectExecutor = cardEffectExecutor;
        }

        public bool HasKeyword(SimulationCard card, string keyword)
        {
            return card.Data.Keywords.Contains(keyword, StringComparer.OrdinalIgnoreCase);
        }

        public bool CanAttack(SimulationState state, SimulationCard card)
        {
            if (state.HasWon || state.HasLost || state.Turn == 0)
                return false;

            if (state.CombatCompleted)
                return false;

            if (!state.Battlefield.Contains(card))
                return false;

            if (!simulationEngine.IsCreature(card))
                return false;

            if (card.IsTapped || card.HasAttackedThisTurn)
                return false;

            if (HasKeyword(card, "Defender"))
                return false;

            if (card.HasSummoningSickness(state.Turn) && !HasKeyword(card, "Haste"))
                return false;

            return true;
        }

        public List<SimulationCard> GetAvailableAttackers(SimulationState state)
        {
            return state.Battlefield
                .Where(card => CanAttack(state, card))
                .ToList();
        }

        public CombatResult Attack(SimulationState state, SimulationCard attacker, SimulationOpponent opponent, SimulationSettings settings)
        {
            CombatResult result = new();

            if (!CanAttack(state, attacker))
            {
                result.ErrorMessage = "This creature cannot attack.";
                return result;
            }

            if (!state.Opponents.Contains(opponent) || opponent.IsDefeated)
            {
                result.ErrorMessage = "Invalid opponent.";
                return result;
            }

            attacker.HasAttackedThisTurn = true;

            if (!HasKeyword(attacker, "Vigilance"))
            {
                attacker.IsTapped = true;
            }

            int power = Math.Max(0, permanentService.GetPower(attacker));

            int damageSteps = HasKeyword(attacker, "Double strike") ? 2 : 1;

            for (int i = 0; i < damageSteps; i++)
            {
                if (opponent.IsDefeated || state.HasWon || state.HasLost)
                    break;

                if (HasKeyword(attacker, "Infect"))
                {
                    opponent.PoisonCounters += power;
                    result.PoisonCountersAdded += power;
                }
                else
                {
                    opponent.Life -= power;
                }

                if (attacker.IsCommander && settings.EnableCommanderDamage)
                {
                    opponent.CommanderDamage[attacker.InstanceId] = opponent.CommanderDamage.GetValueOrDefault(attacker.InstanceId) + power;

                    result.CommanderDamageDealt += power;
                }

                if (HasKeyword(attacker, "Lifelink"))
                {
                    state.Life += power;
                    result.LifeGained += power;
                }

                result.DamageDealt += power;
                state.TotalCombatDamage += power;

                cardEffectExecutor.CheckGameState(state);
            }

            result.Successful = true;
            result.OpponentDefeated = opponent.IsDefeated;
            result.GameWon = state.HasWon;

            return result;
        }

        public void EndCombat(SimulationState state)
        {
            state.CombatCompleted = true;
        }
    }
}