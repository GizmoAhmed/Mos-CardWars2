using System.Collections.Generic;
using AbilityEvents;
using CardScripts.Abilities;
using CardScripts.CardStatss;
using Extensions;
using CardScripts.Abilities.AbilityClasses;
using CardScripts.CardStats_Folder;
using PlayerStuff;
using UnityEngine;

[CreateAssetMenu(
    fileName = "ReduceSoul_RandomCardInYourHand_Creature", 
    menuName = "Abilities/Creature/ReduceSoul_RandomCardInYourHand_Creature")]
public class ReduceSoul_RandomCardInYourHand_Creature : ActiveAbilitySO
{
    public int soulReduction;
        
    public override void ExecuteAbility(GameObject thisCard, AbilityEventData eventData)
    {
        // get hand
        PlayerCardTracker cardTracker = thisCard.Ext_GetOwningCardTracker();

        List<GameObject> hand = cardTracker.GetThisPlayerSoulCardsInHand();

        // pick random card, that uses magic

        CardStats randomPicked = hand.Ext_GetRandomFromList().GetComponent<CardStats>();
        
        randomPicked.UpdateSyncSoulToPlayer(-soulReduction);
        // AnimateAbilityExecute(thisCard);
        // AnimateAbilityExecute(randomPicked.gameObject);
    }

    public override bool ValidateAbility(GameObject thisCard)
    {
        if (!base.ValidateAbility(thisCard))
        {
            return false; // base checks fail
        }
        
        PlayerCardTracker cardTracker = thisCard.Ext_GetOwningCardTracker();
        
        List<GameObject> hand = cardTracker.GetThisPlayerSoulCardsInHand();

        if (hand.Count == 0)
        {
            FloatCustomText_FromValidationReject(thisCard, "No Soul Cards in hand");
            return false;
        }

        return true;
    }
}