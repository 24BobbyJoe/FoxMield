using FoxMield.Components.Models.Simulation;

namespace FoxMield.Components.Services.Simulation
{
    public class PermanentService
    {
        public bool AddCounters(SimulationState state, SimulationCard card, string counterType, int quantity = 1)
        {
            if (!state.Battlefield.Contains(card) || quantity <= 0 || string.IsNullOrWhiteSpace(counterType))
                return false;

            card.Counters[counterType] = card.Counters.GetValueOrDefault(counterType) + quantity;

            return true;
        }

        public bool RemoveCounters(SimulationState state, SimulationCard card, string counterType, int quantity = 1)
        {
            if (!state.Battlefield.Contains(card) || quantity <= 0)
                return false;

            int existing = card.Counters.GetValueOrDefault(counterType);

            if (existing < quantity)
                return false;

            int remaining = existing - quantity;

            if (remaining == 0)
            {
                card.Counters.Remove(counterType);
            }
            else
            {
                card.Counters[counterType] = remaining;
            }

            return true;
        }

        public int GetPower(SimulationCard card)
        {
            int basePower = int.TryParse(card.Data.Power, out int power) ? power : 0;

            return basePower +
                   card.Counters.GetValueOrDefault("+1/+1") -
                   card.Counters.GetValueOrDefault("-1/-1") +
                   card.TemporaryPowerModifier;
        }

        public int GetToughness(SimulationCard card)
        {
            int baseToughness = int.TryParse(card.Data.Toughness, out int toughness) ? toughness : 0;

            return baseToughness +
                   card.Counters.GetValueOrDefault("+1/+1") -
                   card.Counters.GetValueOrDefault("-1/-1") +
                   card.TemporaryToughnessModifier;
        }

        public bool ModifyPowerToughness(SimulationState state, SimulationCard card, int power, int toughness)
        {
            if (!state.Battlefield.Contains(card))
                return false;

            card.TemporaryPowerModifier += power;
            card.TemporaryToughnessModifier += toughness;

            return true;
        }

        public bool SetTapped(SimulationState state, SimulationCard card, bool tapped)
        {
            if (!state.Battlefield.Contains(card))
                return false;

            card.IsTapped = tapped;

            return true;
        }
    }
}