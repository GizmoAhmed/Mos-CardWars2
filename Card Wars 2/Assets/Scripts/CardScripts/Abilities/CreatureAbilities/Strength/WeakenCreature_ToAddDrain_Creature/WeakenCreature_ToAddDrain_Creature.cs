using AbilityEvents;
using CardScripts.CardMovements;
using CardScripts.CardStatss;
using PlayerStuff;
using UnityEngine;

namespace CardScripts.Abilities.CreatureAbilities.Strength.WeakenCreature_ToAddDrain_Creature
{
    [CreateAssetMenu(fileName = "WeakenCreature_ToAddDrain_Creature",
        menuName = "Abilities/Creature/Strength/WeakenCreature_ToAddDrain_Creature")]
    public class WeakenCreature_ToAddDrain_Creature : ActiveAbilitySO
    {
        public int strLossForOneDrain;

        public override void ExecuteAbility(GameObject thisCard, AbilityEventData eventData)
        {
            CreatureStats creatureStats = thisCard.GetComponent<CreatureStats>();

            if (creatureStats.strength < strLossForOneDrain) return;

            int str = creatureStats.strength;
            int drainGain = str / strLossForOneDrain;
            
            PlayerStats player = thisCard.GetComponent<CreatureMovement>().thisCardOwnerPlayerStats;
            player.UpdateDrain(amount: drainGain, increase: true);

            creatureStats.UpdateCreatureStrength(creatureStats.strength, false);
        }

        public override bool ValidateAbility(GameObject thisCard)
        {
            if (!base.ValidateAbility(thisCard)) 
            { 
                return false; // base checks fail
            }
            // if base checks pass, continue ↓

            if (thisCard.GetComponent<CreatureStats>().strength < strLossForOneDrain)
            {
                FloatCustomText_FromValidationReject(thisCard, $"Need at least {strLossForOneDrain} strength to use");
                return false;
            }

            return true;
        }
    }
}