using AbilityEvents;
using CardScripts.Abilities;
using CardScripts.CardStatss;
using Extensions;
using CardScripts.Abilities.AbilityClasses;
using UnityEngine;
using PlayerStuff;
using Tiles;

[CreateAssetMenu(
    fileName = "ChanceToEarnFreeDrawOffering_Creature", 
    menuName = "Abilities/Creature/Draw/ChanceToEarnFreeDrawOffering_Creature")]
public class ChanceToEarnFreeDrawOffering_Creature : ActiveAbilitySO
{
    [Tooltip("Chance to get offering")] [Range(1, 100)]
    public int hitChance;

    public int offering;
        
    public override void ExecuteAbility(GameObject thisCard, AbilityEventData eventData)
    {
        if (RollChance(hitChance, thisCard))
        {
            PlayerStats player = thisCard.Ext_GetOwningPlayerStats();

            player.UpdateFreeCardsOffered(amount: offering, increase: true);
        }
    }
}