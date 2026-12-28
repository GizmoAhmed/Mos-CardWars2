using AbilityEvents;
using CardScripts.CardData;
using Mirror;
using PlayerStuff;
using Tiles;
using UnityEngine;

namespace CardScripts.CardMovements
{
    public class CharmMovement : CardMovement
    {
        protected override bool ValidPlacement(Tile tile)
        {
            if (!(tile is CharmTile charmTile)) // has to be middle tile
                return false;
            
            // if can't get passed global checks, abort
            if (!base.ValidPlacement(tile))
                return false;
            
            // return true if one of your own tile, the close ones
            return charmTile.clientTileOwner;
        }

        [Command]
        protected override void CmdPlaceCardOnTile(GameObject tile)
        {
            base.CmdPlaceCardOnTile(tile);

            if (TryGetComponent(out PassiveListenerCard listener))
            {
                listener.RegisterPassiveAbility();
            }
            
            thisCardOwnerPlayerStats.AdjustPlayerCurrentSoul_ViaPlacement(usingSoul: true, amount: cardStats.soulUse);
            //thisCardOwnerPlayerStats.currentSoul -= cardStats.soulUse;
            
            // track placed charm
            thisCardOwnerPlayerStats.GetComponent<PlayerCardTracker>().Server_TrackTilePlacement(gameObject);
        }

        [Server]
        protected override void SetLogicalReferenceOnTile(Tile tile)
        {
            CharmTile charmTile = tile as CharmTile;
            
            // if the client is setting, refer to the tile on the other side for setting logical card
            if (logicalPlayerSide == 1)
            {
                charmTile = charmTile.across.GetComponent<CharmTile>();
            }

            charmTile.AddCharm(gameObject);
        }

        [Server]
        protected override void ClearLogicalReference_OnTile(Tile tile)
        {
            CharmTile charmTile = tile as CharmTile;

            charmTile?.RemoveCharm(gameObject);
        }

        [ClientRpc] // assume valid, so don't worry about ok to place or not
        protected override void RpcPlaceCardOnTile(GameObject tileObj)
        {
            base.RpcPlaceCardOnTile(tileObj);

            CharmTile charmTileScript = tileObj.GetComponent<CharmTile>();
            CharmTile visualCharmTile = charmTileScript;

            // VISUAL MIRRORING: If opponent's charm, show on their charm zone
            if (!isOwned)
            {
                GameObject acrossTile = charmTileScript.across;
                visualCharmTile = acrossTile.GetComponent<CharmTile>();
            }

            // Visual positioning (keep world space for charms)
            transform.SetParent(visualCharmTile.transform, true);

            // Update visual reference
            thisCardsVisualTile = visualCharmTile;
        }

        [Server]
        public override void ServerDiscard()
        {
            // if being discarded from the field, returning magic
            if (cardState == CardState.Field)
            {
                // remove tracking on placed charm
                thisCardOwnerPlayerStats.GetComponent<PlayerCardTracker>().Server_RemoveTilePlacement(gameObject);
                
                // return soul
                ReturnSoul();
            }

            base.ServerDiscard();
        }

        private void ReturnSoul()
        {
            thisCardOwnerPlayerStats.AdjustPlayerCurrentSoul_ViaPlacement(usingSoul: false, amount: cardStats.soulUse);
            // thisCardOwnerPlayerStats.currentSoul += cardStats.soulUse; // give back soulUse
        }
    }
}