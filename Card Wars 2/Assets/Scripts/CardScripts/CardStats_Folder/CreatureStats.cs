using System;
using AbilityEvents;
using CardScripts.Abilities;
using CardScripts.CardData;
using CardScripts.CardDisplays;
using CardScripts.CardMovements;
using CardScripts.CardStats_Folder;
using Extensions;
using Mirror;
using PlayerStuff;
using Tiles;
using UnityEngine;

namespace CardScripts.CardStatss
{
    public class CreatureStats : CardStats
    {
        private CreatureDisplay _creatureDisplay;

        private CreatureMovement _creatureMovement;

        [Header("Creature Specific Stats")] [SyncVar(hook = nameof(Hook_UpdateCreatureStrength))]
        public int strength;

        [SyncVar] public int strengthMult = 1;

        [SyncVar(hook = nameof(Hook_UpdateCreatureDefense))]
        public int defense;

        [SyncVar] public int defenseMult = 1;

        [SyncVar(hook = nameof(UpdateScore))] public int score;

        [SyncVar(hook = nameof(Hook_UpdateAbilityCost))]
        public int abilityCost;

        [Header("Element")] // todo eventually have a hook here if you want element changes to update UI on the fly
        [SyncVar]
        public CreatureDataSO.Element element;

        [Header("Ability Stuff")] [Tooltip("Amount of floop blockers, if 0, can floop")]
        public int floopBlockers = 0;

        // how many times a creature can floop in a turn
        [SyncVar] public int maxFloops = 1;

        [SyncVar(hook = nameof(Hook_UpdateAbilityUses))]
        public int floopsLeft;

        [SyncVar] public bool multiFloop = false;
        [SyncVar] public bool isGamblingAbility = false;

        [Range(0, 100)] public int gambleChance = 0;

        [Header("Rune Booleans")]
        // If immortal, creature can't be killed and their defense can go negative as a result
        [SyncVar]
        public bool immortal = false;

        [Header("Blockers")] [SyncVar] public int canBuffStrength = 0;
        [SyncVar] public int canBuffDefense = 0;
        // [SyncVar] public bool canBeBuffed = true;

        protected override void Awake()
        {
            base.Awake(); // set base display 

            _creatureDisplay = Display as CreatureDisplay;

            if (_creatureDisplay == null)
            {
                Debug.LogError($"CreatureDisplay not found on {gameObject.name}!");
            }

            _creatureMovement = Movement as CreatureMovement;
        }

        public override void SetAndApplyCardData(CardDataSO data, bool serverCall)
        {
            base.SetAndApplyCardData(data, serverCall);

            // for specifically creature stats and data, add on this stuff:
            if (!serverCall)
            {
                // stats already set from base call above, use them here
                _creatureDisplay.UpdateUIStrength(strength);
                _creatureDisplay.UpdateCardUIDefense(defense);
                _creatureDisplay.UpdateUI_AbilityCost(abilityCost);
                _creatureDisplay.UpdateScoreUI(score);
            }
        }

        public override void SetStats_FromData()
        {
            base.SetStats_FromData();

            CreatureDataSO cData = cardData as CreatureDataSO;

            if (cData != null)
            {
                strength = cData.attack;
                defense = cData.defense;
                score = strength + defense;

                element = cData.element;

                abilityCost = cData.abilityCost;
            }
            else
            {
                Debug.LogError($"{gameObject.name}: card data was null when retrieved here");
            }
        }

        /// <summary>
        /// Check if this creature meets an element requirement
        /// </summary>
        public bool ElementMatch(CreatureDataSO.Element req)
        {
            if (req == CreatureDataSO.Element.Any)
            {
                return true;
            }

            return element == CreatureDataSO.Element.Any || element == req;
        }

