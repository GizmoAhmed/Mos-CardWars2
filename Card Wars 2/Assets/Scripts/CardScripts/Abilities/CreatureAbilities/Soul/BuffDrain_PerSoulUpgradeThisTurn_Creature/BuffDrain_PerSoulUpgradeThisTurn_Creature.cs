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
    fileName = "BuffDrain_PerSoulUpgradeThisTurn_Creature", 
    menuName = "Abilities/Creature/Soul/BuffDrain_PerSoulUpgradeThisTurn_Creature")]
public class BuffDrain_PerSoulUpgradeThisTurn_Creature : ActiveAbilitySO
{
    public int drainPerSoul;
        
    public override void ExecuteAbility(GameObject thisCard, AbilityEventData eventData)
    {
        PlayerCardTracker tracker = thisCard.Ext_GetOwningCardTracker();

        int upgradesThisTurn = tracker.soulUpgradesThisTurn;

        if (upgradesThisTurn == 0) return;
        
        int drainBuff= drainPerSoul * upgradesThisTurn;
        
        PlayerStats player = thisCard.Ext_GetOwningPlayerStats();
        
        player.UpdateDrain(amount: drainBuff, increase: true);
    } 

    public override bool ValidateAbility(GameObject thisCard)
    {
        if (!base.ValidateAbility(thisCard))
        {
            return false; // base checks fail
        }
        
        PlayerCardTracker tracker = thisCard.Ext_GetOwningCardTracker();

        int upgradesThisTurn = tracker.soulUpgradesThisTurn;

        if (upgradesThisTurn == 0)
        {
            FloatCustomText_FromValidationReject(thisCard, "Soul wasn't upgraded this turn");
            return false;
        }

        return true;
    }
}