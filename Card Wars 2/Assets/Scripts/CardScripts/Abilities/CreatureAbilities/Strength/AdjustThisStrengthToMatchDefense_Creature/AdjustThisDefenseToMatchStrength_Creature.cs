using AbilityEvents;
using CardScripts.Abilities;
using CardScripts.CardStatss;
using Extensions;
using CardScripts.Abilities.AbilityClasses;
using UnityEngine;
using PlayerStuff;
using Tiles;

[CreateAssetMenu(
    fileName = "AdjustThisDefenseToMatchStrength_Creature", 
    menuName = "Abilities/Creature/Strength/AdjustThisDefenseToMatchStrength_Creature")]
public class AdjustThisDefenseToMatchStrength_Creature : ActiveAbilitySO
{
    public override void ExecuteAbility(GameObject thisCard, AbilityEventData eventData)
    {
        CreatureStats stats = thisCard.GetComponent<CreatureStats>();
        
        int str = stats.strength;
        int def = stats.defense;

        if (str == def) // same? do nothing
        {
            return;
        }
        
        if (str > def) // buff up def to equal str
        {
            int diff = str - def;
            stats.UpdateCreatureDefense(amount: diff, buff: true, applyMult: false, source: null);
        }
        else // (str < def)
        {
            int diff = def - str; // damage to equal str
            stats.UpdateCreatureDefense(amount: diff, buff: false, applyMult: false, source: null);
        }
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