        [Server] // called from inside a command
        public void UpdateCreatureStrength(int amount, bool buff, bool applyMult = true, Transform source = null)
        {
            if (amount == 0) // no point
            {
                CallAnim_ToFloatStatText(amount, buff,new Color32(255,77,121, 255));
                RpcPopTextAnimate(AnimTarget.Strength, buff);
                return;
            }

            if (applyMult == true) // apply mult
            {
                amount *= strengthMult;
            }

            // Get the middleTile this card is on
            Tile middleTile = GetComponent<CardMovement>().GetLogicalTile();
            TileEventManager tileEventManager = middleTile.GetComponent<TileEventManager>();

            if (buff)
            {
                if (canBuffStrength > 0) // > 0 means an ability incremented it, so can't buff
                {
                    anim.RpcFloatText("Buff Blocked", Color.red);
                    return;
                }

                strength += amount;

                // tell the middleTile the creature is on that it just got buffed, so the middleTile can tell other things on itself that
                tileEventManager.OnBuffCreatureStrengthOnTile(gameObject, amount);
            }
            else
            {
                strength -= amount; // can go negative

                // GlobalAbilityEventManager.GlobalAbilityManagerInstance.OnAnyCreatureStrengthNerfed(gameObject, amount);
                tileEventManager.OnNerfCreatureStrengthOnTile(gameObject, amount);
            }

            GlobalBroadCastStatChange(amount: amount, buff: buff, str: true);

            CallAnim_ToFloatStatText(amount, buff,new Color32(255,77,121, 255));
            RpcPopTextAnimate(AnimTarget.Strength, buff);
            
            ContributeCreatureScore_ToPlayer(
                oldScore: score,                // pass current score as old
                newScore: strength + defense);  // pass new score as strength + defense after stat update
            
            score = strength + defense; // then update score

            if (source != null) // source was passed, use it to draw line
            {
                RpcDrawLineToTarget(from: source);
            }
            
            anim.Server_JiggleCard();
        }

        [Server]
        public void UpdateCreatureDefense(int amount, bool buff, bool applyMult = true, Transform source = null)
        {
            if (amount == 0) // no point
            {
                RpcPopTextAnimate(AnimTarget.Defense, buff);
                CallAnim_ToFloatStatText(amount, buff,new Color32(48, 168, 165, 255));
                return;
            }

            if (applyMult == true)
            {
                amount *= defenseMult; // gluttony rune
            }

            // Get the middleTile this card is on
            Tile middleTile = GetComponent<CardMovement>().GetLogicalTile();
            TileEventManager tileEventManager = middleTile.GetComponent<TileEventManager>();

            if (buff)
            {
                if (canBuffDefense > 0) // > 0 means an ability incremented it, so can't buff
                {
                    anim.RpcFloatText("Buff Blocked", Color.red);
                    return;
                }

                // if (!canBeBuffed) return; // if can't be buffed, return

                defense += amount;

                GlobalBroadCastStatChange(amount: amount, buff: true, str: false);

                // tell the middleTile the creature is on that it just got buffed, so the middleTile can tell other things on itself that
                tileEventManager.OnBuffCreatureDefenseOnTile(gameObject, amount);
            }
            else
            {
                if (defense - amount <= 0 && !immortal) // can die and gonna die
                {
                    // broadcast left over defense instead of amount
                    // GlobalAbilityEventManager.GlobalAbilityManagerInstance.OnAnyCreatureDefenseNerfed(gameObject, defense);
                    tileEventManager.OnNerfCreatureDefenseOnTile(gameObject, defense);

                    // needs to happen before discard since those post discard values are problematic to some abilities
                    // ie logical player side being reset 
                    GlobalBroadCastStatChange(amount: amount, buff: false, str: false);

                    // unbinds runes as well btw, so all the broadcast stuff should happen before
                    GetComponent<CreatureMovement>().ServerDiscard();
                }
                else // survived, the blow or just immortal 
                {
                    defense -= amount;

                    GlobalBroadCastStatChange(amount: amount, buff: false, str: false);

                    // GlobalAbilityEventManager.GlobalAbilityManagerInstance.OnAnyCreatureDefenseNerfed(gameObject, amount);
                    tileEventManager.OnNerfCreatureDefenseOnTile(gameObject, amount);
                }
            }

            CallAnim_ToFloatStatText(amount, buff,new Color32(48, 168, 165, 255));
            RpcPopTextAnimate(AnimTarget.Defense, buff);
            
            ContributeCreatureScore_ToPlayer(
                oldScore: score,                // pass current score as old
                newScore: strength + defense);  // pass new score as strength + defense after stat update
            
            score = strength + defense; // then update score
            
            if (source != null) // source was passed, use it to draw line
            {
                RpcDrawLineToTarget(from: source);
            }
            
            anim.Server_JiggleCard();
        }
        
