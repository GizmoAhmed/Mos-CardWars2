using System;
using AbilityEvents;
using Extensions;
using CardScripts.Abilities.AbilityClasses;
using CardScripts.CardStats_Folder;
using UnityEngine;
using Tiles;

[CreateAssetMenu(
    fileName = "DrawRandomCharm_FromCharmGroup_DrawnWithExtraSoul_Spell", 
    menuName = "Abilities/Spell/DrawRandomCharm_FromCharmGroup_DrawnWithExtraSoul_Spell")]
public class DrawRandomCharm_FromCharmGroup_DrawnWithExtraSoul_Spell : CastAbilitySO
{
    [Tooltip("The Additional soul cost placed on drawn building")]
    public int extraSoul;
        
    public override void ExecuteAbility(GameObject thisCard, AbilityEventData eventData)
    {
        Debug.Log($"Executing on {this} on {thisCard.name}");
        CharmTile charmTile = eventData.target.GetComponent<CharmTile>();

        if (charmTile.charms.Count <= 0) return; // empty

        GameObject charmPicked = charmTile.charms.Ext_GetRandomFromList(); // <-- errors here, can't resolve symbol

        GameObject dupeCharm = RedrawCard
        (
            redrawMe: charmPicked,
            drawToThisPlayer: thisCard.Ext_GetOwningPlayerStats()
        );
        
        // the soul use of a drawn building is whatever it's drawn with, it doesn't see or care what it is on the field. Account for that here:
        int baseSoul = dupeCharm.GetComponent<CardStats>().soulUse;
        int soulPresentOnField = charmPicked.GetComponent<CardStats>().soulUse;

        int add = Math.Max(0,soulPresentOnField - baseSoul);
        
        // add extra soul
        CardStats stats = dupeCharm.GetComponent<CardStats>();
        stats.UpdateSyncSoulToPlayer(extraSoul + add); // when animated and spawned at the same time, things get weird
    }
}