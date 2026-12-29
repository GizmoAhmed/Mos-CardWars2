using System;
using System.Collections.Generic;
using AbilityEvents;
using Buttons;
using CardScripts;
using CardScripts.Abilities;
using CardScripts.CardData;
using CardScripts.CardMovements;
using CardScripts.CardStats_Folder;
using CardScripts.CardStatss;
using Mirror;
using Tiles;
using Unity.VisualScripting;
using UnityEngine;

namespace PlayerStuff
{
    [RequireComponent(typeof(PlayerUI))]
    public class PlayerStats : NetworkBehaviour
    {
        public PlayerUI ui;
        
        public PlayerCardTracker cardTracker;

        [Header("Soul")] [SyncVar(hook = nameof(Hook_PlayerCurrentSoulUIUpdate))]
        public int currentSoul;

        [SyncVar(hook = nameof(Hook_PlayerMaxSoulUIUpdate))]
        public int maxSoul;

        public bool OverSouled => currentSoul < 0;

        [Tooltip(
            "The amount of cards blocking this player's ability to upgrade their soul. If zero, there are no blockers. If > 0, soul is being blocked.")]
        [SyncVar]
        public int canUpgradeSoul = 0;

        [Header("Shards")] [SyncVar(hook = nameof(ShardsUpdate))]
        public int shards;

        [Header("Score")] [SyncVar(hook = nameof(PlayerScoreStatUpdate))]
        public int playerTotalScore;

        [Header("Health")] [SyncVar(hook = nameof(Hook_HealthUpdate))]
        public int health;
        
        [SyncVar(hook = nameof(Hook_DrainUpdate_ClientUI))]
        public int drain;
        public int startingDrain; // set by game manager and reset to at the end of each turn

        [Header("Rounds Won")] [SyncVar(hook = nameof(RoundsWonUpdate))]
        public int roundsWon;

        [Header("Rounds Required")] [SyncVar(hook = nameof(RoundsRequiredUpdate))]
        public int roundsRequired;

        [Header("Upgrade Cost")] [SyncVar(hook = nameof(UpgradeCostUpdate))]
        public int upgradeCost;

        [Header("Free Draw Parameters")] [SyncVar(hook = nameof(FreeDrawsLeftUpdate))]
        public int freeDrawsLeft;

        [SyncVar] public int freeDrawsPerTurn;

        [SyncVar(hook = nameof(ChoiceUpdate))] public int freeCardPicks;
        [SyncVar(hook = nameof(OfferUpdate))] public int freeCardsOffered;
        
        private const int MinFreeCardsOffered = 2;

        [SyncVar] public int playerBonusLuck = 0;

        public void InitUI()
        {
            ui = GetComponent<PlayerUI>();
            ui.Init(this);

            if (ui == null) Debug.LogError("PlayerStats UI component could not be initialized.");
        }

        [Command]
        public void CmdUpgradeMagic()
        {
            // todo, upgrade amount stat, that way the 1 can be changed that variable can be made into an ability
            if (shards >= upgradeCost && canUpgradeSoul == 0)
            {
                shards -= upgradeCost; // spend money
                UpdatePlayerMaxSoul_ViaUpgrade(increase: true, amount: 1); // raise soul
                upgradeCost += 1; // up the cost
            }
        }

        [Server]
        public void AdjustPlayerCurrentSoul_ViaPlacement(bool usingSoul, int amount)
        {
            int oldMaxSoul = maxSoul;
            int oldCurrentSoul = currentSoul;

            if (usingSoul)
            {
                currentSoul -= amount;
            }
            else
            {
                currentSoul += amount;
            }

            GlobalBroadCastSoulAdjust(oldCurrent: oldCurrentSoul, oldMax: oldMaxSoul);
        }

