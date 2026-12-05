using AbilityEvents;
using CardScripts.Abilities;
using CardScripts.CardStatss;
using Extensions;
using CardScripts.Abilities.AbilityClasses;
using UnityEngine;
using PlayerStuff;
using Tiles;
using System.Collections.Generic;
using CardScripts.CardData;
using CardScripts.CardStats_Folder;
using GameManagement;

[CreateAssetMenu(
    fileName = "IfXFieldCardsBurnedThisTurn_DrawStrSpell_Creature", 
    menuName = "Abilities/Creature/Money/IfXFieldCardsBurnedThisTurn_DrawStrSpell_Creature")]
public class IfXFieldCardsBurnedThisTurn_DrawStrSpell_Creature : ActiveAbilitySO
{
    public int minCardsBurned;

    public SpellDataSO strSpell;
        
    public override void ExecuteAbility(GameObject thisCard, AbilityEventData eventData)
    {
        PlayerCardTracker tracker = thisCard.Ext_GetOwningCardTracker();

        if (tracker.fieldBurnsThisTurn >= minCardsBurned)
        {
            MasterDeck masterDeck = FindObjectOfType<MasterDeck>();
            
            // to draw card, give card id and owning player
            masterDeck.CreateThenSpawnCard(strSpell.cardID, thisCard.Ext_GetOwningPlayerStats());
        }
    } 

    public override bool ValidateAbility(GameObject thisCard)
    {
        if (!base.ValidateAbility(thisCard))
        {
            return false; // base checks fail
        }
        
        PlayerCardTracker tracker = thisCard.Ext_GetOwningCardTracker();

        if (tracker.fieldBurnsThisTurn < minCardsBurned)
        {
            FloatCustomText_FromValidationReject(thisCard, $"You need to burn {minCardsBurned} cards from the field");
            return false;
        }

        return true;
    }
}