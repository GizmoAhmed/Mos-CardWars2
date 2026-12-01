using Buttons;
using Mirror;
using Modal;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlayerStuff
{
    [RequireComponent(typeof(PlayerStats))]
    [RequireComponent(typeof(PlayerAnimator))]
    public class PlayerUI : NetworkBehaviour
    {
        [Header("Magic")] private GameObject _magic1;
        private GameObject _magic2;
        private readonly Color _soulGreen = new Color32(87, 169, 108, 255); // 0-255 constructor

        [Header("Money")] private GameObject _money1;
        private GameObject _money2;

        [Header("Draws")] private GameObject _drawsLeft;
        private GameObject _drawModalUI;

        [Header("Score")] private GameObject _score1;
        private GameObject _score2;

        [Header("Health")] private GameObject _health1;
        private GameObject _health2;
        private GameObject _drain1;
        private GameObject _drain2;

        [Header("Rounds")] private GameObject _rounds1;
        private GameObject _rounds2;
        public GameObject winDotSprite;

        [Header("Upgrade Cost")] private GameObject _costText;

        private PlayerStats _stats;
        private PlayerAnimator _playerAnimator;
        
        private const string FREE_DRAWS_PREFIX = "FREE DRAWS: ";
        private const string CAN_CHOOSE_FROM_FILL_IN = "CAN CHOOSE X FROM Y CARDS";
        
        [Header("This Player's Draw Stats UI")]
        private TextMeshProUGUI _yourFreeDrawsObj;
        private TextMeshProUGUI _canChooseFromObj;

        [Header("Opponent Draw Stats UI")] 
        private GameObject _oppsFreeDrawsUIObj;
        private GameObject _oppsChoicesTextObj;
        private GameObject _oppsOfferingsTextObj;
        private GameObject _oppUpgradeCostTextObj;

        public void Init(PlayerStats s)
        {
            _stats = s;
            _playerAnimator = GetComponent<PlayerAnimator>();
            FindAllUI();
        }

        private GameObject SafeFind(string objectName)
        {
            var obj = GameObject.Find(objectName);
            if (obj == null)
                Debug.LogWarning($"UI elementSprite '{objectName}' not found!");
            return obj;
        }

        // todo remove this function, and instead do this:
        // 
        // Creature a game references script on both 'ThisPlayer(1)' and 'ThatPlayer(2)'
        // that holds all of these that you can set in the scene
        private void FindAllUI()
        {
            _magic1 = SafeFind("Magic1");
            _magic2 = SafeFind("Magic2");
            _money1 = SafeFind("Money1");
            _money2 = SafeFind("Money2");
            _health1 = SafeFind("Health1");
            _health2 = SafeFind("Health2");
            _score1 = SafeFind("Score1");
            _score2 = SafeFind("Score2");
            _drawsLeft = GameObject.FindGameObjectWithTag("DrawsLeft");
            _rounds1 = SafeFind("Rounds1");
            _rounds2 = SafeFind("Rounds2");
            _costText = SafeFind("CostText");
            _drain1 = SafeFind("Drain1");
            _drain2 = SafeFind("Drain2");
            
            // this players draw ui
            _yourFreeDrawsObj = SafeFind("Your_FreeDraws").GetComponent<TextMeshProUGUI>();
            _canChooseFromObj = SafeFind("You_CanChooseFrom").GetComponent<TextMeshProUGUI>();

            // opponents ui
            _oppsFreeDrawsUIObj = SafeFind("_FreeDraws");
            _oppsOfferingsTextObj = SafeFind("Y_Offerings");
            _oppsChoicesTextObj = SafeFind("X_Choices");
            _oppUpgradeCostTextObj = SafeFind("OppUpgradeCost");

            _drawModalUI = FindObjectOfType<DrawButton>().drawModalObj;

            if (_drawModalUI == null)
            {
                Debug.LogError("_drawModalUI is null");
            }
        }

        public void PlayerSoulUseUIUpdate(int oldMagic, int newMagic, bool updatingCurrentSoul, bool goingUnder = false)
        {
            // soulUse 1 or 2
            TextMeshProUGUI magicText =
                (isOwned) ? _magic1.GetComponent<TextMeshProUGUI>() : _magic2.GetComponent<TextMeshProUGUI>();

            if (magicText == null)
            {
                Debug.LogError($"UI elementSprite '{magicText}' not found!");
                return;
            }

            if (_stats == null)
            {
                Debug.LogError("Stats component not found on this UI component!");
                return;
            }

            magicText.text = (updatingCurrentSoul) ? newMagic + " / " + _stats.maxSoul : _stats.currentSoul + " / " + newMagic;

            if (_stats.currentSoul < 0) // oversouled
            {
                magicText.color = Color.red;
            }
            else
            {
                magicText.color = _soulGreen;
            }

            _playerAnimator.PopTextAnimate(magicText.gameObject.transform);
            
            if (!updatingCurrentSoul) // updating max soul
            {
                _playerAnimator.FloatPlayerStatText(
                    GetSign(newMagic, oldMagic) + (newMagic - oldMagic), 
                    _soulGreen, 
                    magicText.gameObject.transform);
            }
        }

        public void MoneyUIUpdate(int oldMoney, int newMoney)
        {
            TextMeshProUGUI moneyText =
                (isOwned) ? _money1.GetComponent<TextMeshProUGUI>() : _money2.GetComponent<TextMeshProUGUI>();

            moneyText.text = newMoney.ToString();

            _playerAnimator.PopTextAnimate(moneyText.gameObject.transform);
            
            _playerAnimator.FloatPlayerStatText(
                GetSign(newMoney, oldMoney) + (newMoney - oldMoney), 
                Color.yellow, 
                moneyText.gameObject.transform);
        }

        private string GetSign(int x, int y) // x - y
        {
            if (x - y > 0)
            {
                return "+";
            }

            // =
            return "";
        }

        public void FreeDrawsUpdate(int draws)
        {
            if (!isOwned) // opponent 
            {
                _oppsFreeDrawsUIObj.GetComponent<TextMeshProUGUI>().text = FREE_DRAWS_PREFIX.ToUpper() + draws;
            }
            else // you
            {
                if (_drawModalUI == null)
                {
                    Debug.LogError("_drawModalUI is null for some reason");
                    return;
                }

                _drawModalUI.GetComponent<DrawModal>().SetFreeDrawsLeft(draws);
                
                _yourFreeDrawsObj.text = FREE_DRAWS_PREFIX.ToUpper() + draws;
            }
        }

        public void FreeChoiceUIUpdate(int choice)
        {
            if (!isOwned) // opponent
            {
                _oppsChoicesTextObj.GetComponent<TextMeshProUGUI>().text = choice.ToString();
            }
            else
            {
                if (_drawModalUI == null)
                {
                    Debug.LogError("_drawModalUI is null for some reason");
                    return;
                }

                _drawModalUI.GetComponent<DrawModal>().SetFreeChoice(choice);
                
                _canChooseFromObj.text = CAN_CHOOSE_FROM_FILL_IN.Replace("X", choice.ToString()).Replace("Y", _stats.freeCardsOffered.ToString());
            }
        }

        public void FreeOfferUIUpdate(int offer)
        {
            if (!isOwned) // opponent
            {
                _oppsOfferingsTextObj.GetComponent<TextMeshProUGUI>().text = offer.ToString();
            }
            else
            {
                if (_drawModalUI == null)
                {
                    Debug.LogError("_drawModalUI is null for some reason");
                    return;
                }

                _drawModalUI.GetComponent<DrawModal>().SetFreeOffer(offer);
                
                _canChooseFromObj.text = CAN_CHOOSE_FROM_FILL_IN.Replace("X", _stats.freeCardPicks.ToString()).Replace("Y", offer.ToString());
            }
        }

        public void PlayerScoreUIUpdate(int newScore)
        {
            TextMeshProUGUI scoreText =
                (isOwned) ? _score1.GetComponent<TextMeshProUGUI>() : _score2.GetComponent<TextMeshProUGUI>();

            scoreText.text = newScore.ToString();
        }

        public void HealthUIUpdate(int oldHealth, int newHealth)
        {
            TextMeshProUGUI healthText =
                (isOwned) ? _health1.GetComponent<TextMeshProUGUI>() : _health2.GetComponent<TextMeshProUGUI>();

            healthText.text = newHealth.ToString();
            
            _playerAnimator.PopTextAnimate(healthText.gameObject.transform);
            
            _playerAnimator.FloatPlayerStatText(
                GetSign(newHealth, oldHealth) + (newHealth - oldHealth), 
                Color.magenta, 
                healthText.gameObject.transform);
        }

        public void DrainUIUpdate(int oldDrain, int newDrain)
        {
            TextMeshProUGUI drainText =
                (isOwned) ? _drain1.GetComponent<TextMeshProUGUI>() : _drain2.GetComponent<TextMeshProUGUI>();

            drainText.text = newDrain.ToString();
            
            _playerAnimator.PopTextAnimate(drainText.gameObject.transform);
            
            _playerAnimator.FloatPlayerStatText(
                GetSign(newDrain, oldDrain) + (newDrain - oldDrain), 
                Color.magenta, 
                drainText.gameObject.transform);
        }

        public void RoundsUIUpdate(int newRounds)
        {
            GameObject roundsParent = (isOwned) ? _rounds1 : _rounds2;

            for (int i = 0; i < roundsParent.transform.childCount; i++)
            {
                Transform child = roundsParent.transform.GetChild(i);
                Image bubbleImage = child.GetComponent<Image>();

                if (bubbleImage != null)
                {
                    if (i < newRounds)
                    {
                        bubbleImage.color = Color.green;
                    }
                    else
                    {
                        bubbleImage.color = Color.white;
                    }
                }
            }
        }

        public void UpgradeUIUpdate(int cost)
        {
            if (!isOwned) // opponent
            {
                _oppUpgradeCostTextObj.GetComponent<TextMeshProUGUI>().text = cost.ToString();
            }
            else // you
            {
                TextMeshProUGUI c = _costText.GetComponent<TextMeshProUGUI>();

                c.text = cost.ToString();
            }
        }

        public void PopulateWinDots(int numberOfRoundsToWin)
        {
            if (winDotSprite == null)
            {
                Debug.LogError("Win sprite object not set on player UI");
                return;
            }

            for (int i = 0; i < numberOfRoundsToWin; i++)
            {
                if (isOwned)
                {
                    Instantiate(winDotSprite, _rounds1.transform);
                }
                else
                {
                    Instantiate(winDotSprite, _rounds2.transform);
                }
            }
        }
    }
}