        /// <summary>
        /// This one adjusts the player max soul directly via ie upgrade, since max soul is the soul number that gets adjusted this way
        /// This is not the one that does it when cards are placed or discarded
        /// </summary>
        /// <param name="increase"></param>
        /// <param name="amount"></param>
        /// <param name="ignoreAnySoulUpgradeBlock"></param>
        [Server]
        public void UpdatePlayerMaxSoul_ViaUpgrade(bool increase, int amount, bool ignoreAnySoulUpgradeBlock = false)
        {
            // some cards decrement soul, then upgrade it back up on de-execute.
            // those abilities should ignore canBeUpgraded because otherwise, for example, an ability like drought, would have its effects would be permanent
            if (increase && canUpgradeSoul > 0 && !ignoreAnySoulUpgradeBlock)
            {
                return;
            }

            int oldMaxSoul = maxSoul;
            int oldCurrentSoul = currentSoul;

            if (increase) // increasing soul
            {
                maxSoul += amount;
                currentSoul += amount;
                
                GlobalBroadCast_MaxSoulUpgrade();
                
                // track soul upgrades for this turn
                GetComponent<PlayerCardTracker>().Server_IncrementSoulUpgrades(newMaxSoul: maxSoul);
            }
            else
            {
                maxSoul -= amount;
                currentSoul -= amount;
            }

            GlobalBroadCastSoulAdjust(oldCurrent: oldCurrentSoul, oldMax: oldMaxSoul);
        }

        private void GlobalBroadCastSoulAdjust(int oldCurrent, int oldMax)
        {
            if (GlobalAbilityEventManager.GlobalAbilityManagerInstance != null)
            {
                AbilityEventData soul = new AbilityEventData(
                    AbilityEventType.AnyPlayerSoulAdjustment,
                    targ: gameObject, // this player gameobject
                    customData: new Dictionary<string, object>()
                );

                soul.CustomData["oldCurrent"] = oldCurrent;
                soul.CustomData["oldMax"] = oldMax;

                // tell event manager to tell everyone (that cares) about this event
                GlobalAbilityEventManager.GlobalAbilityManagerInstance.TriggerEvents_ForAllSubscribersOfType(
                    soul);
            }
            else
            {
                Debug.LogError($"{gameObject.name} couldn't find the ability event manager");
            }
        }

        private void GlobalBroadCast_MaxSoulUpgrade()
        {
            if (GlobalAbilityEventManager.GlobalAbilityManagerInstance != null)
            {
                AbilityEventData soul = new AbilityEventData(
                    AbilityEventType.AnyPlayerSoulUpgrade,
                    targ: gameObject, // this player object
                    val: maxSoul
                );
                
                // tell event manager to tell everyone (that cares) about this event
                GlobalAbilityEventManager.GlobalAbilityManagerInstance.TriggerEvents_ForAllSubscribersOfType(
                    soul);
            }
            else
            {
                Debug.LogError($"{gameObject.name} couldn't find the ability event manager");
            }
        }

        [Command] // called from in game button click
        public void CmdBurn(GameObject cardToBurn)
        {
            CardMovement cardMove = cardToBurn.GetComponent<CardMovement>();

            if (!cardMove.CanMoveCard)
            {
                Debug.LogWarning($"Can't burn this card ({cardToBurn.name}), because it isn't your turn");
                return;
            }
            
            CardStats cardStats = cardToBurn.GetComponent<CardStats>();

            if (!cardStats.canBeBurned)
            {
                Debug.LogWarning($"{cardToBurn.name} can't be burned: blocked via spell or rune");
                return;
            }
            
            if (cardMove.cardState == CardMovement.CardState.Discard)
            {
                Debug.LogWarning($"Can't burn this card ({cardToBurn.name}), because it is in the discard pile");
                return;
            }
            
            // Burning from hand: refund shards, no cost
            if (cardMove.cardState == CardMovement.CardState.Hand)
            {
                if (!cardStats.canBeHandSold)
                {
                    Debug.LogWarning($"{cardToBurn.name} can't be burned from hand because being blocked");
                    return;
                } // can be burned from hand
                
                shards += cardStats.burnInHandReturn;
            }
            else
            {
                // Burning from the field: costs shards
                if (shards < cardStats.burnCost)
                {
                    Debug.LogWarning(
                        $"{cardToBurn.name} can't be burned: insufficient funds ({shards}/{cardStats.burnCost})");
                    return;
                }

                // spend shards for field cards
                shards -= cardStats.burnCost;
            }

            GlobalBroadcastBurn(cardToBurn, cardMove.cardState != CardMovement.CardState.Hand);
            cardMove.BurnCard();
        }

