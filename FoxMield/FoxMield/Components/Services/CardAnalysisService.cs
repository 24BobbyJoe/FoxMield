
using FoxMield.Components.Models;

namespace FoxMield.Components.Services
{
    public class CardAnalysisService
    {
        private static readonly HashSet<string> GameChangerNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "Ad Nauseam",
            "Ancient Tomb",
            "Aura Shards",
            "Biorhythm",
            "Bolas's Citadel",
            "Braids, Cabal Minion",
            "Chrome Mox",
            "Coalition Victory",
            "Consecrated Sphinx",
            "Crop Rotation",
            "Cyclonic Rift",
            "Demonic Tutor",
            "Drannith Magistrate",
            "Enlightened Tutor",
            "Farewell",
            "Field of the Dead",
            "Fierce Guardianship",
            "Force of Will",
            "Gamble",
            "Gaea's Cradle",
            "Gifts Ungiven",
            "Glacial Chasm",
            "Grand Arbiter Augustin IV",
            "Grim Monolith",
            "Humility",
            "Imperial Seal",
            "Intuition",
            "Jeska's Will",
            "Lion's Eye Diamond",
            "Mana Vault",
            "Mishra's Workshop",
            "Mox Diamond",
            "Mystical Tutor",
            "Narset, Parter of Veils",
            "Natural Order",
            "Necropotence",
            "Notion Thief",
            "Opposition Agent",
            "Orcish Bowmasters",
            "Panoptic Mirror",
            "Rhystic Study",
            "Seedborn Muse",
            "Serra's Sanctum",
            "Smothering Tithe",
            "Survival of the Fittest",
            "Teferi's Protection",
            "Tergrid, God of Fright",
            "Thassa's Oracle",
            "The One Ring",
            "The Tabernacle at Pendrell Vale",
            "Underworld Breach",
            "Vampiric Tutor",
            "Worldly Tutor"
        };

        public CardAnalysis AnalyzeCard(Card card)
        {
            CardAnalysis analysis = new()
            {
                CardId = card.Id,
                CardName = card.Name
            };

            string oracle = card.OracleText?.ToLowerInvariant() ?? "";
            string type = card.TypeLine?.ToLowerInvariant() ?? "";
            string name = card.Name?.Trim() ?? "";

            DetectGameChanger(analysis, name);
            DetectRoles(analysis, oracle, type);
            DetectMechanics(analysis, card, oracle);
            DetectWinConditions(analysis, oracle);
            DetectComboPotential(analysis, oracle, type);

            return analysis;
        }

        private void DetectGameChanger(CardAnalysis analysis, string name)
        {
            if (!GameChangerNames.Contains(name))
                return;

            analysis.IsGameChanger = true;
            analysis.Reasons.Add("This card is on the maintained Commander Game Changers list.");
        }

