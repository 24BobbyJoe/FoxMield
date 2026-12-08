namespace FoxMield.Components.Models
{
    public class WinConditionState
    {
        // Resources
        public int ManaAvailable { get; set; }
        public int SpellsCast { get; set; }
        public int HandSize { get; set; }
        public int LifeTotal { get; set; } = 40;

        // Library and graveyard
        public int LibrarySize { get; set; }
        public int GraveyardSize { get; set; }
        public bool EmptyLibrary { get; set; }
        public bool ZoneRequirementsMet { get; set; }

        // Battlefield
        public int CreatureCount { get; set; }
        public int ArtifactCount { get; set; }
        public int TokenCount { get; set; }
        public int LandCount { get; set; }
        public int CreaturePower { get; set; }

        // Counters
        public int CounterCount { get; set; }
        public int TowerCounters { get; set; }
        public int PlusOneCounters { get; set; }
        public int CombatCounters { get; set; }

        // Devotion
        public int BlueDevotion { get; set; }

        // Combat and opponents
        public int OpponentLifeTotal { get; set; } = 40;
        public int OpponentPoisonCounters { get; set; }
        public int CombatDamage { get; set; }
        public int RepeatedCombatHits { get; set; }

        // Special requirements
        public bool CreatureTypeRequirementsMet { get; set; }
        public bool PermanentCopiesRequirementsMet { get; set; }
        public bool LandTypeRequirementsMet { get; set; }
        public bool ColorRequirementsMet { get; set; }
        public bool CardTypeRequirementsMet { get; set; }
        public bool CompositeRequirementsMet { get; set; }
        public bool RandomEventRequirementsMet { get; set; }
        public bool AbilityActivationRequirementsMet { get; set; }
        public bool CardCombinationRequirementsMet { get; set; }
        public bool SpellRecurrenceRequirementsMet { get; set; }
        public bool CombatRequirementsMet { get; set; }

        // Win and loss state
        public bool OpponentEliminated { get; set; }
        public bool ForcedDraw { get; set; }
        public bool CannotWin { get; set; }
        public bool CannotLose { get; set; }
    }
}