        // todo maybe split this function into each card type, so you don't have to use any
        private void GlobalBroadcastBurn(GameObject burnedCard, bool fieldBurn)
        {
            CardMovement burnedCardMovement = burnedCard.GetComponent<CardMovement>();

            // now each card type can broadcast their own thing, so abilities don't have to ask for all card types if they only care about one
            burnedCardMovement.GlobalBroadcastCardBurned(fieldBurn);

            /*if (GlobalAbilityEventManager.GlobalAbilityManagerInstance != null)
            {
                AbilityEventData burnData = new AbilityEventData(
                    AbilityEventType.AnyCardBurned,
                    burnedCard
                );

                // tell event manager to tell everyone (that cares) that a card was burned
                GlobalAbilityEventManager.GlobalAbilityManagerInstance.TriggerEvents_ForAllSubscribersOfType(
                    burnData);
            }
            else
            {
                Debug.LogError($"{gameObject.name} couldn't find the ability event manager");
            }*/
        }

        [Command]
        public void CmdCreatureAbility_ButtonPress(GameObject creatureToActivate)
        {
            CreatureStats creatureStats = creatureToActivate.GetComponent<CreatureStats>();

            ActiveAbilitySO ability = creatureStats.cardData.ability as ActiveAbilitySO;

            if (ability == null)
            {
                Debug.LogError($"Ability on {creatureToActivate.name} has no active ability");
                return;
            }

            CardAnimator cardAnimator = creatureToActivate.GetComponent<CardAnimator>();

            // floop amount check
            if (creatureStats.floopsLeft <= 0 && !creatureStats.multiFloop) // not enough floops, return
            {
                cardAnimator.RpcFloatText("Out Of ability uses", Color.red);
                return;
            }
            
            // validate now so doesn't spend money 
            bool canActivate = ability.ValidateAbility(creatureToActivate);

            if (!canActivate) return; 

            int cost = creatureStats.abilityCost;

            if (shards >= cost)
            {
                shards -= cost;
                creatureStats.floopsLeft -= 1;

                // negative floops means multifloop was used to buy pass not enough floops
                if (creatureStats.floopsLeft < 0)
                {
                    int drainRate = 2; // todo could equal ability cost
                    int nonNegFloopsLeft = creatureStats.floopsLeft * -1;

                    UpdateDrain(amount: nonNegFloopsLeft * drainRate, increase: false);
                    // drain -= nonNegFloopsLeft * drainRate;
                }

                // activates and broadcasts
                creatureStats.ActivateCreatureAbility();
            }
            else
            {
                cardAnimator.RpcFloatText("Insufficient Shards", Color.red);
                // Debug.LogWarning($"...Insufficient <color=yellow>shards</color> ({shards}) to activate {creatureToActivate.name} ({cost})");
            }
        }

        /// <summary>
        /// Called at end of each turn
        /// </summary>
        [Server]
        public void DrainHealth()
        {
            health -= drain;
        }

        [Server]
        public void AddPlayerScore(int amount)
        {
            // if (!isServer) return;
            playerTotalScore += amount;
        }

        [Command]
        public void CmdRequestFreeDraw()
        {
            if (freeDrawsLeft <= 0)
            {
                Debug.LogWarning($"{gameObject.name} tried to free-draw with no draws left");
                return;
            }

            freeDrawsLeft--;
            
            TargetOfferCardsOnModal(connectionToClient, freeCardPicks, freeCardsOffered);
        }

        [Command]
        public void CmdRequestPaidDraw(int choice, int offer)
        {
            if (choice < 1) return;
            if (offer <= choice) return;

            int drawCost = choice * 2 + offer;

            if (shards < drawCost)
            {
                Debug.LogWarning(
                    $"{gameObject.name} tried a paid draw ({drawCost}) with insufficient shards ({shards})");
                return;
            }

            shards -= drawCost;

            TargetOfferCardsOnModal(connectionToClient, choice, offer);
        }

