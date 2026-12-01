using System.Collections.Generic;
using AbilityEvents;
using CardScripts.Abilities;
using CardScripts.CardStatss;
using Extensions;
using CardScripts.Abilities.AbilityClasses;
using UnityEngine;
using PlayerStuff;
using Tiles;

[CreateAssetMenu(
    fileName = "ChanceToStrengthenAllYourCeatures_Creature", 
    menuName = "Abilities/Creature/Strength/ChanceToStrengthenAllYourCeatures_Creature")]
public class ChanceToStrengthenAllYourCeatures_Creature : ActiveAbilitySO
{
    [Tooltip("Chance to hit")] [Range(1, 100)]
    public int hitChance;
    
    public int strength;
        
    public override void ExecuteAbility(GameObject thisCard, AbilityEventData eventData)
    {
        if (RollChance(hitChance, thisCard))
        {
            List<CreatureStats> allCreatures = thisCard.Ext_GetAllActiveCreaturesForThisPlayer();

            foreach (var creature in allCreatures)
            {
                creature.UpdateCreatureStrength(amount: strength, buff: true, applyMult: true, source: thisCard.transform);
            }
        }

    }
}