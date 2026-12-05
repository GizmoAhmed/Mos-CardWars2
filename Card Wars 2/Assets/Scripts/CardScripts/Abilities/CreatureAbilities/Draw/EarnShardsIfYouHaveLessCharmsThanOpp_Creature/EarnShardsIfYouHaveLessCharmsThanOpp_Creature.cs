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
    fileName = "EarnShardsIfYouHaveLessCharmsThanOpp_Creature", 
    menuName = "Abilities/Creature/EarnShardsIfYouHaveLessCharmsThanOpp_Creature")]
public class EarnShardsIfYouHaveLessCharmsThanOpp_Creature : ActiveAbilitySO
{
    public int shardsEarned;
        
    public override void ExecuteAbility(GameObject thisCard, AbilityEventData eventData)
    {
        int yourCharmCount = thisCard.Ext_GetAllActiveCharmsForThisPlayer().Count;
        int oppCharmCount = thisCard.Ext_GetAllOppActiveCharms().Count;

        if (yourCharmCount < oppCharmCount)
        {
            PlayerStats player = thisCard.Ext_GetOwningPlayerStats();
            player.UpdateShards(amount: shardsEarned, earn: true);
        }
    } 

    public override bool ValidateAbility(GameObject thisCard)
    {
        if (!base.ValidateAbility(thisCard))
        {
            return false; // base checks fail
        }
        
        int yourCharmCount = thisCard.Ext_GetAllActiveCharmsForThisPlayer().Count;
        int oppCharmCount = thisCard.Ext_GetAllOppActiveCharms().Count;

        if (yourCharmCount >= oppCharmCount)
        {
            FloatCustomText_FromValidationReject(thisCard, "Need less charms than opponent");
            return false;
        }

        return true;
    }
}