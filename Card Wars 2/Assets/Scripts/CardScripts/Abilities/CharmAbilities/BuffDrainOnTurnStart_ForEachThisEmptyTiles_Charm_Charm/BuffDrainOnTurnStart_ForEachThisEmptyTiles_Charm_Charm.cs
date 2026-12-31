using AbilityEvents;
using CardScripts.Abilities;
using CardScripts.CardStatss;
using Extensions;
using CardScripts.Abilities.AbilityClasses;
using UnityEngine;
using PlayerStuff;
using Tiles;
using System.Collections.Generic;
using CardScripts.CardStats_Folder;

[CreateAssetMenu(
    fileName = "BuffDrainOnTurnStart_ForEachThisEmptyTiles_Charm_Charm", 
    menuName = "Abilities/Charm/BuffDrainOnTurnStart_ForEachThisEmptyTiles_Charm_Charm")]
public class BuffDrainOnTurnStart_ForEachThisEmptyTiles_Charm_Charm : PassiveAbilitySO
{
    public int drainPerEmptyTile;
        
    public override void ExecuteAbility(GameObject thisCard, AbilityEventData eventData)
    {
        int count = 0;

        List<MiddleTile> tiles = thisCard.Ext_GetOwnMiddleTiles();
        
        foreach (var tile in tiles) // count tiles with no creature
        {
            if (!tile.HasCreature) // has no creature
            {
                count++;
            }
        }

        if (count > 0)
        {
            PlayerStats player = thisCard.Ext_GetOwningPlayerStats();
        
            player.UpdateDrain(amount: count * drainPerEmptyTile, increase: true);
        }
    } 
}