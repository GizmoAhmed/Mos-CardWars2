using System;
using AbilityEvents;
using CardScripts.Abilities;
using CardScripts.Abilities.AbilityClasses;
using CardScripts.CardStats_Folder;
using CardScripts.CardStatss;
using Extensions;
using Tiles;
using UnityEngine;

[CreateAssetMenu(
    fileName = "DrawBuildingCastOn_DrawnWithExtraSoul_Spell", 
    menuName = "Abilities/Spell/DrawBuildingCastOn_DrawnWithExtraSoul_Spell")]
public class DrawBuildingCastOn_DrawnWithExtraSoul_Spell : CastAbilitySO
{
    [Tooltip("The Additional soul cost placed on drawn building")]
    public int extraSoul;
        
    public override void ExecuteAbility(GameObject thisCard, AbilityEventData eventData)
    {
        // get tile
        MiddleTile middleTile = eventData.target.GetComponent<MiddleTile>();
        
        // see building
        GameObject buildingOnTile = middleTile.logicalBuilding;

        if (buildingOnTile == null) return; // no building to redraw

        GameObject dupeBuilding = RedrawCard(
            buildingOnTile, // redraw building...
            
            //...but make sure it goes to the player that is casting this spell
            drawToThisPlayer: thisCard.Ext_GetOwningPlayerStats() 
            );

        // the soul use of a drawn building is whatever it's drawn with, it doesn't see or care what it is on the field. Account for that here:
        int baseSoul = dupeBuilding.GetComponent<CardStats>().soulUse;
        int soulPresentOnField = buildingOnTile.GetComponent<CardStats>().soulUse;

        int add = Math.Max(0,soulPresentOnField - baseSoul);
        
        // add extra soul
        CardStats stats = dupeBuilding.GetComponent<CardStats>();
        stats.UpdateSyncSoulToPlayer(extraSoul + add); // when animated and spawned at the same time, things get weird
    }
}