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
    fileName = "StrengthenCreatureCastedOn_Spell_Spell", 
    menuName = "Abilities/Spell/StrengthenCreatureCastedOn_Spell_Spell")]
public class StrengthenCreatureCastedOn_Spell_Spell : CastAbilitySO
{
    public int str;
        
    public override void ExecuteAbility(GameObject thisCard, AbilityEventData eventData)
    {
        CreatureStats creatureOnTile = eventData.Ext_GetCreatureStats_FromSpellCastEventData();

        if (creatureOnTile == null) return; // shouldn't tho
        
        creatureOnTile.UpdateCreatureStrength(amount: str, buff: true, applyMult: true);
    }
}