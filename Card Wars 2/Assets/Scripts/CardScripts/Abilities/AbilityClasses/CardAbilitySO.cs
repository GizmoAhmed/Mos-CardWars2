using System;
using System.Collections.Generic;
using System.Linq;
using AbilityEvents;
using CardScripts.CardMovements;
using CardScripts.CardStats_Folder;
using CardScripts.CardStatss;
using GameManagement;
using Mirror;
using PlayerStuff;
using Tiles;
using UnityEngine;
using CardScripts.CardData;
using Extensions;
using System.Reflection;
using System.Text.RegularExpressions;

namespace CardScripts.Abilities
{
    [Serializable]
    public abstract class CardAbilitySO : ScriptableObject
    {
        public enum AdjacentSide
        {
            Left,
            Right
        }

        [Server]
        protected virtual MiddleTile GetTileToSide(GameObject thisCard, AdjacentSide side)
        {
            string leftOrRight = side == AdjacentSide.Left ? "left" : "right";
        
            return thisCard.Ext_GetEitherAdjacentTile(leftOrRight);
        }

        [TextArea] public string abilityDescription;
        
        public virtual string SpecifyAbilityDescription()
        {
            /*
             The code swaps {baseStrengthBuffAmount} for the current value of that field, 
             so with baseStrengthBuffAmount = 2 the card shows Strength +2. 
             Change the field to 3, and it shows Strength +3, without touching the text.
             Regex.Replace scans the whole string, and for every piece that looks like {something} it calls your function with the match. 
             The function looks up a field with that name on the ability and returns its value as text, which replaces the whole {...}.
             */
            if (string.IsNullOrEmpty(abilityDescription)) return abilityDescription;

            return Regex.Replace(abilityDescription, @"\{(\w+)\}", match =>
            {
                string fieldName = match.Groups[1].Value;
                FieldInfo field = GetType().GetField(fieldName,
                    BindingFlags.Public | BindingFlags.Instance);

                if (field == null)
                {
                    Debug.LogError($"{name}: description token {{{fieldName}}} matches no public field");
                    return match.Value; // leave it visible so the typo is obvious
                }

                return field.GetValue(this)?.ToString() ?? "";
            });
        }

        public abstract void ExecuteAbility(GameObject thisCard, AbilityEventData eventData);

        /// <summary>
        /// An ability execution calls this when they want the tile the card is sitting on
        /// </summary>
        /// <param name="thisCard"></param>
        /// <param name="eventData"></param>
        /// <returns></returns>
        public CreatureStats GetCreature_FromTileInEventData(GameObject thisCard, AbilityEventData eventData)
        {
            CreatureStats creatureStats;

            if (eventData.CustomData !=
                null) // Execution was manual, called via placement in RegisterPassiveAbility, this building was placed on a middleTile
            {
                MiddleTile placedOnMiddleTile = eventData.CustomData["middleTile"] as MiddleTile;

                if (placedOnMiddleTile.logicalCreature != null) // middleTile has creature
                {
                    creatureStats = placedOnMiddleTile.logicalCreature.GetComponent<CreatureStats>();
                }
                else
                {
                    return null; // no creature to buff 
                }
            }
            else // Execution was passive, triggered by call back from event system, this building was told a creature was placed on it
            {
                if (thisCard == eventData.target)
                {
                    return null; // Don't buff self
                }

                creatureStats = eventData.target.GetComponent<CreatureStats>();

                // CreatureStats 
                if (creatureStats == null)
                {
                    return
                        null; // Not a creature, todo more ability event types (ie SpellCasted) would remove this if statement
                }
            }

            return creatureStats;
        }

        /// <summary>
        /// Essentially duplicates a card and adds to hand 
        /// </summary>
        /// <param name="redrawMe">the card you want to redraw</param>
        [Server]
        public GameObject RedrawCard(GameObject redrawMe, bool isDuplicate = false, PlayerStats drawToThisPlayer = null)
        {
            CardStats stats = redrawMe.GetComponent<CardStats>();

            string redrawID = stats.cardData.cardID;

            PlayerStats player = redrawMe
                .GetComponent<CardMovement>()
                .thisCardOwnerPlayerStats;

            if (drawToThisPlayer != null)
            {
                player = drawToThisPlayer;
            }

            MasterDeck masterDeck = FindObjectOfType<MasterDeck>();

            // redraw creature
            return masterDeck.CreateThenSpawnCard(redrawID, player, isDuplicate);
        }

        [Server]
        protected GameObject DrawCard_GivenCardDataSO(CardDataSO data, PlayerStats drawToThisPlayer)
        {
            MasterDeck masterDeck = FindObjectOfType<MasterDeck>();

            GameObject card = masterDeck.CreateThenSpawnCard(data.cardID, drawToThisPlayer);

            return card;
        }

