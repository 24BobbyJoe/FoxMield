namespace FoxMield.Components.Models.Simulation
{
    public enum EffectType
    {
        Unknown,
        DrawCards,
        DiscardCards,
        AddMana,
        GainLife,
        LoseLife,
        DealDamage,
        CreateToken,
        AddCounters,
        RemoveCounters,
        SearchLibrary,
        MillCards,
        AdditionalLandDrops,
        ReturnToHand,
        ReturnToBattlefield,
        DestroyPermanent,
        ExilePermanent,
        SacrificePermanent,
        UntapPermanent,
        TapPermanent,
        ModifyPowerToughness,
        ModifyCastingCost,
        ModifyManaProduction,
        ExtraTurn,
        WinGame,
        LoseGame
    }

    public enum EffectTrigger
    {
        Unknown,
        SpellResolution,
        OnCast,
        EntersBattlefield,
        LeavesBattlefield,
        BeginningOfUpkeep,
        BeginningOfDrawStep,
        BeginningOfCombat,
        EndStep,
        Landfall,
        OnAttack,
        OnCombatDamage,
        OnDamage,
        OnDeath,
        OnDraw,
        OnDiscard,
        OnSpellCast,
        Activated,
        Static
    }

    public enum EffectTarget
    {
        Unknown,
        Self,
        Controller,
        Opponent,
        EachOpponent,
        EachPlayer,
        AnyTarget,
        TargetCreature,
        TargetPermanent,
        AllCreatures,
        AllPermanents
    }

    public class CardEffect
    {
        public EffectType Type { get; set; }
        public EffectTrigger Trigger { get; set; }
        public EffectTarget Target { get; set; }

        public int Quantity { get; set; }

        public bool IsOptional { get; set; }
        public bool IsConditional { get; set; }
        public bool IsVariable { get; set; }

        public string Condition { get; set; } = "";
        public string OriginalText { get; set; } = "";

        public Dictionary<string, string> Parameters { get; set; } = new();
    }
}