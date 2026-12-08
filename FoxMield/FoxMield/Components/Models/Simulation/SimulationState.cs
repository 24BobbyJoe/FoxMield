namespace FoxMield.Components.Models.Simulation
{
    public class SimulationState
    {
        public int Turn { get; set; }

        public List<SimulationCard> Library { get; set; } = new();
        public List<SimulationCard> Hand { get; set; } = new();
        public List<SimulationCard> Battlefield { get; set; } = new();
        public List<SimulationCard> Graveyard { get; set; } = new();
        public List<SimulationCard> Exile { get; set; } = new();
        public List<SimulationCard> CommandZone { get; set; } = new();

        public int Life { get; set; } = 40;
        public int LandsPlayedThisTurn { get; set; }
        public int AllowedLandDrops { get; set; } = 1;

        public ManaPool Mana { get; set; } = new();

        public List<SimulationOpponent> Opponents { get; set; } = new();

        public bool HasWon { get; set; }
        public bool HasLost { get; set; }

        public string WinMethod { get; set; } = "";

        public int OpponentsRemaining => Opponents.Count(o => !o.IsDefeated);

        public int SpellsCastThisTurn { get; set; }
        public int CardsDrawnThisTurn { get; set; }
        public int TotalSpellsCast { get; set; }
        public int TotalLandsPlayed { get; set; }

        public List<string> UnresolvedEffects { get; set; } = new();

        public int AdditionalLandDropsThisTurn { get; set; }

        public bool HasUnresolvedEffects => UnresolvedEffects.Count > 0;

        public int MulligansTaken { get; set; }
        public int CardsToBottom { get; set; }
        public bool OpeningHandKept { get; set; }

        public bool CombatCompleted { get; set; }
        public int TotalCombatDamage { get; set; }
    }



    public class SimulationCard
    {
        public Guid InstanceId { get; set; } = Guid.NewGuid();

        public Card Data { get; set; } = new();

        public bool IsCommander { get; set; }
        public bool IsToken { get; set; }
        public bool IsTapped { get; set; }

        public int TurnEnteredBattlefield { get; set; }
        public int CommanderCastCount { get; set; }

        public Guid? AttachedTo { get; set; }

        public Dictionary<string, int> Counters { get; set; } = new();

        public string Name => Data.Name;

        public int TemporaryPowerModifier { get; set; }
        public int TemporaryToughnessModifier { get; set; }
        public int DamageMarked { get; set; }

        public bool HasAttackedThisTurn { get; set; }
        public bool HasSummoningSickness(int currentTurn)
        {
            return TurnEnteredBattlefield == currentTurn;
        }

        public string OracleText => Data.OracleText ?? "";
    }

    public class SimulationOpponent
    {
        public int Life { get; set; } = 40;
        public int PoisonCounters { get; set; }
        public int LibraryCount { get; set; } = 99;

        public Dictionary<Guid, int> CommanderDamage { get; set; } = new();

        public bool FailedToDraw { get; set; }
        public bool AlternateLoss { get; set; }

        public bool IsDefeated =>
            Life <= 0 ||
            PoisonCounters >= 10 ||
            CommanderDamage.Values.Any(d => d >= 21) ||
            FailedToDraw ||
            AlternateLoss;
    }

    public class ManaPool
    {
        public int White { get; set; }
        public int Blue { get; set; }
        public int Black { get; set; }
        public int Red { get; set; }
        public int Green { get; set; }
        public int Colorless { get; set; }

        public int Total => White + Blue + Black + Red + Green + Colorless;

        public void Clear()
        {
            White = 0;
            Blue = 0;
            Black = 0;
            Red = 0;
            Green = 0;
            Colorless = 0;
        }

        public int GetMana(string symbol)
        {
            return symbol switch
            {
                "W" => White,
                "U" => Blue,
                "B" => Black,
                "R" => Red,
                "G" => Green,
                "C" => Colorless,
                _ => 0
            };
        }

        public void AddMana(string symbol, int quantity = 1)
        {
            switch (symbol)
            {
                case "W":
                    White += quantity;
                    break;
                case "U":
                    Blue += quantity;
                    break;
                case "B":
                    Black += quantity;
                    break;
                case "R":
                    Red += quantity;
                    break;
                case "G":
                    Green += quantity;
                    break;
                case "C":
                    Colorless += quantity;
                    break;
            }
        }

        public ManaPool Clone()
        {
            return new ManaPool
            {
                White = White,
                Blue = Blue,
                Black = Black,
                Red = Red,
                Green = Green,
                Colorless = Colorless
            };
        }

    }
}