using System;
using System.Collections.Generic;
using System.Linq;
using AbilityEvents;
using CardScripts;
using CardScripts.CardMovements;
using CardScripts.CardStats_Folder;
using CardScripts.CardStatss;
using Mirror;
using Modal;
using UnityEngine;

namespace PlayerStuff
{
    public class PlayerCardTracker : NetworkBehaviour
    {
        [SerializeField] private List<GameObject> serverDiscardedCards = new List<GameObject>();
        [SerializeField] private List<GameObject> serverHandContents = new List<GameObject>();
        [SerializeField] private List<GameObject> serverActiveFieldCards = new List<GameObject>();

        public int numOfCardsDrawnThisTurn;

        public int cardsPlacedThisTurn;

        public int creatureActivationsThisTurn;

        public int soulUpgradesThisTurn;

        [Header("Burn Tracking")]
        public int fieldBurnsThisTurn;
        public int handBurnsThisTurn;

        [Header("Temp Stats")] [Header("End Of Turn")] [SyncVar]
        public int tempFreePicks_ResetOnSwapPhase;

        [SyncVar] public int tempFreeOffering_ResetOnSwapPhase;

        [Header("When player hits ready")] [SyncVar]
        public int tempFreePicks_ResetOnPlayerReady;

        [SyncVar] public int tempFreeOffering_ResetOnPlayerReady;

        /// <summary>
        /// Called when a card is discarded - tracked on server
        /// </summary>
        [Server]
        public void Server_TrackDiscard(GameObject card)
        {
            serverDiscardedCards.Add(card);
            // Debug.Log($"[Server] Tracked discard: {card.name}. Cards discarded: {_serverDiscardedCards.Count}");

            // since discarded, reset runtime data
            CardRuntimeData data = card.GetComponent<CardRuntimeData>();
            data.ResetCardRunTimeData();
        }

        /// <summary>
        /// Server gets last discarded card directly
        /// </summary>
        [Server]
        public GameObject Server_GetLastDiscard()
        {
            if (serverDiscardedCards.Count == 0)
                return null;

            // Find last non-null card (some might have been destroyed)
            for (int i = serverDiscardedCards.Count - 1; i >= 0; i--)
            {
                if (serverDiscardedCards[i] != null)
                    return serverDiscardedCards[i];

                // todo if you want it removed

                // _serverDiscardedCards.RemoveAt(i);
            }

            return null;
        }

        [Server]
        public void Server_TrackAddToHand(GameObject card)
        {
            serverHandContents.Add(card);
            /*Debug.Log($"[Server] Tracked add to hand: {card.name}, " +
                      $"total: {_serverHandContents.Count}");*/

            numOfCardsDrawnThisTurn++;
        }

        [Server]
        public void Server_IncrementCreatureActivation(GameObject card)
        {
            creatureActivationsThisTurn++;

            Debug.Log
            (
                $"<color=cyan>IncrementCreatureActivation</color> on {card.name}: " +
                $"Total floops this turn = {creatureActivationsThisTurn}"
            );
        }

        [Server]
        public void Server_IncrementSoulUpgrades(int newMaxSoul)
        {
            soulUpgradesThisTurn++;
        }

        [Server]
        public void Server_IncrementCardBurn(bool burnedFromField)
        {
            if (burnedFromField)
            {
                fieldBurnsThisTurn++;
            }
            else
            {
                handBurnsThisTurn++;
            }
        }

        [Server]
        public void Server_RemoveFromHand(GameObject card)
        {
            serverHandContents.Remove(card);
            /*Debug.Log($"[Server] removing {card.name} from hand tracker, " +
                      $"total: {_serverHandContents.Count}");*/
        }

        [Server]
        public void GlobalBroadcastAddToHand(GameObject card, bool isDuplicate = false)
        {
            if (GlobalAbilityEventManager.GlobalAbilityManagerInstance != null)
            {
                AbilityEventData addToHandData = new AbilityEventData(
                    type: AbilityEventType.AnyAddCardToHand,
                    targ: card,

                    // prevent infinite loop duplication
                    customData: new Dictionary<string, object>
                    {
                        { "isDuplicate", isDuplicate }
                    }
                    // below broadcast will return to the ability that listens+redraws
                    // and if the above flag is true, won't duplicate a draw again
                );

                // tell event manager to tell everyone (that cares) that the turn ended
                GlobalAbilityEventManager.GlobalAbilityManagerInstance
                    .TriggerEvents_ForAllSubscribersOfType(addToHandData);
            }
            else
            {
                Debug.LogError(
                    $"<color=Red>Failed Add-To-Hand Broadcast</color> {name} couldn't find the GlobalAbilityEventManage Instance");
            }
        }

        [Server]
        public void Server_PlayerHitsReady()
        {
            PlayerStats playerStats = GetComponent<PlayerStats>();

            playerStats.UpdateFreeCardPicks(amount: tempFreePicks_ResetOnPlayerReady, increase: true);
            tempFreePicks_ResetOnPlayerReady = 0;

            playerStats.UpdateFreeCardsOffered(amount: tempFreeOffering_ResetOnPlayerReady, increase: true);
            tempFreeOffering_ResetOnPlayerReady = 0;
        }