        /// <summary>
        /// Pass a percentage it takes to win.
        /// 75% means 75% chance to hit, and 25% to fail
        /// </summary>
        /// <param name="chance">percentage to win</param>
        /// <returns>Hit or Miss</returns>
        [Server]
        public bool RollChance(int chance, GameObject card, bool jiggleOnHit = true)
        {
            CardStats stats = card.GetComponent<CardStats>();
            
            // don't worry about pride for this bit, pride uses roll chance directly from the creature, so nothing extra needs to be done here to accomodate for it
            chance += stats.cardBonusLuck; // any bonus luck this creature has
            
            chance = Mathf.Clamp(chance, 1, 100);
            
            // Debug.Log($"Roll on {card.name}: <color=green>{chance}%</color> to hit...");
            
            int roll = UnityEngine.Random.Range(1, 101);
            bool result = roll <= chance;

            if (result && jiggleOnHit)
            {
                AnimateAbilityExecute(card);
            }

            GlobalBroadCastRollChance(chance: chance, hit: result, cardTriggeredFrom: card);
            LocalTileWhisperRollChance(chance: chance, hit: result, cardTriggeredFrom: card);

            card.GetComponent<CardAnimator>()?.Server_ShowRollResult(result, chance);

            return result;
        }

        private void GlobalBroadCastRollChance(int chance, bool hit, GameObject cardTriggeredFrom)
        {
            if (GlobalAbilityEventManager.GlobalAbilityManagerInstance != null)
            {
                AbilityEventType chanceEvent = hit
                    ? AbilityEventType.AnyChanceHit
                    : // if hit
                    AbilityEventType.AnyChanceMissed; // else

                AbilityEventData luck = new AbilityEventData
                (
                    type: chanceEvent,
                    targ: cardTriggeredFrom,
                    val: chance
                );

                GlobalAbilityEventManager.GlobalAbilityManagerInstance.TriggerEvents_ForAllSubscribersOfType(luck);
            }
            else
            {
                Debug.LogError($"{cardTriggeredFrom.name} couldn't find the ability event manager");
            }
        }

        private void LocalTileWhisperRollChance(int chance, bool hit, GameObject cardTriggeredFrom)
        {
            Tile tile = cardTriggeredFrom.GetComponent<CardMovement>().GetLogicalTile();

            TileEventManager tileEventManager = tile.gameObject.GetComponent<TileEventManager>();

            tileEventManager.OnChanceOnTile(chance: chance, hit: hit, card: cardTriggeredFrom);
        }

        protected GameObject GetAnAdjacentCreature(GameObject thisCard, string leftOrRight)
        {
            MiddleTile adj = thisCard.Ext_GetEitherAdjacentTile(leftOrRight);

            if (adj == null) return null; // in a position where there is not right or left 

            // look at adjacent creature
            return adj.logicalCreature;
        }

        [Server]
        public void AnimateAbilityExecute(GameObject card)
        {
            CardAnimator anim = card.GetComponent<CardAnimator>();
            anim.Server_JiggleCard();
        }
        
        protected SpellStats GetRandomSpellInHand(GameObject card)
        {
            // get all spells in hand that can be buffed, so those with uses > 0
            List<SpellStats> spells = card.Ext_GetOwningCardTracker()
                .Server_GetThisPlayerInHandSpells()
                .Where(spell => spell.uses > 0)
                .ToList();
            
            if (spells.Count == 0)
            {
                return null;
            }

            return spells.Ext_GetRandomFromList();
        }
        
        /// <summary>
        /// Picks a random spell from your hand and increases it's usages by some percentage
        /// </summary>
        /// <param name="card">The Card using this function</param>
        /// <param name="percentage">The percentage passed as a whole number (ie if % = 50, converts to 0.50 in the function)</param>
        protected void IncreaseRandomConsumableUses_ByPercentage(GameObject card, int percentage)
        {
            // todo for balancing sake, make this get only of certain rarity
            SpellStats randomSpell = GetRandomSpellInHand(card);

            if (randomSpell == null) return;
            
            // int currentUses = randomSpell.uses;
            // Uses base uses set in the data ↓ instead of current ↑
            SpellDataSO spellData = randomSpell.cardData as SpellDataSO;
            int baseUses = spellData.uses;
            
            /*
             Claude says: Adding 99 before dividing by 100 rounds any remainder up, so 1 × 50 is 149 / 100 = 1. 
             I'd use this form, since it can't have float rounding surprises. 
             It also takes away the need for Math.Ceiling
             */
            int increase = (baseUses * percentage + 99) / 100;
        
            randomSpell.UpdateConsumableUses(amount: increase, increase: true, source: card.transform);
        }
    }
}