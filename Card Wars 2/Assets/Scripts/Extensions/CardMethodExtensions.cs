using System.Collections.Generic;
using AbilityEvents;
using CardScripts.CardMovements;
using CardScripts.CardStats_Folder;
using CardScripts.CardStatss;
using GameManagement;
using Mirror;
using PlayerStuff;
using Tiles;
using UnityEngine;

namespace Extensions
{
    public static class CardMethodExtensions
    {
        /// <summary>
        /// Extension method: Given a card game object, returns it's logical server tile
        /// </summary>
        /// <param name="card">Card game object</param>
        /// <returns>Tile the parametrized card is attached to</returns>
        public static Tile Ext_GetTile(this GameObject card)
        {
            if (!NetworkServer.active)
            {
                Debug.LogError("GetTile_Ext called on client - ignoring!");
                return null;
            }

            Tile thisTile = LogicalTileOf(card);

            if (thisTile == null)
            {
                Debug.LogError(card.name + " has no Tile attached");
            }

            return thisTile;
        }

        private static Tile LogicalTileOf(GameObject card)
        {
            CardMovement cardMove = card.GetComponent<CardMovement>();
            Tile tile = cardMove.GetLogicalTile();
            return tile;
        }

        public static MiddleTile Ext_GetOppLeftmostTile(this GameObject card) =>
            TileManager.Instance.GetOpponentLeftmostTile(LogicalTileOf(card).serverPlayerSide);

        public static MiddleTile Ext_GetOppRightmostTile(this GameObject card) =>
            TileManager.Instance.GetOpponentRightmostTile(LogicalTileOf(card).serverPlayerSide);

        public static MiddleTile Ext_GetEitherAdjacentTile(this GameObject card, string rightORleft = "right")
        {
            // get tile
            MiddleTile thisTile = card.Ext_GetTile() as MiddleTile;

            if (rightORleft == "left")
            {
                return TileManager.Instance.GetLeftAdjacentTile(thisTile);
            }

            if (rightORleft == "right")
            {
                return TileManager.Instance.GetRightAdjacentTile(thisTile);
            }

            Debug.LogError(
                $"Extension Method GetEitherAdjacentTile: Passed in valid string '{rightORleft}' should say 'right' or 'left'");
            return null;
        }

        public static Tile Ext_GetTileAcrossFromThisTile(this Tile tile)
        {
            return TileManager.Instance.GetAcrossTile(tile.row,
                tile.column,
                tile.serverPlayerSide);
        }

        public static MiddleTile Ext_GetTileAcrossFromThisCard(this GameObject card)
        {
            MiddleTile thisTile = card.Ext_GetTile() as MiddleTile;

            MiddleTile acrossTile = thisTile.Ext_GetTileAcrossFromThisTile() as MiddleTile;

            return acrossTile;
        }

        public static List<MiddleTile> Ext_GetTilesAdjacentToThisCard(this GameObject card)
        {
            MiddleTile thisTile = LogicalTileOf(card) as MiddleTile;

            return TileManager.Instance.GetAdjacentTiles
                (thisTile.row, thisTile.column, thisTile.serverPlayerSide);
        }

        public static List<MiddleTile> Ext_GetTilesDiagonalToThisCard(this GameObject card)
        {
            MiddleTile thisTile = LogicalTileOf(card) as MiddleTile;

            return TileManager.Instance.GetDiagonalTiles(thisTile.serverPlayerSide, thisTile.column);
        }

        public static List<MiddleTile> Ext_GetAllMiddleTiles(this GameObject card) =>
            TileManager.Instance.GetAllMiddleTiles();

        public static List<MiddleTile> Ext_GetOwnMiddleTiles(this GameObject card)
        {
            CardMovement cardMove = card.GetComponent<CardMovement>();
            return TileManager.Instance.GetMiddleTilesForSide(cardMove.logicalPlayerSide);
        }
        
        public static List<MiddleTile> Ext_GetOppMiddleTiles(this GameObject card)
        {
            int mySide = LogicalTileOf(card).serverPlayerSide;
            return TileManager.Instance.GetMiddleTilesForSide(mySide == 0 ? 1 : 0);
        }

