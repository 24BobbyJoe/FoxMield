using FoxMield.Components.Models.Simulation;

namespace FoxMield.Components.Services.Simulation
{
    public class ZoneService
    {
        public List<SimulationCard> GetZone(SimulationState state, CardZone zone)
        {
            return zone switch
            {
                CardZone.Library => state.Library,
                CardZone.Hand => state.Hand,
                CardZone.Battlefield => state.Battlefield,
                CardZone.Graveyard => state.Graveyard,
                CardZone.Exile => state.Exile,
                CardZone.CommandZone => state.CommandZone,
                _ => throw new ArgumentOutOfRangeException(nameof(zone))
            };
        }

        public CardZone? FindCardZone(SimulationState state, SimulationCard card)
        {
            foreach (CardZone zone in Enum.GetValues<CardZone>())
            {
                if (GetZone(state, zone).Contains(card))
                    return zone;
            }

            return null;
        }

        public bool MoveCard(SimulationState state, SimulationCard card, CardZone destination, bool bottomOfLibrary = false)
        {
            CardZone? source = FindCardZone(state, card);

            if (source == null || source == destination)
                return false;

            if (destination == CardZone.CommandZone && !card.IsCommander)
                return false;

            GetZone(state, source.Value).Remove(card);

            ResetCard(state, card);

            if (card.IsToken && destination != CardZone.Battlefield)
                return true;

            if (destination == CardZone.Battlefield)
            {
                card.TurnEnteredBattlefield = state.Turn;
            }

            List<SimulationCard> destinationZone = GetZone(state, destination);

            if (destination == CardZone.Library && bottomOfLibrary)
            {
                destinationZone.Insert(0, card);
            }
            else
            {
                destinationZone.Add(card);
            }

            return true;
        }

        private void ResetCard(SimulationState state, SimulationCard card)
        {
            foreach (SimulationCard permanent in state.Battlefield)
            {
                if (permanent.AttachedTo == card.InstanceId)
                {
                    permanent.AttachedTo = null;
                }
            }

            card.IsTapped = false;
            card.AttachedTo = null;
            card.Counters.Clear();
            card.TurnEnteredBattlefield = 0;
        }
    }
}