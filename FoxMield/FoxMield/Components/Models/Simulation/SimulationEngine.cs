using FoxMield.Components.Models;
using FoxMield.Components.Models.Simulation;

namespace FoxMield.Components.Services.Simulation
{
    public class SimulationEngine
    {
        private readonly ManaService manaService;
        private readonly CardEffectParser cardEffectParser;
        private readonly CardEffectExecutor cardEffectExecutor;

        public SimulationEngine(ManaService manaService, CardEffectParser cardEffectParser, CardEffectExecutor cardEffectExecutor)
        {
            this.manaService = manaService;
            this.cardEffectParser = cardEffectParser;
            this.cardEffectExecutor = cardEffectExecutor;
        }

        public bool CanPlayLand(SimulationState state, SimulationCard card)
        {
            return !state.HasWon &&
                   !state.HasLost &&
                   state.Turn > 0 &&
                   state.Hand.Contains(card) &&
                   IsLand(card) &&
                   state.LandsPlayedThisTurn < state.AllowedLandDrops;
        }

        public bool PlayLand(SimulationState state, SimulationCard card)
        {
            if (!CanPlayLand(state, card))
                return false;

            state.Hand.Remove(card);

            card.TurnEnteredBattlefield = state.Turn;
            card.IsTapped = EntersTapped(card);

            state.Battlefield.Add(card);

            state.LandsPlayedThisTurn++;
            state.TotalLandsPlayed++;

            return true;
        }

        private bool EntersTapped(SimulationCard card)
        {
            return card.OracleText.Contains($"{card.Name} enters tapped.", StringComparison.OrdinalIgnoreCase) ||
                   card.OracleText.Contains($"{card.Name} enters the battlefield tapped.", StringComparison.OrdinalIgnoreCase) ||
                   card.OracleText.Contains("This land enters tapped.", StringComparison.OrdinalIgnoreCase) ||
                   card.OracleText.Contains("This land enters the battlefield tapped.", StringComparison.OrdinalIgnoreCase);
        }

        public List<ManaAbility> GetAvailableManaAbilities(SimulationState state, SimulationCard card)
        {
            if (state.HasWon || state.HasLost)
                return new();

            if (!state.Battlefield.Contains(card))
                return new();

            return manaService.GetManaAbilities(card)
                .Where(a => !a.RequiresTap || !card.IsTapped)
                .Where(a => !a.RequiresTap || !IsCreature(card) || !card.HasSummoningSickness(state.Turn) || card.Data.Keywords.Contains("Haste", StringComparer.OrdinalIgnoreCase))
                .Where(a => CanActivateManaAbility(state, a))
                .ToList();
        }


        public bool TapForMana(SimulationState state, SimulationCard card, int abilityIndex)
        {
            List<ManaAbility> abilities = GetAvailableManaAbilities(state, card);

            if (abilityIndex < 0 || abilityIndex >= abilities.Count)
                return false;

            ManaAbility ability = abilities[abilityIndex];

            if (ability.ActivationCost != null)
            {
                if (!manaService.TryPay(state.Mana, ability.ActivationCost))
                    return false;
            }

            state.Life -= ability.LifePayment;

            if (ability.RequiresTap)
            {
                card.IsTapped = true;
            }

            if (ability.RequiresSacrifice)
            {
                state.Battlefield.Remove(card);
                state.Graveyard.Add(card);
            }

            foreach (var mana in ability.ProducedMana)
            {
                state.Mana.AddMana(mana.Key, mana.Value);
            }

            state.Life -= ability.SelfDamage;

            if (state.Life <= 0)
            {
                state.HasLost = true;
            }

            return true;
        }


        public void BeginTurn(SimulationState state, SimulationSettings settings)
        {
            if (state.HasWon || state.HasLost || !state.OpeningHandKept)
                return;

            state.Turn++;

            state.SpellsCastThisTurn = 0;
            state.CardsDrawnThisTurn = 0;
            state.LandsPlayedThisTurn = 0;
            state.AdditionalLandDropsThisTurn = 0;
            state.CombatCompleted = false;

            state.Mana.Clear();

            foreach (SimulationCard card in state.Battlefield)
            {
                card.IsTapped = false;
                card.HasAttackedThisTurn = false;
                card.TemporaryPowerModifier = 0;
                card.TemporaryToughnessModifier = 0;
                card.DamageMarked = 0;
            }

            RefreshStaticEffects(state);

            if (state.Turn > 1 || settings.DrawOnFirstTurn)
            {
                DrawCards(state, settings.CardsPerTurn);
            }
        }

