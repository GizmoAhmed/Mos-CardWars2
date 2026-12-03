using AbilityEvents;
using CardScripts.Abilities;
using CardScripts.CardStatss;
using Extensions;
using CardScripts.Abilities.AbilityClasses;
using UnityEngine;
using PlayerStuff;
using Tiles;

[CreateAssetMenu(
    fileName = "UpgradeMagicIfWeak_Creature",
    menuName = "Abilities/Creature/Strength/UpgradeMagicIfWeak_Creature")]
public class UpgradeMagicIfWeak_Creature : ActiveAbilitySO
{
    public int upgradeAmount;
    public int weaknessThreshold;

    public override void ExecuteAbility(GameObject thisCard, AbilityEventData eventData)
    {
        CreatureStats stats = thisCard.GetComponent<CreatureStats>();

        if (stats.strength >= weaknessThreshold) // nope, to strong
        {
            return;
        }

        PlayerStats player = thisCard.Ext_GetOwningPlayerStats();

        player.UpdatePlayerMaxSoul_ViaUpgrade(increase: true, amount: upgradeAmount); 
    }

    [Header("Rejection Message")]
    [SerializeField] [TextArea] private string rejectMessage;
    
    public override bool ValidateAbility(GameObject thisCard)
    {
        if (!base.ValidateAbility(thisCard))
        {
            return false; // base checks fail
        }
        
        CreatureStats stats = thisCard.GetComponent<CreatureStats>();

        if (stats.strength >= weaknessThreshold) // nope, to strong
        {
            FloatCustomText_FromValidationReject(thisCard, rejectMessage);
            return false;
        }

        return true;
    }
}