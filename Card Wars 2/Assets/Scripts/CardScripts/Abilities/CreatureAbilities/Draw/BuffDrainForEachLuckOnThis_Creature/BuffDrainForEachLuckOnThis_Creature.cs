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
    fileName = "BuffDrainForEachLuckOnThis_Creature", 
    menuName = "Abilities/Creature/Draw/BuffDrainForEachLuckOnThis_Creature")]
public class BuffDrainForEachLuckOnThis_Creature : ActiveAbilitySO
{
    public int drainBuffPerLuck;
        
    public override void ExecuteAbility(GameObject thisCard, AbilityEventData eventData)
    {
        CreatureStats stats = thisCard.GetComponent<CreatureStats>();

        int luck = stats.cardBonusLuck;
        
        int drainBuff = luck * drainBuffPerLuck;

        PlayerStats player = thisCard.Ext_GetOwningPlayerStats();
        player.UpdateDrain(drainBuff, increase: true);
    } 

    public override bool ValidateAbility(GameObject thisCard)
    {
        if (!base.ValidateAbility(thisCard))
        {
            return false; // base checks fail
        }

        return true;
    }
}