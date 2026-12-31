using System;
using CardScripts.CardData;
using CardScripts.CardDisplays;
using Mirror;
using UnityEngine;

namespace CardScripts.CardStats_Folder
{
    public class SpellStats : CardStats
    {
        private SpellDisplay _spellDisplay;

        [Header("Consumable Specific Stats")] [SyncVar(hook = nameof(Hook_UpdateUsesUI))]
        public int uses;

        protected override void Awake()
        {
            base.Awake();

            _spellDisplay = Display as SpellDisplay;

            if (_spellDisplay == null)
            {
                Debug.LogError($"Spell Stats on {gameObject.name} has no spell display");
            }
        }

        public override void SetStats_FromData()
        {
            base.SetStats_FromData();

            SpellDataSO data = cardData as SpellDataSO;

            if (data != null)
            {
                if (data.uses <= 0)
                {
                    Debug.LogError($"Spell data on {gameObject.name} has <color=red>uses set to 0</color>");
                }

                uses = data.uses;
            }
            else
            {
                Debug.LogError($"{gameObject.name}: card data was null when retrieved here");
            }
        }

        public override void SetAndApplyCardData(CardDataSO data, bool serverCall)
        {
            base.SetAndApplyCardData(data, serverCall);

            if (!serverCall)
            {
                _spellDisplay.UpdateUIUses(uses);
            }
        }

        [Server]
        public void UpdateConsumableUses(
            int amount, 
            bool increase, 
            Transform source = null, 
            bool floatText = true)
        {
            if (increase)
            {
                uses += amount;
            }
            else
            {
                uses -= amount;
                uses = Math.Max(0, uses); // keep above
            }

            if (uses == 0)  // spent up
            {
                // turn off burn
                cardBurnBlockers += 1;
            }
            else            // still uses left
            {
                // turn on burn
                // cardBurnBlockers -= 1;
            }
            
            RpcPopTextAnimate(AnimTarget.Uses, true); // pop soul text 

            // having float text on spell cast is jarring, but I still want text to float when spells uses are effected while in hand
            // so the decrement call for spell uses will have this as false so we can have both
            if (floatText)
            {
               CallAnim_ToFloatStatText(amount, increase,Color.black); 
            }
            
            if (source != null) // source was passed, use it to draw line
            {
                RpcDrawLineToTarget(from: source);
            }
        }

        /// <summary>
        /// called from server when the uses variable changes, then runs this on both clients
        /// </summary>
        /// <returns></returns>
        public void Hook_UpdateUsesUI(int old, int updated)
        {
            _spellDisplay.UpdateUIUses(updated);
        }

        [Server] // server allows hook to cascade onto client ui
        public void Server_UseSpell_DecrementUses()
        {
            UpdateConsumableUses(1, false, floatText: false);
        }
    }
}