        /// <summary>
        /// Turn Manager calls this when the turn ends
        /// </summary>
        [Server]
        public void Server_EndOfTurnCardTrackerIncrement()
        {
            numOfCardsDrawnThisTurn = 0;
            cardsPlacedThisTurn = 0;
            creatureActivationsThisTurn = 0;
            fieldBurnsThisTurn = 0;
            handBurnsThisTurn = 0;
            soulUpgradesThisTurn = 0;

            // temp stats
            PlayerStats playerStats = GetComponent<PlayerStats>();

            // temp free picks
            playerStats.UpdateFreeCardPicks(amount: tempFreePicks_ResetOnSwapPhase, increase: false);
            tempFreePicks_ResetOnSwapPhase = 0;

            // temp free offering
            // reset back to pre-temp offering
            playerStats.UpdateFreeCardsOffered(amount: tempFreeOffering_ResetOnSwapPhase, increase: false);
            tempFreeOffering_ResetOnSwapPhase = 0; // reset temp offering

            Server_ResetFloops_OfAllCreatures();

            Server_DiscardSpentSpellsInHand();

            // increment data that is turn based
            foreach (GameObject card in serverActiveFieldCards)
            {
                CardRuntimeData runtimeData = card.GetComponent<CardRuntimeData>();
                runtimeData.EndOfTurn_RunTimeDataIncrement();
            }
        }

        [Server]
        private void Server_DiscardSpentSpellsInHand()
        {
            List<GameObject> spentSpells = serverHandContents
                .Where(card => card != null
                               && card.TryGetComponent(out SpellMovement spell)
                               && !spell.UsesLeft) // no uses left 
                .ToList(); // snapshot before the list changes

            foreach (GameObject card in spentSpells)
            {
                card.GetComponent<CardMovement>().ServerDiscard();
            }
        }

        [Server]
        private void Server_ResetFloops_OfAllCreatures()
        {
            List<CreatureStats> allCreaturesOnField = Server_GetThisPlayersOnFieldCreatures();

            foreach (CreatureStats creatureStats in allCreaturesOnField)
            {
                // Debug.Log($"Tracker resetting <color=orange>{creatureStats.gameObject.name}</color> floops to {creatureStats.maxFloops}");
                creatureStats.ResetFloops();
            }
        }

        [Server]
        public void Server_TrackTilePlacement(GameObject card)
        {
            serverActiveFieldCards.Add(card);
            // Debug.Log($"<color=cyan>Tracker added</color> {card.name} to tile tracker. Current count: {_serverActiveFieldCards.Count}");

            cardsPlacedThisTurn++;
        }

        [Server]
        public void Server_RemoveTilePlacement(GameObject card)
        {
            serverActiveFieldCards.Remove(card);
            //Debug.Log($"<color=orange>Tracker removed</color> {card.name} from tile tracker. Current count: {_serverActiveFieldCards.Count}");
        }

        [Server]
        public List<CardStats> Server_GetThisPlayerAllActiveFieldCards()
        {
            List<CardStats> allActiveFieldCards = new List<CardStats>();

            foreach (GameObject card in serverActiveFieldCards)
            {
                if (card.GetComponent<CreatureMovement>() ||
                    card.GetComponent<BuildingMovement>() ||
                    card.GetComponent<CharmMovement>())
                {
                    allActiveFieldCards.Add(card.GetComponent<CardStats>());
                }
            }

            return allActiveFieldCards;
        }

        [Server]
        public List<GameObject> GetThisPlayersHand()
        {
            return serverHandContents;
        }

        [Server]
        public List<GameObject> GetThisPlayerSoulCardsInHand()
        {
            return serverHandContents.Where(card =>
                    card.TryGetComponent<CreatureMovement>(out _) ||
                    card.TryGetComponent<BuildingMovement>(out _) ||
                    card.TryGetComponent<CharmMovement>(out _))
                .ToList();
        }

        /// <summary>
        /// Get all CreatureStats currently on the field
        /// </summary>
        [Server]
        public List<CreatureStats> Server_GetThisPlayersOnFieldCreatures()
        {
            List<CreatureStats> creatures = new List<CreatureStats>();

            foreach (GameObject card in serverActiveFieldCards)
            {
                if (card != null && card.TryGetComponent(out CreatureStats stats))
                {
                    creatures.Add(stats);
                }
            }

            return creatures;
        }

        /// <summary>
        /// Get all Buildings currently on the field for this player
        /// </summary>
        [Server]
        public List<BuildingMovement> Server_GetThisPlayersActiveBuildings()
        {
            List<BuildingMovement> builds = new List<BuildingMovement>();

            foreach (GameObject card in serverActiveFieldCards)
            {
                if (card != null && card.TryGetComponent(out BuildingMovement build))
                {
                    builds.Add(build);
                }
            }

            return builds;
        }

        [Server]
        public List<CharmMovement> Server_GetThisPlayersActiveCharms()
        {
            List<CharmMovement> charms = new List<CharmMovement>();

            foreach (GameObject card in serverActiveFieldCards)
            {
                if (card != null && card.TryGetComponent(out CharmMovement build))
                {
                    charms.Add(build);
                }
            }

            return charms;
        }

        [Server]
        public List<SpellStats> Server_GetThisPlayerInHandSpells()
        {
            List<SpellStats> spells = new List<SpellStats>();

            foreach (GameObject card in serverHandContents)
            {
                if (card != null && card.TryGetComponent(out SpellStats stats))
                {
                    spells.Add(stats);
                }
            }

            return spells;
        }

        [Server]
        public int Server_GetPlayerHandCount()
        {
            return serverHandContents.Count;
        }
    }
}