        [TargetRpc]
        private void TargetOfferCardsOnModal(NetworkConnection target, int cardsToChoose, int cardsToOffer)
        {
            GetComponent<Player>().deckCollection.OfferCardsPreview(cardsToChoose, cardsToOffer);
        }

        [Server]
        public void UpdateShards(int amount, bool earn)
        {
            int change = earn ? amount : -amount;
            
            shards += change;
        }
        
        [Server]
        public void UpdateDrain(int amount, bool increase)
        {
            int change = increase ? amount : -amount;
            
            drain += change;
        }

        public void ResetDrain()
        {
            drain = startingDrain;
        }

        /// <summary>
        /// Update this player's draw modal picks per free draw
        /// Picks can be as low as zero, but can't be bigger than the current offering
        /// </summary>
        /// <param name="amount"></param>
        /// <param name="increase"></param>
        [Server]
        public void UpdateFreeCardPicks(int amount, bool increase)
        {
            int change = increase ? amount : -amount;
            
            freeCardPicks += change;
        }

        /// <summary>
        /// Update this players draw modal offering for the free draw
        /// Offering can be as big as it wants, but it can't be less that free card picks
        /// </summary>
        /// <param name="amount"></param>
        /// <param name="increase"></param>
        [Server]
        public void UpdateFreeCardsOffered(int amount, bool increase)
        {
            int change = increase ? amount : -amount;
            freeCardsOffered += change;
        }

        public void Hook_PlayerCurrentSoulUIUpdate(int oldMagic, int newMagic)
        {
            if (ui == null)
            {
                Debug.LogWarning("PlayerStats UI component is null when trying to update current soulUse\n" +
                                 "Attempting to add UI Component again");

                // weirdly, after putting lobby stuff, _ui was null-ing itself for the host.
                // Didn't know why. This seems like a band-aid solution but a solution nonetheless
                // InitUI(); 

                return;
            }

            if (currentSoul < 0)
            {
                ui.PlayerSoulUseUIUpdate(oldMagic, newMagic, updatingCurrentSoul: true, goingUnder: true);
                return;
            }

            ui.PlayerSoulUseUIUpdate(oldMagic, newMagic, updatingCurrentSoul: true);
        }

        public void Hook_PlayerMaxSoulUIUpdate(int oldMagic, int newMagic)
        {
            if (currentSoul > maxSoul)
            {
                ui.PlayerSoulUseUIUpdate(oldMagic, newMagic, updatingCurrentSoul: false, goingUnder: true);
                return;
            }

            ui.PlayerSoulUseUIUpdate(oldMagic, newMagic, updatingCurrentSoul: false);
        }

        public void ShardsUpdate(int oldMoney, int newMoney)
        {
            ui.MoneyUIUpdate(oldMoney, newMoney);
        }

        public void FreeDrawsLeftUpdate(int oldDraws, int newDraws)
        {
            ui.FreeDrawsUpdate(newDraws);
        }

        public void ChoiceUpdate(int old, int n)
        {
            ui.FreeChoiceUIUpdate(n);
        }

        public void OfferUpdate(int o, int n)
        {
            ui.FreeOfferUIUpdate(n);
        }

        public void PlayerScoreStatUpdate(int oldScore, int newScore)
        {
            ui.PlayerScoreUIUpdate(newScore);
        }

        public void Hook_HealthUpdate(int oldHealth, int newHealth)
        {
            ui.HealthUIUpdate(oldHealth, newHealth);
        }

        public void Hook_DrainUpdate_ClientUI(int oldDrain, int newDrain)
        {
            ui.DrainUIUpdate(oldDrain, newDrain);
        }

        public void RoundsWonUpdate(int oldRounds, int newRounds)
        {
            ui.RoundsUIUpdate(newRounds);

            // todo some kind of reset, clear the board or something
        }

        // should never actually change, but what the hell
        public void RoundsRequiredUpdate(int oldRounds, int newRounds)
        {
            ui.PopulateWinDots(newRounds);
        }

        public void UpgradeCostUpdate(int oldUpgradeCost, int newUpgradeCost)
        {
            ui.UpgradeUIUpdate(newUpgradeCost);
        }
    }
}