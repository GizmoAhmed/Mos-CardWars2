using System;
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
    fileName = "FortifyAllForEachOverSoulUsed_Creature", 
    menuName = "Abilities/Creature/FortifyAllForEachOverSoulUsed_Creature")]
public class FortifyAllForEachOverSoulUsed_Creature : ActiveAbilitySO
{
    public int defBuffPerOverSoulUsed;
        
    public override void ExecuteAbility(GameObject thisCard, AbilityEventData eventData)
    {
        PlayerStats player = thisCard.Ext_GetOwningPlayerStats();

        if (!player.OverSouled) return; // nope
        
        int usedSoul = player.currentSoul;
        int soulUsedGoingOver = Math.Abs(usedSoul);

        var allYourCreatures = thisCard.Ext_GetAllActiveCreaturesForThisPlayer();

        foreach (var creature in allYourCreatures)
        {
            creature.UpdateCreatureDefense(amount: soulUsedGoingOver * defBuffPerOverSoulUsed, buff: true, applyMult: true, source: thisCard.transform);
        }
    } 

    public override bool ValidateAbility(GameObject thisCard)
    {
        if (!base.ValidateAbility(thisCard))
        {
            return false; // base checks fail
        }
        
        PlayerStats player = thisCard.Ext_GetOwningPlayerStats();

        if (!player.OverSouled)
        {
            FloatCustomText_FromValidationReject(thisCard, "You are not over-souled");
            return false;
        }

        return true;
    }
}