        // Damages the creature on this tile. Returns true if there was a creature to hit.
        public static bool Ext_DamageTile(this MiddleTile tile, int damage, Transform source = null)
        {
            if (!NetworkServer.active)
            {
                Debug.LogError("<color=orange>DamageTile_Ext</color> called on client - ignoring!");
                return false;
            }

            if (tile == null) return false; // no tile

            if (tile.logicalCreature == null) // empty tile
            {
                // todo do something, for now, just add player drain or lost money or sum
            }
            else // creature there
            {
                CreatureStats creature = tile.logicalCreature.GetComponent<CreatureStats>();
                creature.UpdateCreatureDefense(damage, buff: false, source: source);
            }

            return true;
        }

        public static void DamageTileAcross_Ext(this MiddleTile tile, int damage)
        {
            if (!NetworkServer.active)
            {
                Debug.LogError("<color=orange>DamageTileAcross_Ext</color> called on client - ignoring!");
                return;
            }

            MiddleTile across = tile.Ext_GetTileAcrossFromThisTile() as MiddleTile;

            Ext_DamageTile(tile: across, damage: damage);
        }

        /// <summary>
        /// Get the player that owns this card
        /// </summary>
        /// <param name="card"></param>
        /// <returns>player that owns this card</returns>
        public static PlayerStats Ext_GetOwningPlayerStats(this GameObject card)
        {
            if (!NetworkServer.active)
            {
                Debug.LogError("<color=orange>GetOwningPlayerStats_Ext</color> called on client - ignoring!");
                return null;
            }

            return card.GetComponent<CardMovement>().thisCardOwnerPlayerStats;
        }

        /// <summary>
        /// Get card tracker from the player that owns this card
        /// </summary>
        /// <param name="card"></param>
        /// <returns>Card tracker from the player that owns this card</returns>
        public static PlayerCardTracker Ext_GetOwningCardTracker(this GameObject card)
        {
            if (!NetworkServer.active)
            {
                Debug.LogError("<color=orange>GetOwningCardTracker_Ext</color> called on client - ignoring!");
                return null;
            }

            return card.Ext_GetOwningPlayerStats().GetComponent<PlayerCardTracker>();
        }

        /// <summary>
        /// Get the opponent of the player that owns this card
        /// </summary>
        /// <param name="player"></param>
        /// <returns>Opponent of the player that owns this card</returns>
        public static PlayerStats Ext_GetOpponentPlayerStats(this PlayerStats player)
        {
            if (!NetworkServer.active)
            {
                Debug.LogError("<color=orange>GetOpponent_Ext</color> called on client - ignoring!");
                return null;
            }

            GameManager gm = GameObject.FindObjectOfType<GameManager>();

            PlayerStats p1 = gm.Player1.identity.GetComponent<PlayerStats>();
            PlayerStats p2 = gm.Player2.identity.GetComponent<PlayerStats>();

            return player == p1 ? p2 : p1;
        }

        /// <summary>
        /// Overload: Get the opponent of the player that owns this card
        /// </summary>
        public static PlayerStats Ext_GetOpponentPlayerStats(this GameObject card)
        {
            PlayerStats owner = card.Ext_GetOwningPlayerStats();
            return owner == null ? null : owner.Ext_GetOpponentPlayerStats();
        }

        public static PlayerCardTracker Ext_GetOpponentCardTracker(this GameObject card)
        {
            // get this player
            PlayerStats thisCardOwnerStats = card.Ext_GetOwningPlayerStats();

            // get that players opponent
            PlayerStats oppStats = thisCardOwnerStats.Ext_GetOpponentPlayerStats();

            //get the card tracker
            return oppStats.GetComponent<PlayerCardTracker>();
        }

        public static bool Ext_IsCardOwnedByThisPlayer(this GameObject cardToCheckIfOwned, PlayerStats player)
        {
            PlayerStats owningPlayer = cardToCheckIfOwned.Ext_GetOwningPlayerStats();

            // if passed card owner same as passed player, then player owns passed card
            return owningPlayer == player;
        }

