using AbilityEvents;
using CardScripts.Abilities;
using CardScripts.CardStatss;
using Extensions;
using CardScripts.Abilities.AbilityClasses;
using UnityEngine;
using PlayerStuff;
using Tiles;
using System.Collections.Generic;
using System.Linq;
using CardScripts.CardStats_Folder;

[CreateAssetMenu(
    fileName = "GetTempOffering_IfThisLowestDefCreature_Creature",
    menuName = "Abilities/Creature/GetTempOffering_IfThisLowestDefCreature_Creature")]
public class GetTempOffering_IfThisLowestDefCreature_Creature : ActiveAbilitySO
{
    public int tempOffering;

    public override void ExecuteAbility(GameObject thisCard, AbilityEventData eventData)
    {
        CreatureStats thisCreature = thisCard.GetComponent<CreatureStats>();

        // every other creature on the field, yours and your opponent's
        List<CreatureStats> others = thisCard.Ext_GetAllActiveCreaturesForThisPlayer()
            .Concat(thisCard.Ext_GetAllOpponentsActiveCreatures() ?? Enumerable.Empty<CreatureStats>())
            .Where(creature => creature != thisCreature)
            .ToList();

        if (others.Count == 0) return; // this is the only creature on the field

        bool hasLowestDefense = others.All(other => thisCreature.defense < other.defense);

        if (!hasLowestDefense) return;

        // ... ability effect
        PlayerStats playerStats = thisCard.Ext_GetOwningPlayerStats();
        playerStats.UpdateFreeCardsOffered(amount: tempOffering, increase: true);

        PlayerCardTracker thisCardTracker = thisCard.Ext_GetOwningCardTracker();
        thisCardTracker.tempFreeOffering_ResetOnSwapPhase +=
            tempOffering; // update this so it uses it to reset the actual player stat later
    }

    public override bool ValidateAbility(GameObject thisCard)
    {
        if (!base.ValidateAbility(thisCard))
        {
            return false; // base checks fail
        }

        CreatureStats thisCreature = thisCard.GetComponent<CreatureStats>();

        // every other creature on the field, yours and your opponent's
        List<CreatureStats> others = thisCard.Ext_GetAllActiveCreaturesForThisPlayer()
            .Concat(thisCard.Ext_GetAllOpponentsActiveCreatures() ?? Enumerable.Empty<CreatureStats>())
            .Where(creature => creature != thisCreature)
            .ToList();

        if (others.Count == 0)
        {
            FloatCustomText_FromValidationReject(thisCard, "No other creatures");
            return false; // this is the only creature on the field
        }

        bool hasLowestDefense = others.All(other => thisCreature.defense < other.defense);

        if (!hasLowestDefense)
        {
            FloatCustomText_FromValidationReject(thisCard, "This creature does not have the lowest defense");
            return false;
        }

        return true;
    }
}