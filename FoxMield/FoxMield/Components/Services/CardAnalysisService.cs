
using FoxMield.Components.Models;

namespace FoxMield.Components.Services
{
    public class CardAnalysisService
    {
        public CardAnalysis AnalyzeCard(Card card)
        {
            CardAnalysis analysis = new CardAnalysis
            {
                CardId = card.Id,
                CardName = card.Name
            };

            string oracle = card.OracleText?.ToLowerInvariant() ?? "";
            string type = card.TypeLine.ToLowerInvariant();

            // Ramp
            if ((oracle.Contains("add") && oracle.Contains("mana")) ||
                (oracle.Contains("search your library") &&
                 (oracle.Contains("land card") || oracle.Contains("land type"))) ||
                (oracle.Contains("put") &&
                 oracle.Contains("land") &&
                 oracle.Contains("battlefield")) ||
                oracle.Contains("additional land") ||
                oracle.Contains("play an additional land"))
            {
                analysis.Roles.Add("Ramp");
                analysis.Reasons.Add("Accelerates mana production or land development.");
            }

            // Card draw
            if (oracle.Contains("draw"))
            {
                analysis.Roles.Add("Card Draw");
                analysis.Reasons.Add("Contains a card draw effect.");
            }

            // Tutors
            if (oracle.Contains("search your library"))
            {
                analysis.Roles.Add("Tutor");
                analysis.Reasons.Add("Searches the library for a card.");
            }


            /// Removal
            if (oracle.Contains("destroy target") ||
                oracle.Contains("exile target") ||
                oracle.Contains("counter target spell") ||
                oracle.Contains("deals") && oracle.Contains("damage to") ||
                oracle.Contains("gets -") && oracle.Contains("until end of turn"))
            {
                analysis.Roles.Add("Removal");
                analysis.Reasons.Add("Can remove or neutralize an opponent's card.");
            }


            // Board wipes
            if (oracle.Contains("destroy all") ||
                oracle.Contains("exile all") ||
                oracle.Contains("each creature") && oracle.Contains("damage") ||
                oracle.Contains("each creature") && oracle.Contains("-") ||
                oracle.Contains("all creatures get") ||
                oracle.Contains("each player sacrifices"))
            {
                analysis.Roles.Add("Board Wipe");
                analysis.Reasons.Add("Can affect multiple permanents or players' boards.");
            }

            // Reanimation
            if (oracle.Contains("return") &&
                oracle.Contains("graveyard") &&
                (oracle.Contains("battlefield") || oracle.Contains("hand")))
            {
                analysis.Roles.Add("Reanimation");
                analysis.Reasons.Add("Moves cards from a graveyard to another zone.");
            }



            // Win Conditions
            string[] winSentences = oracle
                .Split(new[] { '.', '\n', '\r' },
                    StringSplitOptions.RemoveEmptyEntries)
                .Where(sentence =>
                    sentence.Contains("win the game") ||
                    sentence.Contains("wins the game") ||
                    sentence.Contains("lose the game") ||
                    sentence.Contains("loses the game"))
                .ToArray();

            if (winSentences.Length > 0)
            {
                analysis.IsWinCondition = true;

                analysis.IsConditionalWinCondition = winSentences.Any(sentence =>
                    sentence.Contains("if ") ||
                    sentence.Contains("unless ") ||
                    sentence.Contains("as long as") ||
                    sentence.Contains("for each") ||
                    sentence.Contains("when ") ||
                    sentence.Contains("whenever ") ||
                    sentence.Contains("at the beginning of") ||
                    sentence.Contains("at the end of"));

                analysis.IsDirectWinCondition =
                    !analysis.IsConditionalWinCondition;

                if (analysis.IsDirectWinCondition)
                {
                    analysis.WinConditionTypes.Add("Direct");
                    analysis.Reasons.Add("Contains a direct game-winning effect.");
                }
                else
                {
                    analysis.Reasons.Add("Contains a game-winning effect with additional conditions.");
                }
            }

            // Empty library draw win
            if (oracle.Contains("draw a card") &&
                (oracle.Contains("library has no cards") ||
                 oracle.Contains("no cards in your library") ||
                 oracle.Contains("would draw a card") &&
                 oracle.Contains("library")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("EmptyLibraryDraw");
                analysis.Reasons.Add("Can win when a card would be drawn from an empty library.");
            }

            // Devotion compared to library size
            if (oracle.Contains("devotion") &&
                oracle.Contains("library") &&
                oracle.Contains("win the game"))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("DevotionVsLibrary");
                analysis.Reasons.Add("Can win by having sufficient devotion compared to library size.");
            }

            // Life Total - High
            if (winSentences.Length > 0 &&
                (oracle.Contains("50 or more life") ||
                 oracle.Contains("40 or more life") ||
                 oracle.Contains("life total is") && oracle.Contains("or greater")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("LifeTotalHigh");
                analysis.Reasons.Add("Can win by reaching a specified high life total.");
            }

            // Life Total - Exact
            if (winSentences.Length > 0 &&
                (oracle.Contains("exactly 1 life") ||
                 oracle.Contains("exactly") && oracle.Contains("life total")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("LifeTotalExact");
                analysis.Reasons.Add("Can win by reaching an exact life total.");
            }

            // Life Total - Comparison
            if (winSentences.Length > 0 &&
                (oracle.Contains("highest life total") ||
                 oracle.Contains("greater than each opponent") ||
                 oracle.Contains("more life than each opponent")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("LifeTotalComparison");
                analysis.Reasons.Add("Can win by having a higher life total than opponents.");
            }

            // Hand Size
            if (winSentences.Length > 0 &&
                (oracle.Contains("cards in your hand") ||
                 oracle.Contains("card in your hand")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("HandSize");
                analysis.Reasons.Add("Can win by maintaining a specified hand size.");
            }

            // Library Size
            if (winSentences.Length > 0 &&
                (oracle.Contains("cards in your library") ||
                 oracle.Contains("card in your library")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("LibrarySize");
                analysis.Reasons.Add("Can win by meeting a specified library size.");
            }

            // Graveyard Count
            if (winSentences.Length > 0 &&
                (oracle.Contains("cards in your graveyard") ||
                 oracle.Contains("creature cards in your graveyard") ||
                 oracle.Contains("permanent cards in your graveyard")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("GraveyardCount");
                analysis.Reasons.Add("Can win by accumulating a specified number or type of cards in the graveyard.");
            }

            // Zone Distribution
            if (winSentences.Length > 0 &&
                oracle.Contains("exile") &&
                oracle.Contains("graveyard") &&
                (oracle.Contains("hand") || oracle.Contains("battlefield")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("ZoneDistribution");
                analysis.Reasons.Add("Can win by having specific cards distributed across multiple zones.");
            }

            // Creature Count
            if (winSentences.Length > 0 &&
                (oracle.Contains("creatures you control") ||
                 oracle.Contains("creature tokens you control")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("CreatureCount");
                analysis.Reasons.Add("Can win by controlling a specified number of creatures.");
            }

            // Creature Type Count
            if (winSentences.Length > 0 &&
                (oracle.Contains("creatures with different names") ||
                 oracle.Contains("creatures of the same type") ||
                 oracle.Contains("creatures named") ||
                 oracle.Contains("creatures of that type")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("CreatureTypeCount");
                analysis.Reasons.Add("Can win by controlling creatures meeting specific creature type requirements.");
            }

            // Permanent Copies
            if (winSentences.Length > 0 &&
                (oracle.Contains("four or more permanents with the same name") ||
                 oracle.Contains("creatures named") ||
                 oracle.Contains("four creatures named")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("PermanentCopies");
                analysis.Reasons.Add("Can win by controlling multiple permanents with the same name.");
            }

            // Artifact Count
            if (winSentences.Length > 0 &&
                oracle.Contains("artifacts you control"))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("ArtifactCount");
                analysis.Reasons.Add("Can win by controlling a specified number of artifacts.");
            }

            // Token Count
            if (winSentences.Length > 0 &&
                (oracle.Contains("tokens you control") ||
                 oracle.Contains("treasures you control") ||
                 oracle.Contains("treasure tokens")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("TokenCount");
                analysis.Reasons.Add("Can win by controlling a specified number or type of tokens.");
            }

            // Land Type Count
            if (winSentences.Length > 0 &&
                (oracle.Contains("gates") ||
                 oracle.Contains("basic land types") ||
                 oracle.Contains("lands you control")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("LandTypeCount");
                analysis.Reasons.Add("Can win by controlling specific lands or land types.");
            }

            // Board State Requirements - Colors
            if (winSentences.Length > 0 &&
                (oracle.Contains("all five colors") ||
                 oracle.Contains("five colors among permanents") ||
                 oracle.Contains("each basic land type")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("ColorRequirement");
                analysis.Reasons.Add("Can win by meeting specific color or land type requirements.");
            }

            // Board State Requirements - Card Types
            if (winSentences.Length > 0 &&
                (oracle.Contains("six or more card types") ||
                 oracle.Contains("different card types") ||
                 oracle.Contains("card types among permanents")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("CardTypeRequirement");
                analysis.Reasons.Add("Can win by having specific card types represented.");
            }

            // Composite Board State
            if (winSentences.Length > 0 &&
                ((oracle.Contains("five colors") &&
                  oracle.Contains("card types")) ||
                 (oracle.Contains("life total") &&
                  oracle.Contains("card types") &&
                  oracle.Contains("permanents"))))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("CompositeBoardState");
                analysis.Reasons.Add("Can win by satisfying multiple simultaneous board state requirements.");
            }

            // Counter Threshold
            if (winSentences.Length > 0 &&
                (oracle.Contains("charge counters") ||
                 oracle.Contains("luck counters") ||
                 oracle.Contains("tower counters") ||
                 oracle.Contains("growth counters") ||
                 oracle.Contains("point counters") ||
                 oracle.Contains("counters on it")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("CounterThreshold");
                analysis.Reasons.Add("Can win by accumulating a specified number of counters.");
            }

            // +1/+1 Counter Threshold
            if (winSentences.Length > 0 &&
                (oracle.Contains("+1/+1 counters") ||
                 oracle.Contains("plus one plus one counters")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("PlusOneCounterThreshold");
                analysis.Reasons.Add("Can win by accumulating +1/+1 counters.");
            }

            // Creature Power
            if (winSentences.Length > 0 &&
                (oracle.Contains("total power") ||
                 oracle.Contains("power 20 or greater") ||
                 oracle.Contains("total power of 20 or greater")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("CreaturePower");
                analysis.Reasons.Add("Can win by reaching a specified creature power threshold.");
            }

            // Combat Damage Loss
            if (winSentences.Length > 0 &&
                oracle.Contains("deals combat damage") &&
                (oracle.Contains("loses the game") ||
                 oracle.Contains("lose the game")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("CombatDamageLoss");
                analysis.Reasons.Add("Can eliminate an opponent through combat damage.");
            }

            // Conditional Combat Damage
            if (winSentences.Length > 0 &&
                oracle.Contains("combat damage") &&
                (oracle.Contains("if ") ||
                 oracle.Contains("unless ") ||
                 oracle.Contains("as long as")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("CombatDamageConditional");
                analysis.Reasons.Add("Can win through combat damage when additional requirements are met.");
            }

            // Combat Life Threshold
            if (winSentences.Length > 0 &&
                oracle.Contains("combat damage") &&
                oracle.Contains("life total"))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("CombatLifeThreshold");
                analysis.Reasons.Add("Can win through combat damage while meeting life total requirements.");
            }

            // Repeated Combat Threshold
            if (winSentences.Length > 0 &&
                oracle.Contains("combat damage") &&
                (oracle.Contains("hit counter") ||
                 oracle.Contains("third time") ||
                 oracle.Contains("three or more") ||
                 oracle.Contains("exiled cards")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("RepeatedCombatThreshold");
                analysis.Reasons.Add("Can eliminate opponents through repeated combat damage or accumulated combat requirements.");
            }

            // Random Event Threshold
            if (winSentences.Length > 0 &&
                (oracle.Contains("coin flip") ||
                 oracle.Contains("roll a six-sided die") ||
                 oracle.Contains("roll a d20") ||
                 oracle.Contains("luck counters")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("RandomEventThreshold");
                analysis.Reasons.Add("Can win by achieving a specified random event outcome.");
            }

            // Spell Recurrence
            if (winSentences.Length > 0 &&
                (oracle.Contains("cast this spell") ||
                 oracle.Contains("cast it again") ||
                 oracle.Contains("second time") ||
                 oracle.Contains("cast this spell from your hand")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("SpellRecurrence");
                analysis.Reasons.Add("Can win by casting or resolving a spell multiple times.");
            }

            // Spell Count
            if (winSentences.Length > 0 &&
                (oracle.Contains("cast ") ||
                 oracle.Contains("spells you've cast") ||
                 oracle.Contains("spells you cast")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("SpellCount");
                analysis.Reasons.Add("Can win by casting a specified number of spells.");
            }

            // Ability Activation
            if (winSentences.Length > 0 &&
                (oracle.Contains("activate this ability") ||
                 oracle.Contains("activate an ability") ||
                 oracle.Contains("activate only as a sorcery")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("AbilityActivation");
                analysis.Reasons.Add("Can win by activating an ability and meeting its requirements.");
            }

            // Mana Threshold
            if (winSentences.Length > 0 &&
                (oracle.Contains("mana pool") ||
                 oracle.Contains("mana of any color") ||
                 oracle.Contains("mana value")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("ManaThreshold");
                analysis.Reasons.Add("Can win by meeting a specified mana-related requirement.");
            }

            // Opponent Elimination
            if (winSentences.Length > 0 &&
                (oracle.Contains("each opponent loses the game") ||
                 oracle.Contains("target opponent loses the game") ||
                 oracle.Contains("that player loses the game")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("OpponentElimination");
                analysis.Reasons.Add("Can cause one or more opponents to lose the game.");
            }

            // Poison Threshold
            if (winSentences.Length > 0 &&
                (oracle.Contains("poison counters") ||
                 oracle.Contains("ten or more poison counters")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("PoisonThreshold");
                analysis.Reasons.Add("Can win by giving an opponent a specified number of poison counters.");
            }

            // Direct Life Loss
            if (winSentences.Length > 0 &&
                oracle.Contains("loses life") &&
                (oracle.Contains("loses the game") ||
                 oracle.Contains("lose the game")))
            {
                analysis.IsWinCondition = true;
                analysis.IsConditionalWinCondition = true;

                analysis.WinConditionTypes.Add("LifeLoss");
                analysis.Reasons.Add("Can eliminate an opponent through life loss.");
            }

            // Forced Draw
            if (oracle.Contains("the game is a draw"))
            {
                analysis.WinConditionTypes.Add("ForcedDraw");
                analysis.Reasons.Add("Can cause the game to end in a draw.");
            }

            // Loss Prevention
            if (oracle.Contains("you can't lose the game") ||
                oracle.Contains("you cannot lose the game"))
            {
                analysis.WinConditionTypes.Add("LossPrevention");
                analysis.Reasons.Add("Prevents you from losing the game.");
            }

            // Win Prevention
            if (oracle.Contains("you can't win the game") ||
                oracle.Contains("you cannot win the game"))
            {
                analysis.WinConditionTypes.Add("WinPrevention");
                analysis.Reasons.Add("Prevents you from winning the game.");
            }

            // Keywords and mechanics
            foreach (string keyword in card.Keywords)
            {
                if (keyword.Equals("Cascade", StringComparison.OrdinalIgnoreCase))
                {
                    analysis.Mechanics.Add("Cascade");
                }

                if (keyword.Equals("Storm", StringComparison.OrdinalIgnoreCase))
                {
                    analysis.Mechanics.Add("Storm");
                }

                if (keyword.Equals("Discover", StringComparison.OrdinalIgnoreCase))
                {
                    analysis.Mechanics.Add("Discover");
                }
            }

            // Creature identification
            if (type.Contains("creature"))
            {
                analysis.Roles.Add("Creature");
            }

            // Land identification
            if (type.Contains("land"))
            {
                analysis.Roles.Add("Land");
            }

            return analysis;
        }

        public List<CardAnalysis> AnalyzeDeck(List<Card> cards)
        {
            List<CardAnalysis> analyses = new();

            foreach (Card card in cards)
            {
                CardAnalysis analysis = AnalyzeCard(card);
                analyses.Add(analysis);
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

            FoxMield.Components.Models.DeckAnalysis result =
                new FoxMield.Components.Models.DeckAnalysis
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
                    {
                        result.RoleCounts[role] = 0;
                    }

                    result.RoleCounts[role] += quantity;
                }

                foreach (string mechanic in card.Mechanics)
                {
                    if (!result.MechanicCounts.ContainsKey(mechanic))
                    {
                        result.MechanicCounts[mechanic] = 0;
                    }

                    result.MechanicCounts[mechanic] += quantity;
                }
            }

            return result;
        }
    }
}
    