        /// <summary>
        /// Check if two cards belong to the same player
        /// using logical player side (server authoritative)
        /// </summary>
        public static bool Ext_IsSameOwner(this GameObject card, GameObject otherCard)
        {
            CardMovement thisMove = card.GetComponent<CardMovement>();
            CardMovement otherMove = otherCard.GetComponent<CardMovement>();

            if (thisMove == null || otherMove == null)
            {
                Debug.LogWarning("Ext_IsSameOwner: Missing CardMovement!");
                return false;
            }

            return thisMove.logicalPlayerSide == otherMove.logicalPlayerSide;
        }

        public static CreatureStats GetCreatureStats_FromBoundRune_Ext(this GameObject rune)
        {
            RuneMovement runeMove = rune.GetComponent<RuneMovement>();

            if (runeMove == null)
            {
                Debug.LogError($"Non-rune ({rune.name}) was passed to GetCreatureStats_FromBoundRune_Ext");
                return null;
            }

            CreatureStats boundCreatureStats = runeMove.creatureBoundTo.GetComponent<CreatureStats>();

            if (boundCreatureStats == null)
            {
                Debug.LogError(
                    $"Tried getting creature bound by {rune.name} in GetCreatureStats_FromBoundRune_Ext, <color=orange>but no creature was found</color>");
                return null;
            }

            return boundCreatureStats;
        }

        public static List<CreatureStats> Ext_GetAllActiveCreaturesForThisPlayer(this GameObject card)
        {
            PlayerCardTracker thisCardOwnerStats = card.Ext_GetOwningCardTracker();

            List<CreatureStats> oppsCreatures = thisCardOwnerStats.Server_GetThisPlayersOnFieldCreatures();

            if (oppsCreatures.Count == 0)
            {
                Debug.LogWarning("Attempted to get all active cards for this player, none found");
            }

            return oppsCreatures;
        }

        public static List<BuildingMovement> Ext_GetAllActiveBuildingsForThisPlayer(this GameObject card)
        {
            PlayerCardTracker thisCardOwnerStats = card.Ext_GetOwningCardTracker();

            List<BuildingMovement> yourBuildings = thisCardOwnerStats.Server_GetThisPlayersActiveBuildings();

            if (yourBuildings.Count == 0)
            {
                Debug.LogWarning("Attempted to get all active cards for this player, none found");
            }

            return yourBuildings;
        }

        public static List<CharmMovement> Ext_GetAllActiveCharmsForThisPlayer(this GameObject card)
        {
            List<CharmMovement> charms = card.Ext_GetOwningCardTracker().Server_GetThisPlayersActiveCharms();

            if (charms.Count == 0)
                Debug.LogWarning("Attempted to get all active charms for this player, none found");

            return charms;
        }

        public static List<CreatureStats> Ext_GetAllOpponentsActiveCreatures(this GameObject card)
        {
            PlayerCardTracker oppsCardTracker = card.Ext_GetOpponentCardTracker();

            List<CreatureStats> oppsCreatures = oppsCardTracker.Server_GetThisPlayersOnFieldCreatures();

            if (oppsCreatures.Count == 0)
            {
                Debug.LogWarning("Attempted to get all active opp cards, none found");
                return null;
            }

            return oppsCreatures;
        }

        public static List<BuildingMovement> Ext_GetAllOpponentsActiveBuildings(this GameObject card)
        {
            List<BuildingMovement> oppBuildings =
                card.Ext_GetOpponentCardTracker().Server_GetThisPlayersActiveBuildings();

            /*if (oppBuildings.Count == 0)
                Debug.LogWarning("Attempted to get all active opp buildings, none found");*/

            return oppBuildings;
        }

        public static List<CharmMovement> Ext_GetAllOppActiveCharms(this GameObject card)
        {
            PlayerCardTracker oppsCardTracker = card.Ext_GetOpponentCardTracker();

            List<CharmMovement> oppCharms = oppsCardTracker.Server_GetThisPlayersActiveCharms();

            return oppCharms;
        }

        public static List<CardStats> Ext_GetAnyAndAllFieldCards(this GameObject card)
        {
            List<CardStats> final = new List<CardStats>();

            PlayerCardTracker thisCardTracker = card.Ext_GetOwningCardTracker();

            final.AddRange(thisCardTracker.Server_GetThisPlayerAllActiveFieldCards() as List<CardStats>);

            PlayerCardTracker oppCardTracker = card.Ext_GetOpponentCardTracker();

            final.AddRange(oppCardTracker.Server_GetThisPlayerAllActiveFieldCards());

            return final;
        }

