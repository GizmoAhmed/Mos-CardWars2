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
    fileName = "TradeStrengthForDefense_Spell", 
    menuName = "Abilities/Spell/TradeStrengthForDefense_Spell")]
public class TradeStrengthForDefense_Spell : CastAbilitySO
{
    public override void ExecuteAbility(GameObject thisCard, AbilityEventData eventData)
    {
        CreatureStats creatureStats = eventData.Ext_GetCreatureStats_FromSpellCastEventData();
        
        int strength = creatureStats.strength;
        
        // trade stats
        creatureStats.UpdateCreatureDefense(strength, buff:true, applyMult: false); // lose all defense except 1
        creatureStats.UpdateCreatureStrength(strength, buff:false, applyMult: false); // give str all the def
    } 
    
    // only castable if creature has more than 0 strength to trade
    public override bool SpecificSpellPlacementConditions(Tile tile)
    {
        MiddleTile thisTile = tile as MiddleTile;

        if (thisTile.logicalCreature != null)
        {
            CreatureStats creatureStats = thisTile.logicalCreature.GetComponent<CreatureStats>();

            if (creatureStats.strength > 0)
            {
                return true;
            }
        }
        
        return false;
    }
}