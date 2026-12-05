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
using Unity.VisualScripting;

[CreateAssetMenu(
    fileName = "IncreaseLuckOfCardsOnAdjTile_Creature", 
    menuName = "Abilities/Creature/IncreaseLuckOfCardsOnAdjTile_Creature")]
public class IncreaseLuckOfCardsOnAdjTile_Creature : ActiveAbilitySO
{
    public int luckBuff;
    public AdjacentSide Side;
        
    public override void ExecuteAbility(GameObject thisCard, AbilityEventData eventData)
    {
        MiddleTile adj = GetTileToSide(thisCard, Side);

        if (adj.IsEmptyTile)
        {
            return;
        }

        if (adj.HasCreature)
        {
            CreatureStats creature = adj.logicalCreature.GetComponent<CreatureStats>();
            creature.UpdateBonusLuck(amount: luckBuff, buff: true, source: thisCard.transform);
        }

        if (adj.HasBuilding)
        {
            CardStats building = adj.logicalBuilding.GetComponent<CardStats>();
            building.UpdateBonusLuck(amount: luckBuff, buff: true, source: thisCard.transform);
        }
    } 

    public override bool ValidateAbility(GameObject thisCard)
    {
        if (!base.ValidateAbility(thisCard))
        {
            return false; // base checks fail
        }
        
        MiddleTile adj = GetTileToSide(thisCard, Side);

        if (adj.IsEmptyTile)
        {
            FloatCustomText_FromValidationReject(thisCard, $"Tile to the {Side} is empty");
            return false;
        }

        return true;
    }
}