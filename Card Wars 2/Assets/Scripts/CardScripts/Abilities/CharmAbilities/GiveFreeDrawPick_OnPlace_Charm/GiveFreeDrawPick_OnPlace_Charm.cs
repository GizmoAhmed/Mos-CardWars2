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
    fileName = "GiveFreeDrawPick_OnPlace_Charm", 
    menuName = "Abilities/Charm/GiveFreeDrawPick_OnPlace_Charm")]
public class GiveFreeDrawPick_OnPlace_Charm : PassiveAbilitySO
{
    public int picksGiven;
        
    public override void ExecuteAbility(GameObject thisCard, AbilityEventData eventData)
    {
        PlayerStats playerStats = thisCard.Ext_GetOwningPlayerStats();
            
        playerStats.UpdateFreeCardPicks(amount: picksGiven, increase: true);
    }

    public override void UndoExecution(GameObject thisCard, AbilityEventData eventData)
    {
        PlayerStats playerStats = thisCard.Ext_GetOwningPlayerStats();
            
        playerStats.UpdateFreeCardPicks(amount: picksGiven, increase: false);
    }
}