        public void DrawCards(SimulationState state, int quantity)
        {
            cardEffectExecutor.ExecuteEffect(state, new CardEffect
            {
                Type = EffectType.DrawCards,
                Target = EffectTarget.Controller,
                Quantity = quantity
            });
        }

        public bool IsLand(SimulationCard card)
        {
            return HasCardType(card, "Land");
        }

        public bool IsCreature(SimulationCard card)
        {
            return HasCardType(card, "Creature");
        }

        public bool IsArtifact(SimulationCard card)
        {
            return HasCardType(card, "Artifact");
        }

        public bool IsEnchantment(SimulationCard card)
        {
            return HasCardType(card, "Enchantment");
        }

        private bool HasCardType(SimulationCard card, string type)
        {
            string typeLine = card.Data.Faces.Count > 0
                ? card.Data.Faces[0].TypeLine
                : card.Data.TypeLine;

            string primaryTypes = typeLine.Split('—')[0];

            return primaryTypes.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Contains(type, StringComparer.OrdinalIgnoreCase);
        }

        public SimulationState CreateSimulation(Dictionary<DeckEntry, Card> cardDetails, SimulationSettings settings, Random random)
        {
            SimulationState state = new()
            {
                Life = settings.StartingLife
            };

            foreach (var entry in cardDetails)
            {
                if (entry.Key.Section != "Commander" && entry.Key.Section != "Main Deck")
                    continue;

                for (int i = 0; i < entry.Key.Quantity; i++)
                {
                    SimulationCard card = new()
                    {
                        Data = entry.Value,
                        IsCommander = entry.Key.Section == "Commander"
                    };

                    if (card.IsCommander)
                    {
                        state.CommandZone.Add(card);
                    }
                    else
                    {
                        state.Library.Add(card);
                    }
                }
            }

            for (int i = 0; i < settings.OpponentCount; i++)
            {
                state.Opponents.Add(new SimulationOpponent
                {
                    Life = settings.StartingLife
                });
            }

            ShuffleLibrary(state.Library, random);

            DrawCards(state, settings.OpeningHandSize);

            return state;
        }

        private void ShuffleLibrary(List<SimulationCard> library, Random random)
        {
            for (int i = library.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);

                (library[i], library[j]) = (library[j], library[i]);
            }
        }

        public ManaCost? GetCastingCost(SimulationState state, SimulationCard card)
        {
            string manaCost = card.Data.ManaCost;

            if (string.IsNullOrWhiteSpace(manaCost))
                return null;

            ManaCost cost = manaService.ParseManaCost(manaCost);

            if (card.IsCommander && state.CommandZone.Contains(card))
            {
                cost.Generic += card.CommanderCastCount * 2;
            }

            return cost;
        }

        public bool CanCastSpell(SimulationState state, SimulationCard card, int xValue = 0)
        {
            if (state.HasWon || state.HasLost || state.Turn == 0)
                return false;

            if (!state.Hand.Contains(card) && !state.CommandZone.Contains(card))
                return false;

            if (IsLand(card))
                return false;

            ManaCost? cost = GetCastingCost(state, card);

            if (cost == null)
                return false;

            return manaService.CanPay(state.Mana, cost, xValue);
        }

        public bool IsPlaneswalker(SimulationCard card)
        {
            return HasCardType(card, "Planeswalker");
        }

        public bool IsBattle(SimulationCard card)
        {
            return HasCardType(card, "Battle");
        }

        public bool IsInstant(SimulationCard card)
        {
            return HasCardType(card, "Instant");
        }

        public bool IsSorcery(SimulationCard card)
        {
            return HasCardType(card, "Sorcery");
        }

        public bool IsPermanent(SimulationCard card)
        {
            return IsLand(card) ||
                   IsCreature(card) ||
                   IsArtifact(card) ||
                   IsEnchantment(card) ||
                   IsPlaneswalker(card) ||
                   IsBattle(card);
        }

        public bool CastSpell(SimulationState state, SimulationCard card, int xValue = 0)
        {
            if (!CanCastSpell(state, card, xValue))
                return false;

            ManaCost? cost = GetCastingCost(state, card);

            if (cost == null)
                return false;

            if (!manaService.TryPay(state.Mana, cost, xValue))
                return false;

            bool fromCommandZone = state.CommandZone.Contains(card);

            if (fromCommandZone)
            {
                state.CommandZone.Remove(card);
                card.CommanderCastCount++;
            }
            else
            {
                state.Hand.Remove(card);
            }

            state.SpellsCastThisTurn++;
            state.TotalSpellsCast++;

            if (IsPermanent(card))
            {
                card.TurnEnteredBattlefield = state.Turn;
                card.IsTapped = EntersTapped(card);

                state.Battlefield.Add(card);

                RefreshStaticEffects(state);

                if (!string.IsNullOrWhiteSpace(card.OracleText))
                {
                    state.UnresolvedEffects.Add($"{card.Name}: Permanent abilities may require manual resolution.");
                }
            }
            else
            {
                ResolveSpellEffects(state, card);

                state.Graveyard.Add(card);
            }

            cardEffectExecutor.CheckGameState(state);

            return true;
        }