        private void DetectRoles(CardAnalysis analysis, string oracle, string type)
        {
            if (type.Contains("creature"))
                AddRole(analysis, "Creature");

            if (type.Contains("land"))
                AddRole(analysis, "Land");

            if (type.Contains("artifact"))
                AddRole(analysis, "Artifact");

            if (type.Contains("enchantment"))
                AddRole(analysis, "Enchantment");

            if (type.Contains("planeswalker"))
                AddRole(analysis, "Planeswalker");

            if (type.Contains("instant"))
                AddRole(analysis, "Instant");

            if (type.Contains("sorcery"))
                AddRole(analysis, "Sorcery");

            // Ramp
            if (oracle.Contains("add ") && oracle.Contains("mana") ||
                oracle.Contains("search your library") &&
                (oracle.Contains("land card") || oracle.Contains("basic land")) ||
                oracle.Contains("put a land") && oracle.Contains("battlefield") ||
                oracle.Contains("put that card onto the battlefield") &&
                oracle.Contains("land") ||
                oracle.Contains("additional land") ||
                oracle.Contains("play an additional land"))
            {
                AddRole(analysis, "Ramp", "Accelerates mana production or land development.");
            }

            // Card draw
            if (oracle.Contains("draw a card") ||
                oracle.Contains("draw cards") ||
                oracle.Contains("draw X cards") ||
                oracle.Contains("draw that many cards"))
            {
                AddRole(analysis, "Card Draw", "Provides card advantage by drawing cards.");
            }

            // Tutors
            if (oracle.Contains("search your library") ||
                oracle.Contains("search your graveyard") ||
                oracle.Contains("search your hand"))
            {
                AddRole(analysis, "Tutor", "Searches a zone for a specific card.");
            }

            // Single-target removal
            if (oracle.Contains("destroy target") ||
                oracle.Contains("exile target") ||
                oracle.Contains("counter target spell") ||
                oracle.Contains("counter target activated ability") ||
                oracle.Contains("deals") && oracle.Contains("damage to target") ||
                oracle.Contains("gets -") && oracle.Contains("until end of turn") ||
                oracle.Contains("sacrifice target"))
            {
                AddRole(analysis, "Removal", "Can remove or neutralize an opposing card.");
            }

            // Board wipes
            if (oracle.Contains("destroy all") ||
                oracle.Contains("exile all") ||
                oracle.Contains("each creature") && oracle.Contains("damage") ||
                oracle.Contains("each creature") && oracle.Contains("-") ||
                oracle.Contains("all creatures get") ||
                oracle.Contains("each player sacrifices") ||
                oracle.Contains("all nonland permanents") ||
                oracle.Contains("all artifacts") ||
                oracle.Contains("all enchantments"))
            {
                AddRole(analysis, "Board Wipe", "Can affect multiple permanents or players' boards.");
            }

            // Reanimation
            if (oracle.Contains("return") &&
                oracle.Contains("graveyard") &&
                (oracle.Contains("battlefield") || oracle.Contains("hand")))
            {
                AddRole(analysis, "Reanimation", "Returns cards from a graveyard to another zone.");
            }

            // Recursion
            if (oracle.Contains("from your graveyard to your hand") ||
                oracle.Contains("from your graveyard to the battlefield") ||
                oracle.Contains("return target") && oracle.Contains("graveyard"))
            {
                AddRole(analysis, "Recursion", "Allows cards or resources to be reused from the graveyard.");
            }

            // Protection
            if (oracle.Contains("hexproof") ||
                oracle.Contains("indestructible") ||
                oracle.Contains("protection from") ||
                oracle.Contains("phase out") ||
                oracle.Contains("prevent all damage") ||
                oracle.Contains("can't be countered") ||
                oracle.Contains("you gain hexproof"))
            {
                AddRole(analysis, "Protection", "Protects you or your permanents from opposing interaction.");
            }

            // Token generation
            if (oracle.Contains("create a ") && oracle.Contains("token") ||
                oracle.Contains("create X ") && oracle.Contains("token") ||
                oracle.Contains("create that many") && oracle.Contains("token"))
            {
                AddRole(analysis, "Token Generation", "Creates creature or noncreature tokens.");
            }

            // Sacrifice outlets
            if (oracle.Contains("sacrifice a creature") ||
                oracle.Contains("sacrifice another creature") ||
                oracle.Contains("sacrifice a permanent") ||
                oracle.Contains("sacrifice another permanent"))
            {
                AddRole(analysis, "Sacrifice Outlet", "Can sacrifice permanents for an effect or resource.");
            }

            // Counter manipulation
            if (oracle.Contains("put a +1/+1 counter") ||
                oracle.Contains("put an additional") && oracle.Contains("counter") ||
                oracle.Contains("proliferate") ||
                oracle.Contains("remove a counter") ||
                oracle.Contains("double the number of counters"))
            {
                AddRole(analysis, "Counter Support", "Creates, modifies, or manipulates counters.");
            }

            // Stax and resource denial
            if (oracle.Contains("players can't") ||
                oracle.Contains("opponents can't") ||
                oracle.Contains("can't cast more than") ||
                oracle.Contains("doesn't untap during") ||
                oracle.Contains("skip your") ||
                oracle.Contains("activated abilities of") && oracle.Contains("can't be activated"))
            {
                AddRole(analysis, "Stax / Restriction", "Restricts actions, resources, or abilities.");
            }

            // Discard
            if (oracle.Contains("discard a card") ||
                oracle.Contains("discards a card") ||
                oracle.Contains("discard their hand") ||
                oracle.Contains("discard your hand"))
            {
                AddRole(analysis, "Discard", "Makes players discard cards.");
            }

            // Life gain
            if (oracle.Contains("you gain") && oracle.Contains("life") ||
                oracle.Contains("gains") && oracle.Contains("life"))
            {
                AddRole(analysis, "Life Gain", "Increases one or more players' life totals.");
            }

            // Life loss / life payment
            if (oracle.Contains("loses") && oracle.Contains("life") ||
                oracle.Contains("pay") && oracle.Contains("life"))
            {
                AddRole(analysis, "Life Loss / Payment", "Uses or reduces life totals.");
            }

            // Extra turns
            if (oracle.Contains("take an extra turn"))
            {
                AddRole(analysis, "Extra Turns", "Allows an additional turn.");
            }

            // Combat support
            if (oracle.Contains("can't be blocked") ||
                oracle.Contains("gains flying") ||
                oracle.Contains("double strike") ||
                oracle.Contains("extra combat phase") ||
                oracle.Contains("additional combat phase"))
            {
                AddRole(analysis, "Combat Support", "Improves combat damage or combat opportunities.");
            }

            // Land destruction / mass land denial
            if (oracle.Contains("destroy all lands") ||
                oracle.Contains("exile all lands") ||
                oracle.Contains("each player sacrifices") && oracle.Contains("land"))
            {
                AddRole(analysis, "Land Denial", "Can remove or restrict access to lands.");
            }
        }

