using System.Collections.Generic;
using AbilityEvents;
using CardScripts.Abilities;
using CardScripts.CardStatss;
using Extensions;
using CardScripts.Abilities.AbilityClasses;
using CardScripts.CardStats_Folder;
using UnityEngine;
using PlayerStuff;
using Tiles;

[CreateAssetMenu(
    fileName = "IncreaseBurnReturn_EachCardInYourHand_Creature",
    menuName = "Abilities/Creature/Money/IncreaseBurnReturn_EachCardInYourHand_Creature")]
public class IncreaseBurnReturn_EachCardInYourHand_Creature : ActiveAbilitySO
{
    [Tooltip("return * 1.5, for example")]
    [Range(0, 100)]
    public float mult;

    public override void ExecuteAbility(GameObject thisCard, AbilityEventData eventData)
    {
        List<GameObject> cardsInHand = thisCard.Ext_GetThisPlayerHand();
        
        if (cardsInHand.Count == 0) return;

        foreach (GameObject card in cardsInHand)
        {
            CardStats stats = card.GetComponent<CardStats>();

            int buff = (int)(stats.burnInHandReturn * mult) - stats.burnInHandReturn;
            
            stats.UpdateBurnReturn(amount: buff, increase: true, source: thisCard.transform);
        }
    }

    public override bool ValidateAbility(GameObject thisCard)
    {
        if (!base.ValidateAbility(thisCard))
        {
            return false; // base checks fail
        }
        
        List<GameObject> cardsInHand = thisCard.Ext_GetThisPlayerHand();

        if (cardsInHand.Count == 0)
        {
            FloatCustomText_FromValidationReject(thisCard, "No cards in hand");
            return false;
        }

        return true;
    }
}