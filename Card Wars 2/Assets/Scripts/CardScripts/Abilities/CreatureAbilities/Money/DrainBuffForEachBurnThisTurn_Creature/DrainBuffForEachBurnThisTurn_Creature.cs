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
    fileName = "DrainBuffForEachBurnThisTurn_Creature", 
    menuName = "Abilities/Creature/Money/DrainBuffForEachBurnThisTurn_Creature")]
public class DrainBuffForEachBurnThisTurn_Creature : ActiveAbilitySO
{
    public int drainBuffForEachDrain;
        
    public override void ExecuteAbility(GameObject thisCard, AbilityEventData eventData)
    {
        PlayerCardTracker playerCardTracker = thisCard.Ext_GetOwningCardTracker();

        int burns = playerCardTracker.fieldBurnsThisTurn;

        if (burns <= 0) return;  // no burns

        int drainBuff = burns * drainBuffForEachDrain;

        PlayerStats player = thisCard.Ext_GetOwningPlayerStats();
        
        player.UpdateDrain(amount: drainBuff, increase: true);
    } 

    public override bool ValidateAbility(GameObject thisCard)
    {
        if (!base.ValidateAbility(thisCard))
        {
            return false; // base checks fail
        }
        
        PlayerCardTracker playerCardTracker = thisCard.Ext_GetOwningCardTracker();

        int burns = playerCardTracker.fieldBurnsThisTurn;

        if (burns <= 0)
        {
            FloatCustomText_FromValidationReject(thisCard, "No Cards burned yet this turn");
            return false;  // no burns}
        }
        
        return true;
    }
}