        private void DetectMechanics(CardAnalysis analysis, Card card, string oracle)
        {
            foreach (string keyword in card.Keywords ?? Array.Empty<string>())
            {
                if (!string.IsNullOrWhiteSpace(keyword))
                    AddMechanic(analysis, keyword);
            }

            if (oracle.Contains("cascade"))
                AddMechanic(analysis, "Cascade");

            if (oracle.Contains("storm"))
                AddMechanic(analysis, "Storm");

            if (oracle.Contains("discover"))
                AddMechanic(analysis, "Discover");

            if (oracle.Contains("proliferate"))
                AddMechanic(analysis, "Proliferate");

            if (oracle.Contains("populate"))
                AddMechanic(analysis, "Populate");

            if (oracle.Contains("connive"))
                AddMechanic(analysis, "Connive");

            if (oracle.Contains("venture into the dungeon") ||
                oracle.Contains("venture into a dungeon"))
                AddMechanic(analysis, "Venture");

            if (oracle.Contains("daybound") || oracle.Contains("nightbound"))
                AddMechanic(analysis, "Daybound / Nightbound");

            if (oracle.Contains("suspend"))
                AddMechanic(analysis, "Suspend");

            if (oracle.Contains("foretell"))
                AddMechanic(analysis, "Foretell");

            if (oracle.Contains("flashback"))
                AddMechanic(analysis, "Flashback");

            if (oracle.Contains("escape"))
                AddMechanic(analysis, "Escape");

            if (oracle.Contains("madness"))
                AddMechanic(analysis, "Madness");

            if (oracle.Contains("kicker"))
                AddMechanic(analysis, "Kicker");

            if (oracle.Contains("mutate"))
                AddMechanic(analysis, "Mutate");

            if (oracle.Contains("meld"))
                AddMechanic(analysis, "Meld");

            if (oracle.Contains("reconfigure"))
                AddMechanic(analysis, "Reconfigure");

            if (oracle.Contains("saga") || card.TypeLine.Contains("Saga", StringComparison.OrdinalIgnoreCase))
                AddMechanic(analysis, "Saga");

            if (oracle.Contains("treasure token") || oracle.Contains("create a treasure"))
                AddMechanic(analysis, "Treasure");

            if (oracle.Contains("food token") || oracle.Contains("create a food"))
                AddMechanic(analysis, "Food");

            if (oracle.Contains("clue token") || oracle.Contains("create a clue"))
                AddMechanic(analysis, "Clue");

            if (oracle.Contains("incubate"))
                AddMechanic(analysis, "Incubate");

            if (oracle.Contains("discover"))
                AddMechanic(analysis, "Discover");
        }