        public static int Ext_GetPlayerHandCount(this GameObject card)
        {
            PlayerCardTracker track = card.Ext_GetOwningCardTracker();

            return track.Server_GetPlayerHandCount();
        }

        public static List<GameObject> Ext_GetThisPlayerHand(this GameObject card)
        {
            PlayerCardTracker track = card.Ext_GetOwningCardTracker();

            return track.GetThisPlayersHand();
        }

        public static CreatureStats Ext_GetCreatureStats_FromSpellCastEventData(this AbilityEventData data)
        {
            MiddleTile middleTile = data.target.GetComponent<MiddleTile>();
            GameObject creatureOnTile = middleTile.logicalCreature;

            if (creatureOnTile == null)
            {
                Debug.LogError($"Could not find creature on middleTile {middleTile.gameObject.name}");
                return null;
            }

            return creatureOnTile.GetComponent<CreatureStats>();
        }

        public static BuildingMovement Ext_GetBuilding_FromSpellCastEventData(this AbilityEventData data)
        {
            MiddleTile middleTile = data.target.GetComponent<MiddleTile>();
            GameObject building = middleTile.logicalBuilding;

            if (building == null)
            {
                Debug.LogError(
                    $"Ext_GetBuilding_FromSpellCastEventData: Attempted to retrieve building from {middleTile.gameObject.name}, no building found");
                return null;
            }

            return building.GetComponent<BuildingMovement>();
        }

        public static List<CharmMovement> Ext_GetCharms_FromSpellCastEventData(this AbilityEventData data)
        {
            var charms = new List<CharmMovement>();

            CharmTile charmTile = data.target.GetComponent<CharmTile>();
            if (charmTile == null)
            {
                Debug.LogError($"Ext_GetCharms_FromSpellCastEventData: {data.target.name} is not a charm tile");
                return charms;
            }

            foreach (GameObject charm in charmTile.charms)
                charms.Add(charm.GetComponent<CharmMovement>());

            return charms;
        }

        public static CreatureStats Ext_GetCreatureStats_FromSharedBuildingsTile(this GameObject building)
        {
            MiddleTile thisTile = LogicalTileOf(building) as MiddleTile;

            if (thisTile != null)
            {
                if (thisTile.logicalCreature == null)
                {
                    // Debug.Log($"<color=orange>Ext_GetCreatureStats_FromSharedBuildingsTile</color> attempted to grab the creature at {thisTile}, but no creature was present, returning null");
                    return null;
                }

                GameObject creatureOnTile = thisTile.logicalCreature;
                CreatureStats creatureStats = creatureOnTile.GetComponent<CreatureStats>();

                return creatureStats;
            }

            Debug.LogError($"Couldn't find tile for this building ({building.name})");
            return null;
        }

        public static bool Ext_isCardOnField(this GameObject card)
        {
            return card.GetComponent<CardMovement>().cardState
                   == CardMovement.CardState.Field;
        }

        public static T Ext_GetRandomFromList<T>(this IReadOnlyList<T> list)
        {
            if (list == null || list.Count == 0)
            {
                Debug.LogWarning("GetRandom called on null or empty list!");
                return default;
            }

            return list.Count == 1 ? list[0] : list[Random.Range(0, list.Count)];
        }

        public static List<T> PickRandomItemsFromList<T>(this IReadOnlyList<T> list, int count)
        {
            var pool = new List<T>(list); // copy, so the real hand isn't touched
            var picked = new List<T>();
            count = Mathf.Min(count, pool.Count);

            for (int i = 0; i < count; i++)
            {
                int index = Random.Range(0, pool.Count);
                picked.Add(pool[index]);
                pool.RemoveAt(index); // can't be picked again
            }

            return picked;
        }

        public static bool IsSoulBasedCard(this GameObject card)
        {
            return card.TryGetComponent<CreatureMovement>(out _) ||
                   card.TryGetComponent<BuildingMovement>(out _) ||
                   card.TryGetComponent<CharmMovement>(out _);
        }
    }
}