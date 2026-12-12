using System.Collections.Generic;
using AbilityEvents;
using CardScripts.Abilities;
using CardScripts.CardStats_Folder;
using CardScripts.CardStatss;
using Extensions;
using PlayerStuff;
using UnityEngine;

[CreateAssetMenu(
    fileName = "DoubleSoulUse_OnRandomOppCard_Creature", 
    menuName = "Abilities/Creature/Soul/DoubleSoulUse_OnRandomOppCard_Creature")]
public class DoubleSoulUse_OnRandomOppCard_Creature : ActiveAbilitySO
{
    public int soulMult;
        
    public override void ExecuteAbility(GameObject thisCard, AbilityEventData eventData)
    {
        PlayerCardTracker oppCardTracker = thisCard.Ext_GetOpponentCardTracker();

        List<CardStats> oppsActiveCards = oppCardTracker.Server_GetThisPlayerAllActiveFieldCards();

        if (oppsActiveCards == null || oppsActiveCards.Count == 0)
        {
            return;
        }

        CardStats randomPicked = oppsActiveCards.Ext_GetRandomFromList();
        
        randomPicked.UpdateSyncSoulToPlayer(randomPicked.soulUse * soulMult, source: thisCard.transform); // double
    }
    
    public override bool ValidateAbility(GameObject thisCard)
    {
        if (!base.ValidateAbility(thisCard))
        {
            return false; // base checks fail
        }
        
        PlayerCardTracker oppCardTracker = thisCard.Ext_GetOpponentCardTracker();

        List<CardStats> oppsActiveCards = oppCardTracker.Server_GetThisPlayerAllActiveFieldCards();

        if (oppsActiveCards == null || oppsActiveCards.Count == 0)
        {
            FloatCustomText_FromValidationReject(thisCard, "No cards with soul on opponent side");
            return false;
        }
        
        return true;
    }
}