        private void DetectWinConditions(CardAnalysis analysis, string oracle)
        {
            string[] winSentences = oracle
                .Split(new[] { '.', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(sentence =>
                    sentence.Contains("win the game") ||
                    sentence.Contains("wins the game") ||
                    sentence.Contains("lose the game") ||
                    sentence.Contains("loses the game"))
                .ToArray();

            string winText = string.Join(" ", winSentences);

            if (winSentences.Length > 0)
            {
                analysis.IsWinCondition = true;

                bool conditional = winText.Contains("if ") ||
                                   winText.Contains("unless ") ||
                                   winText.Contains("as long as") ||
                                   winText.Contains("for each") ||
                                   winText.Contains("when ") ||
                                   winText.Contains("whenever ") ||
                                   winText.Contains("at the beginning of") ||
                                   winText.Contains("at the end of");

                analysis.IsConditionalWinCondition = conditional;
                analysis.IsDirectWinCondition = !conditional;

                if (analysis.IsDirectWinCondition)
                {
                    if (!analysis.WinConditionTypes.Contains("Direct"))
                        analysis.WinConditionTypes.Add("Direct");

                    analysis.Reasons.Add("Contains a direct game-winning effect.");
                }
                else
                {
                    analysis.Reasons.Add("Contains a game-winning effect that depends on additional conditions.");
                }
            }

            if (winText.Contains("library"))
                AddWinType(analysis, "LibrarySize");

            if (winText.Contains("would draw a card") ||
                winText.Contains("draw a card") && winText.Contains("library"))
                AddWinType(analysis, "EmptyLibraryDraw");

            if (winText.Contains("50 or more life") ||
                winText.Contains("40 or more life") ||
                winText.Contains("life total is") && winText.Contains("or greater"))
                AddWinType(analysis, "LifeTotalHigh");

            if (winText.Contains("exactly 1 life") ||
                winText.Contains("exactly") && winText.Contains("life total"))
                AddWinType(analysis, "LifeTotalExact");

            if (winText.Contains("highest life total") ||
                winText.Contains("greater than each opponent") ||
                winText.Contains("more life than each opponent"))
                AddWinType(analysis, "LifeTotalComparison");

            if (winText.Contains("cards in your hand") ||
                winText.Contains("card in your hand"))
                AddWinType(analysis, "HandSize");

            if (winText.Contains("cards in your graveyard") ||
                winText.Contains("creature cards in your graveyard") ||
                winText.Contains("permanent cards in your graveyard"))
                AddWinType(analysis, "GraveyardCount");

            if (winText.Contains("exile") &&
                winText.Contains("graveyard") &&
                (winText.Contains("hand") || winText.Contains("battlefield")))
                AddWinType(analysis, "ZoneDistribution");

            if (winText.Contains("creatures you control") ||
                winText.Contains("creature tokens you control"))
                AddWinType(analysis, "CreatureCount");

            if (winText.Contains("creatures with different names") ||
                winText.Contains("creatures of the same type") ||
                winText.Contains("creatures named") ||
                winText.Contains("creatures of that type"))
                AddWinType(analysis, "CreatureTypeCount");

            if (winText.Contains("four or more permanents with the same name") ||
                winText.Contains("four creatures named"))
                AddWinType(analysis, "PermanentCopies");

            if (winText.Contains("artifacts you control"))
                AddWinType(analysis, "ArtifactCount");

            if (winText.Contains("tokens you control") ||
                winText.Contains("treasures you control") ||
                winText.Contains("treasure tokens"))
                AddWinType(analysis, "TokenCount");

            if (winText.Contains("gates") ||
                winText.Contains("basic land types") ||
                winText.Contains("lands you control"))
                AddWinType(analysis, "LandTypeCount");

            if (winText.Contains("all five colors") ||
                winText.Contains("five colors among permanents") ||
                winText.Contains("each basic land type"))
                AddWinType(analysis, "ColorRequirement");

            if (winText.Contains("six or more card types") ||
                winText.Contains("different card types") ||
                winText.Contains("card types among permanents"))
                AddWinType(analysis, "CardTypeRequirement");

            if (winText.Contains("charge counters") ||
                winText.Contains("luck counters") ||
                winText.Contains("tower counters") ||
                winText.Contains("growth counters") ||
                winText.Contains("point counters") ||
                winText.Contains("counters on it"))
                AddWinType(analysis, "CounterThreshold");

            if (winText.Contains("+1/+1 counters") ||
                winText.Contains("plus one plus one counters"))
                AddWinType(analysis, "PlusOneCounterThreshold");

            if (winText.Contains("total power") ||
                winText.Contains("power 20 or greater"))
                AddWinType(analysis, "CreaturePower");

            if (winText.Contains("deals combat damage"))
                AddWinType(analysis, "CombatDamageLoss");

            if (winText.Contains("combat damage") &&
                (winText.Contains("if ") || winText.Contains("unless ")))
                AddWinType(analysis, "CombatDamageConditional");

            if (winText.Contains("poison counters"))
                AddWinType(analysis, "PoisonThreshold");

            if (winText.Contains("coin flip") ||
                winText.Contains("roll a six-sided die") ||
                winText.Contains("roll a d20"))
                AddWinType(analysis, "RandomEventThreshold");

            if (winText.Contains("spells you've cast") ||
                winText.Contains("spells you cast"))
                AddWinType(analysis, "SpellCount");

            if (winText.Contains("activate this ability") ||
                winText.Contains("activate an ability"))
                AddWinType(analysis, "AbilityActivation");

            if (winText.Contains("mana pool") ||
                winText.Contains("mana of any color"))
                AddWinType(analysis, "ManaThreshold");

            if (oracle.Contains("the game is a draw"))
            {
                if (!analysis.WinConditionTypes.Contains("ForcedDraw"))
                    analysis.WinConditionTypes.Add("ForcedDraw");

                analysis.Reasons.Add("Can cause the game to end in a draw.");
            }

            if (oracle.Contains("you can't lose the game") ||
                oracle.Contains("you cannot lose the game"))
            {
                if (!analysis.WinConditionTypes.Contains("LossPrevention"))
                    analysis.WinConditionTypes.Add("LossPrevention");

                analysis.Reasons.Add("Prevents you from losing the game.");
            }

            if (oracle.Contains("you can't win the game") ||
                oracle.Contains("you cannot win the game"))
            {
                if (!analysis.WinConditionTypes.Contains("WinPrevention"))
                    analysis.WinConditionTypes.Add("WinPrevention");

                analysis.Reasons.Add("Prevents you from winning the game.");
            }
        }


        private void DetectComboPotential(CardAnalysis analysis, string oracle, string type)
        {
            bool comboPotential =
                oracle.Contains("untap") ||
                oracle.Contains("copy target") ||
                oracle.Contains("copy that spell") ||
                oracle.Contains("cast without paying") ||
                oracle.Contains("cast that card without paying") ||
                oracle.Contains("add one mana of any color") ||
                oracle.Contains("whenever you cast") ||
                oracle.Contains("whenever a creature dies") ||
                oracle.Contains("whenever a creature enters") ||
                oracle.Contains("whenever a permanent enters") ||
                oracle.Contains("sacrifice a creature") ||
                oracle.Contains("sacrifice another creature") ||
                oracle.Contains("sacrifice a permanent") ||
                oracle.Contains("extra turn");

            if (!comboPotential)
                return;

            analysis.IsComboPiece = true;
            analysis.Reasons.Add("Has an effect that may contribute to a combo.");
        }

        private void AddRole(CardAnalysis analysis, string role, string? reason = null)
        {
            if (!analysis.Roles.Contains(role))
                analysis.Roles.Add(role);

            if (!string.IsNullOrWhiteSpace(reason) &&
                !analysis.Reasons.Contains(reason))
            {
                analysis.Reasons.Add(reason);
            }
        }

        private void AddMechanic(CardAnalysis analysis, string mechanic)
        {
            if (!analysis.Mechanics.Contains(mechanic, StringComparer.OrdinalIgnoreCase))
                analysis.Mechanics.Add(mechanic);
        }

        private void AddWinType(CardAnalysis analysis, string winType)
        {
            analysis.IsWinCondition = true;
            analysis.IsConditionalWinCondition = true;

            if (!analysis.WinConditionTypes.Contains(winType))
                analysis.WinConditionTypes.Add(winType);

            string reason = $"Can win or influence the outcome through {FormatWinType(winType)}.";

            if (!analysis.Reasons.Contains(reason))
                analysis.Reasons.Add(reason);
        }

        private string FormatWinType(string winType)
        {
            return winType switch
            {
                "EmptyLibraryDraw" => "an empty-library draw replacement",
                "LifeTotalHigh" => "a high life total requirement",
                "LifeTotalExact" => "an exact life total requirement",
                "LifeTotalComparison" => "a life total comparison",
                "HandSize" => "a hand size requirement",
                "LibrarySize" => "a library size requirement",
                "GraveyardCount" => "a graveyard size requirement",
                "ZoneDistribution" => "a specific distribution of cards across zones",
                "CreatureCount" => "a creature count requirement",
                "CreatureTypeCount" => "a creature type requirement",
                "PermanentCopies" => "a permanent name requirement",
                "ArtifactCount" => "an artifact count requirement",
                "TokenCount" => "a token count requirement",
                "LandTypeCount" => "a land or land type requirement",
                "ColorRequirement" => "a color requirement",
                "CardTypeRequirement" => "a card type requirement",
                "CounterThreshold" => "a counter threshold",
                "PlusOneCounterThreshold" => "a +1/+1 counter threshold",
                "CreaturePower" => "a creature power threshold",
                "CombatDamageLoss" => "combat damage",
                "CombatDamageConditional" => "conditional combat damage",
                "CombatLifeThreshold" => "combat damage and life total requirements",
                "RepeatedCombatThreshold" => "repeated combat requirements",
                "PoisonThreshold" => "a poison counter threshold",
                "SpellRecurrence" => "casting or resolving a spell multiple times",
                "SpellCount" => "a spell count requirement",
                "AbilityActivation" => "an activated ability requirement",
                "ManaThreshold" => "a mana requirement",
                "RandomEventThreshold" => "a random event requirement",
                "LifeLoss" => "life loss",
                _ => winType
            };
        }

        public List<CardAnalysis> AnalyzeDeck(List<Card> cards)
        {
            List<CardAnalysis> analyses = new();

            foreach (Card card in cards)
            {
                analyses.Add(AnalyzeCard(card));
            }

            return analyses;
        }

        public DeckAnalysis CreateDeckAnalysis(
            Guid deckId,
            string deckName,
            List<Card> cards,
            List<DeckEntry> deckEntries)
        {
            List<CardAnalysis> analyses = AnalyzeDeck(cards);

            DeckAnalysis result = new()
            {
                DeckId = deckId,
                DeckName = deckName,
                Cards = analyses,
                TotalCardCopiesAnalyzed = deckEntries.Sum(entry => entry.Quantity)
            };

            Dictionary<string, int> quantities = deckEntries
                .GroupBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    group => group.Key,
                    group => group.Sum(entry => entry.Quantity),
                    StringComparer.OrdinalIgnoreCase
                );

            foreach (CardAnalysis card in analyses)
            {
                int quantity = quantities.TryGetValue(card.CardName, out int count)
                    ? count
                    : 0;

                foreach (string role in card.Roles)
                {
                    if (!result.RoleCounts.ContainsKey(role))
                        result.RoleCounts[role] = 0;

                    result.RoleCounts[role] += quantity;
                }

                foreach (string mechanic in card.Mechanics)
                {
                    if (!result.MechanicCounts.ContainsKey(mechanic))
                        result.MechanicCounts[mechanic] = 0;

                    result.MechanicCounts[mechanic] += quantity;
                }
            }

            return result;
        }
    }
}
