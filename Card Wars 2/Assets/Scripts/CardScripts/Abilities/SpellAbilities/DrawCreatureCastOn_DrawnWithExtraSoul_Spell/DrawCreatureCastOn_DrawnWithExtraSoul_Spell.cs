using System;
using AbilityEvents;
using CardScripts.Abilities;
using CardScripts.CardStatss;
using Extensions;
using CardScripts.Abilities.AbilityClasses;
using CardScripts.CardStats_Folder;
using UnityEngine;
using PlayerStuff;
using Tiles;

[CreateAssetMenu(
    fileName = "DrawCreatureCastOn_DrawnWithExtraSoul_Spell", 
    menuName = "Abilities/Spell/DrawCreatureCastOn_DrawnWithExtraSoul_Spell")]
public class DrawCreatureCastOn_DrawnWithExtraSoul_Spell : CastAbilitySO
{
    [Tooltip("The Additional soul cost placed on drawn creature")]
    public int extraSoul;
        
    public override void ExecuteAbility(GameObject thisCard, AbilityEventData eventData)
    {
        MiddleTile middleTile = eventData.target.GetComponent<MiddleTile>();

        GameObject creatureOnTile = middleTile.logicalCreature;
        
        GameObject dupeCreature = RedrawCard(
            creatureOnTile, // redraw building...
            
            //...but make sure it goes to the player that is casting this spell
            drawToThisPlayer: thisCard.Ext_GetOwningPlayerStats() 
        ); 
        
        // the soul use of a drawn building is whatever it's drawn with, it doesn't see or care what it is on the field. Account for that here:
        int baseSoul = dupeCreature.GetComponent<CardStats>().soulUse;
        int soulPresentOnField = creatureOnTile.GetComponent<CardStats>().soulUse;

        int add = Math.Max(0,soulPresentOnField - baseSoul);
        
        // add extra soul
        CardStats stats = dupeCreature.GetComponent<CardStats>();
        stats.UpdateSyncSoulToPlayer(extraSoul + add); // when animated and spawned at the same time, things get weird
    }
}