using FoxMield.Components.Models.Simulation;

namespace FoxMield.Components.Services.Simulation
{
    public class CardEffectExecutor
    {
        public bool ExecuteEffect(SimulationState state, CardEffect effect)
        {
            if (state.HasWon || state.HasLost)
                return false;

            if (effect.IsConditional || effect.IsVariable)
                return false;

            bool executed = effect.Type switch
            {
                EffectType.DrawCards => DrawCards(state, effect.Quantity),
                EffectType.GainLife => GainLife(state, effect),
                EffectType.LoseLife => LoseLife(state, effect),
                EffectType.AddMana => AddMana(state, effect),
                EffectType.AdditionalLandDrops => AddLandDrops(state, effect),
                EffectType.WinGame => WinGame(state),
                _ => false
            };

            CheckGameState(state);

            return executed;
        }

        private bool DrawCards(SimulationState state, int quantity)
        {
            for (int i = 0; i < quantity; i++)
            {
                if (state.Library.Count == 0)
                {
                    state.HasLost = true;
                    return true;
                }

                SimulationCard card = state.Library[^1];

                state.Library.RemoveAt(state.Library.Count - 1);
                state.Hand.Add(card);
                state.CardsDrawnThisTurn++;
            }

            return true;
        }

        private bool GainLife(SimulationState state, CardEffect effect)
        {
            if (effect.Target != EffectTarget.Controller)
                return false;

            state.Life += effect.Quantity;

            return true;
        }

        private bool LoseLife(SimulationState state, CardEffect effect)
        {
            switch (effect.Target)
            {
                case EffectTarget.Controller:
                    state.Life -= effect.Quantity;
                    return true;

                case EffectTarget.EachOpponent:
                    foreach (SimulationOpponent opponent in state.Opponents.Where(o => !o.IsDefeated))
                    {
                        opponent.Life -= effect.Quantity;
                    }

                    return true;

                default:
                    return false;
            }
        }

        private bool AddMana(SimulationState state, CardEffect effect)
        {
            foreach (var parameter in effect.Parameters)
            {
                if (int.TryParse(parameter.Value, out int quantity))
                {
                    state.Mana.AddMana(parameter.Key, quantity);
                }
            }

            return true;
        }

        private bool AddLandDrops(SimulationState state, CardEffect effect)
        {
            state.AdditionalLandDropsThisTurn += effect.Quantity;
            state.AllowedLandDrops += effect.Quantity;

            return true;
        }

        private bool WinGame(SimulationState state)
        {
            state.HasWon = true;
            state.WinMethod = "Alternate Win Condition";

            return true;
        }

        public void CheckGameState(SimulationState state)
        {
            if (state.Life <= 0)
            {
                state.HasLost = true;
            }

            if (state.HasLost)
            {
                state.HasWon = false;
                return;
            }

            if (state.Opponents.Count > 0 && state.OpponentsRemaining == 0)
            {
                state.HasWon = true;

                if (string.IsNullOrWhiteSpace(state.WinMethod))
                {
                    state.WinMethod = "All Opponents Defeated";
                }
            }
        }
    }
}