        private void GlobalBroadCastStatChange(int amount, bool buff, bool str)
        {
            if (GlobalAbilityEventManager.GlobalAbilityManagerInstance != null)
            {
                AbilityEventType statChangeType;

                if (buff && str) // buff to strength
                {
                    statChangeType = AbilityEventType.AnyCreatureStrengthBuff;
                }
                else if (!buff && str) // nerf to strength
                {
                    statChangeType = AbilityEventType.AnyCreatureStrengthNerf;
                }
                else if (buff && !str) // buff to defense
                {
                    statChangeType = AbilityEventType.AnyCreatureDefenseBuff;
                }
                else // if (!buff && !Strength) // nerf to defense
                {
                    statChangeType = AbilityEventType.AnyCreatureDefenseNerf;
                }

                AbilityEventData statData = new AbilityEventData(
                    type: statChangeType,
                    targ: gameObject,
                    val: amount
                );

                GlobalAbilityEventManager.GlobalAbilityManagerInstance
                    .TriggerEvents_ForAllSubscribersOfType(statData);
            }
            else
            {
                Debug.LogError(
                    $"<color=Orange>Failed Stat Change Broadcast</color> {name} couldn't find the GlobalAbilityEventManage Instance");
            }
        }

        public void Hook_UpdateCreatureStrength(int old, int newStrength)
        {
            _creatureDisplay.UpdateUIStrength(newStrength);

            // ContributeCreatureScore();
        }

        public void Hook_UpdateCreatureDefense(int oldDefense, int newDefense)
        {
            _creatureDisplay.UpdateCardUIDefense(newDefense);

            // ContributeCreatureScore();
        }

        private void ContributeCreatureScore_ToPlayer(int oldScore, int newScore)
        {
            CreatureMovement move = GetComponent<CreatureMovement>();

            // FIELD: only update player score for cards on the field (ie placing and stats change)
            // DISCARD: discard says to refresh stats, so don't mess with player score when resetting via discard since they are not on the board anymore
            if (move.cardState == CardMovement.CardState.Field)
            {
                /*int oldScore = score;
                int newScore = strength + defense;*/

                int diffScore = newScore - oldScore;

                // update player score accordingly
                GetComponent<CardMovement>().thisCardOwnerPlayerStats.AddPlayerScore(diffScore);
            }
        }

        [Server]
        public void ResetFloops()
        {
            floopsLeft = maxFloops;
        }

        /// <summary>
        /// Two ways that creature activations get here: Remotely or via the ability click
        /// </summary>
        [Server]
        public void ActivateCreatureAbility()
        {
            try
            {
                if (cardData.ability == null)
                {
                    Debug.LogError($"<color=orange>{gameObject.name}</color> has no ability set");
                    return;
                }

                if (!isGamblingAbility) // not gambling, just run ability
                {
                    ExecuteAndBroadcastAbility();
                }
                else
                {
                    // run chance
                    bool hit = cardData.ability.RollChance(chance: gambleChance, gameObject);

                    if (hit)
                    {
                        Debug.Log(
                            $"{gameObject.name} gambled on an additional floop and <color=green>won</color>: Activating Twice");

                        ExecuteAndBroadcastAbility();
                        
                        ActiveAbilitySO ability = cardData.ability as ActiveAbilitySO;

                        // check:
                        if (ability.ValidateAbility(gameObject)) // re-validate since something may have changed after the first execute
                        {
                            ExecuteAndBroadcastAbility(); // go again
                        }
                    }
                    /*else
                    {
                        Debug.Log($"{gameObject.name} gambled on an additional floop and <color=red>missed</color>");
                        // missed? too bad, ability wasn't set off at all
                    }*/
                }
            }
            catch (Exception e)
            {
                Debug.LogError(
                    $"Failed to activate ability <color=orange>{name}</color>. <color=red>Error</color>: {e.Message}");
            }
        }

