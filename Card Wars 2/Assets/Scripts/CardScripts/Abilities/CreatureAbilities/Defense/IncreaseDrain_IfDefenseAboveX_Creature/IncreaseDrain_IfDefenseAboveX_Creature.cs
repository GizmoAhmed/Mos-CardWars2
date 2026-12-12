using AbilityEvents;
using CardScripts.Abilities;
using CardScripts.CardStatss;
using Extensions;
using CardScripts.Abilities.AbilityClasses;
using PlayerStuff;
using UnityEngine;

[CreateAssetMenu(
    fileName = "IncreaseDrain_IfDefenseAboveX_Creature", 
    menuName = "Abilities/Creature/Defense/IncreaseDrain_IfDefenseAboveX_Creature")]
public class IncreaseDrain_IfDefenseAboveX_Creature : ActiveAbilitySO
{
    public int defenseThreshold;
    public int drainIncrease;
        
    public override void ExecuteAbility(GameObject thisCard, AbilityEventData eventData)
    {
        CreatureStats creature = thisCard.GetComponent<CreatureStats>();
        
        int def = creature.defense;

        // didn't meet threshold
        if (def <= defenseThreshold) return;

        PlayerStats player = thisCard.Ext_GetOwningPlayerStats();
        
        player.UpdateDrain(amount: drainIncrease, increase: true);
    }
    
    public override bool ValidateAbility(GameObject thisCard)
    {
        if (!base.ValidateAbility(thisCard))
        {
            return false; // base checks fail
        }
        
        CreatureStats creature = thisCard.GetComponent<CreatureStats>();
        
        int def = creature.defense;

        // didn't meet threshold
        if (def <= defenseThreshold)
        {
            FloatCustomText_FromValidationReject(thisCard, "Total defense not enough");
            return false;
        }

        return true;
    }
}