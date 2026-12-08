using FoxMield.Components.Models;
using FoxMield.Components.Models.Simulation;
using FoxMield.Components.Services.Simulation;

namespace FoxMield.Components.Services
{
    public class GoldfishService
    {
        private readonly SimulationEngine simulationEngine;
        private readonly SpellCastingService spellCastingService;
        private readonly ZoneService zoneService;
        private readonly PermanentService permanentService;
        private readonly CombatService combatService;

        public GoldfishService(SimulationEngine simulationEngine, SpellCastingService spellCastingService, ZoneService zoneService, PermanentService permanentService, CombatService combatService)
        {
            this.simulationEngine = simulationEngine;
            this.spellCastingService = spellCastingService;
            this.zoneService = zoneService;
            this.permanentService = permanentService;
            this.combatService = combatService;
        }

        public SimulationState StartGame(Dictionary<DeckEntry, Card> cardDetails, SimulationSettings settings)
        {
            Random random = settings.RandomSeed.HasValue
                ? new Random(settings.RandomSeed.Value)
                : new Random();

            return simulationEngine.CreateSimulation(cardDetails, settings, random);
        }

        public void NextTurn(SimulationState state, SimulationSettings settings)
        {
            simulationEngine.BeginTurn(state, settings);
        }

        public void DrawCards(SimulationState state, int quantity = 1)
        {
            simulationEngine.DrawCards(state, quantity);
        }

        public bool PlayLand(SimulationState state, SimulationCard card)
        {
            return simulationEngine.PlayLand(state, card);
        }

        public List<ManaAbility> GetManaAbilities(SimulationState state, SimulationCard card)
        {
            return simulationEngine.GetAvailableManaAbilities(state, card);
        }

        public bool TapForMana(SimulationState state, SimulationCard card, int abilityIndex)
        {
            return simulationEngine.TapForMana(state, card, abilityIndex);
        }

        public bool CastSpell(SimulationState state, SimulationCard card, int xValue = 0)
        {
            return simulationEngine.CastSpell(state, card, xValue);
        }

        public bool CanAutoCast(SimulationState state, SimulationCard card, int xValue = 0)
        {
            return spellCastingService.CanAutoCast(state, card, xValue);
        }

        public bool AutoCast(SimulationState state, SimulationCard card, int xValue = 0)
        {
            return spellCastingService.AutoCast(state, card, xValue);
        }

        public List<SimulationCard> GetCastableCards(SimulationState state)
        {
            return spellCastingService.GetCastableCards(state);
        }

        public bool Mulligan(SimulationState state, SimulationSettings settings, Random random)
        {
            return simulationEngine.Mulligan(state, settings, random);
        }

        public bool KeepOpeningHand(SimulationState state)
        {
            return simulationEngine.KeepOpeningHand(state);
        }

        public bool BottomOpeningCard(SimulationState state, SimulationCard card)
        {
            return simulationEngine.BottomOpeningCard(state, card);
        }

        public bool MoveCard(SimulationState state, SimulationCard card, CardZone destination, bool bottomOfLibrary = false)
        {
            bool moved = zoneService.MoveCard(state, card, destination, bottomOfLibrary);

            if (moved)
            {
                simulationEngine.RefreshStaticEffects(state);
            }

            return moved;
        }

        public bool AddCounters(SimulationState state, SimulationCard card, string counterType, int quantity = 1)
        {
            return permanentService.AddCounters(state, card, counterType, quantity);
        }

        public bool RemoveCounters(SimulationState state, SimulationCard card, string counterType, int quantity = 1)
        {
            return permanentService.RemoveCounters(state, card, counterType, quantity);
        }

        public bool SetTapped(SimulationState state, SimulationCard card, bool tapped)
        {
            return permanentService.SetTapped(state, card, tapped);
        }

        public bool ModifyPowerToughness(SimulationState state, SimulationCard card, int power, int toughness)
        {
            return permanentService.ModifyPowerToughness(state, card, power, toughness);
        }

        public List<SimulationCard> GetAvailableAttackers(SimulationState state)
        {
            return combatService.GetAvailableAttackers(state);
        }

        public CombatResult Attack(SimulationState state, SimulationCard attacker, SimulationOpponent opponent, SimulationSettings settings)
        {
            return combatService.Attack(state, attacker, opponent, settings);
        }

        public void EndCombat(SimulationState state)
        {
            combatService.EndCombat(state);
        }

        public int GetPower(SimulationCard card)
        {
            return permanentService.GetPower(card);
        }

        public int GetToughness(SimulationCard card)
        {
            return permanentService.GetToughness(card);
        }
    }
}