        /// <summary>
        /// This creature was activated by means other than clicking on it's ability button and spending shards
        /// </summary>
        public void RemoteActivateThisCreature(Transform source = null)
        {
            ActiveAbilitySO ability = cardData.ability as ActiveAbilitySO;

            if (ability == null)
            {
                Debug.LogError($"Failed to activate ability on {gameObject.name}: <color=orange>Ability is not set</color>");
                return;
            }

            if (ability.ValidateAbility(gameObject))
            {
                ActivateCreatureAbility();
                
                if (source != null) // source was passed, use it to draw line
                {
                    RpcDrawLineToTarget(from: source);
                }
            }
        }

        private void ExecuteAndBroadcastAbility()
        {
            // Debug.Log($"<color=green>ExecuteAndBroadCastAbility</color> on {gameObject.name}");
            cardData.ability.ExecuteAbility(gameObject, null);

            anim.Server_JiggleCard();
            
            PlayerCardTracker playerCardTracker = gameObject.Ext_GetOwningCardTracker();

            // increment floop counter
            playerCardTracker.Server_IncrementCreatureActivation(gameObject);

            LocalWhisperCardAbilityActivate(this);
            GlobalBroadCastAbilityActivation();
        }

        private void GlobalBroadCastAbilityActivation()
        {
            if (GlobalAbilityEventManager.GlobalAbilityManagerInstance != null)
            {
                AbilityEventData abilityData = new AbilityEventData
                (
                    type: AbilityEventType.AnyCreatureAbility,
                    targ: gameObject
                );

                // tell event manager to tell everyone (that cares) that this creature activated
                GlobalAbilityEventManager.GlobalAbilityManagerInstance
                    .TriggerEvents_ForAllSubscribersOfType(abilityData);
            }
            else
            {
                Debug.LogError(
                    $"<color=Red>Failed Global Ability Broadcast</color> {name} couldn't find the GlobalAbilityEventManage Instance");
            }
        }

        private void LocalWhisperCardAbilityActivate(CreatureStats creature)
        {
            // get tile of creature flooped
            Tile tile = creature.GetComponent<CreatureMovement>().GetLogicalTile();

            TileEventManager tileEventManager = tile.gameObject.GetComponent<TileEventManager>();

            // tell tile manager to broadcast that this creature flooped
            tileEventManager.OnCreatureAbilityOnTile(creature.gameObject);
        }

        [Server]
        public void UpdateFloopsLeft(int amount, bool increase, Transform source = null)
        {
            if (increase)
            {
                floopsLeft += amount;
            }
            else
            {
                floopsLeft = Math.Max(0, floopsLeft - amount); // floops can't be negative
            }
            
            if (source != null) // source was passed, use it to draw line
            {
                RpcDrawLineToTarget(from: source);
            }
        }
        
        [Server]
        public void UpdateAbilityCost(int amount, bool increase, Transform source = null)
        {
            if (increase)
            {
                abilityCost += amount;
            }
            else
            {
                abilityCost -= amount;
            }
            
            if (source != null) // source was passed, use it to draw line
            {
                RpcDrawLineToTarget(from: source);
            }
        }

        public void Hook_UpdateAbilityCost(int oldCost, int newCost)
        {
            if (_creatureDisplay == null)
            {
                Debug.LogWarning("Hook fired but _creatureDisplay is null, may be a timing issue. gl fn");
                return;
            }

            _creatureDisplay.UpdateUI_AbilityCost(newCost);
        }

        public void UpdateScore(int oldScore, int newScore)
        {
            _creatureDisplay.UpdateScoreUI(newScore);
        }

        public void Hook_UpdateAbilityUses(int oldUses, int newUses)
        {
            _creatureDisplay.UpdateUI_AbilityUsesLeft(newUses);
        }
    }
}