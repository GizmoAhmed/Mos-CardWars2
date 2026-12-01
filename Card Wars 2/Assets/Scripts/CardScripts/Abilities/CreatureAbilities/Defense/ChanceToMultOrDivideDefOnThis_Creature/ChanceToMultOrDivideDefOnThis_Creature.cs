using System;
using AbilityEvents;
using CardScripts.Abilities;
using CardScripts.CardStatss;
using Extensions;
using CardScripts.Abilities.AbilityClasses;
using UnityEngine;
using PlayerStuff;
using Tiles;

[CreateAssetMenu(
    fileName = "ChanceToMultOrDivideDefOnThis_Creature", 
    menuName = "Abilities/Creature/ChanceToMultOrDivideDefOnThis_Creature")]
public class ChanceToMultOrDivideDefOnThis_Creature : ActiveAbilitySO
{
    [Tooltip("Chance to hit")] [Range(1, 100)]
    public int hitChance;

    public int mult;
        
    public override void ExecuteAbility(GameObject thisCard, AbilityEventData eventData)
    {
        CreatureStats stats = thisCard.GetComponent<CreatureStats>();
        
        int currentDef = stats.defense;
        
        if (RollChance(hitChance, thisCard)) // hit
        {
            int addThisMuch = Math.Abs(currentDef * (mult - 1));
            
            stats.UpdateCreatureDefense(amount: addThisMuch, buff: true, applyMult: false);
        }
        else // miss
        {
            int subThisMuch = Math.Abs(currentDef / 2);
            
            stats.UpdateCreatureDefense(amount: subThisMuch, buff: false, applyMult: false);
        }
    }
}