        public HashSet<string> GetCommanderColorIdentity(SimulationState state)
        {
            return state.CommandZone
                .Concat(state.Hand)
                .Concat(state.Battlefield)
                .Concat(state.Graveyard)
                .Concat(state.Exile)
                .Concat(state.Library)
                .Where(c => c.IsCommander)
                .SelectMany(c => c.Data.ColorIdentity)
                .Select(c => c.ToString().ToUpperInvariant())
                .ToHashSet();
        }

        private bool CanActivateManaAbility(SimulationState state, ManaAbility ability)
        {
            if (state.Life < ability.LifePayment)
                return false;

            if (ability.RequiresCommanderColor)
            {
                HashSet<string> identity = GetCommanderColorIdentity(state);

                if (!ability.ProducedMana.Keys.All(identity.Contains))
                    return false;
            }

            if (ability.ActivationCost != null)
            {
                if (!manaService.CanPay(state.Mana, ability.ActivationCost))
                    return false;
            }

            return true;
        }

        private void ResolveSpellEffects(SimulationState state, SimulationCard card)
        {
            List<CardEffect> effects = cardEffectParser.ParseEffects(card);

            List<string> lines = card.OracleText
                .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Trim())
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .ToList();

            bool fullyRecognized = lines.All(line => effects.Any(e =>
                e.Trigger == EffectTrigger.SpellResolution &&
                e.OriginalText == line));

            if (!fullyRecognized)
            {
                state.UnresolvedEffects.Add($"{card.Name}: {card.OracleText}");
                return;
            }

            foreach (CardEffect effect in effects.Where(e => e.Trigger == EffectTrigger.SpellResolution))
            {
                if (!cardEffectExecutor.ExecuteEffect(state, effect))
                {
                    state.UnresolvedEffects.Add($"{card.Name}: {effect.OriginalText}");
                }

                if (state.HasWon || state.HasLost)
                    break;
            }
        }

        public void RefreshStaticEffects(SimulationState state)
        {
            state.AllowedLandDrops = 1 + state.AdditionalLandDropsThisTurn;

            foreach (SimulationCard card in state.Battlefield)
            {
                List<CardEffect> effects = cardEffectParser.ParseEffects(card);

                foreach (CardEffect effect in effects)
                {
                    if (effect.Trigger != EffectTrigger.Static)
                        continue;

                    if (effect.IsConditional || effect.IsVariable)
                        continue;

                    switch (effect.Type)
                    {
                        case EffectType.AdditionalLandDrops:
                            state.AllowedLandDrops += effect.Quantity;
                            break;
                    }
                }
            }
        }

        public bool CanMulligan(SimulationState state, SimulationSettings settings)
        {
            return settings.AllowMulligans &&
                   !state.HasLost &&
                   !state.HasWon &&
                   state.Turn == 0 &&
                   !state.OpeningHandKept &&
                   state.CardsToBottom < settings.OpeningHandSize;
        }

        public bool Mulligan(SimulationState state, SimulationSettings settings, Random random)
        {
            if (!CanMulligan(state, settings))
                return false;

            state.Library.AddRange(state.Hand);
            state.Hand.Clear();

            state.MulligansTaken++;

            state.CardsToBottom = Math.Max(0, state.MulligansTaken - (settings.FreeFirstMulligan ? 1 : 0));

            ShuffleLibrary(state.Library, random);

            DrawCards(state, settings.OpeningHandSize);

            return true;
        }

        public bool BottomOpeningCard(SimulationState state, SimulationCard card)
        {
            if (state.Turn != 0 || state.OpeningHandKept)
                return false;

            if (state.CardsToBottom <= 0 || !state.Hand.Contains(card))
                return false;

            state.Hand.Remove(card);
            state.Library.Insert(0, card);

            state.CardsToBottom--;

            return true;
        }

        public bool KeepOpeningHand(SimulationState state)
        {
            if (state.Turn != 0 || state.OpeningHandKept || state.CardsToBottom > 0)
                return false;

            state.OpeningHandKept = true;

            return true;
        }
    }
}