using System.Collections.Generic;
using CardScripts.CardData;
using Mirror;
using PlayerStuff;
using UnityEngine;

// ternary operator
// variable = (condition) ? expressionTrue :  expressionFalse;

namespace GameManagement
{
    public class GameManager : NetworkBehaviour
    {
        public TurnManager turnManager;

        public MasterDeck masterDeckDb;

        [SerializeField] private GameObject effectsLayer;
        
        [Header("Deck Mode")]
        [Tooltip("ON: players draw from the finite Debug Deck (cards are consumed). " +
                 "OFF: players draw from the full master pool and it never runs out.")]
        public bool debugMode = true;
        
        [Header("Panels")]
        [SerializeField] public GameObject gameEndPanel;

        [Header("Starting Player Stats")] 
        
        [Header("Magic")]
        public int maxMagic = 6;
        public int upgradeCost = 2;
        
        [Header("Money")]
        public int money = 20;
        
        [Header("Draws")]
        public int defaultFreeDrawsPerTurn = 1;
        
        public int defaultFreeDrawChoices = 1;
        public int defaultFreeDrawOffering = 3;
        
        public int defaultPaidDrawChoices = 1;
        public int defaultPaidDrawOffering = 3;
        
        [Header("Starting Hand")]
        public int startingHandSize = 6;
        
        [Header("Creature Guarantees")]
        [Min(0)] public int startingHandCreatureCount = 2;
        [Range(0, 100)] public int offerCreaturePercent = 25; // of cards offered in the draw modal

        // minimum amount of creatures in an offer
        public int MinCreaturesForOffer(int offered)
            => Mathf.CeilToInt(offered * offerCreaturePercent / 100f);

        /// <summary>How many of the offered cards will be creatures.</summary>
        public int CreaturesForOffer(int offered)
        {
            // todo dynamic to how many creatures a player has
            return Mathf.RoundToInt(offered * offerCreaturePercent / 100f);
        }
        
        
        [Header("Health & Drain")]
        public int health = 30;
        public int drain = 3;
        
        [Header("Rounds")]
        public int roundsToWin = 4;
        
        [Header("Connected Players")] public NetworkConnectionToClient Player1;
        public NetworkConnectionToClient Player2;

        private PlayerStats _stats1;
        private PlayerStats _stats2;

        [Header("Modals < SET IN EDITOR >")] public GameObject discardsBoardp1;
        public GameObject discardsBoardp2;
        public GameObject gmVisibleDrawModal;

        public List<NetworkConnectionToClient> playersConnections = new List<NetworkConnectionToClient>();

        [Server]
        public override void OnStartServer()
        {
            base.OnStartServer();
            turnManager = GetComponentInChildren<TurnManager>();
            turnManager.Init(this);

            masterDeckDb = GetComponentInChildren<MasterDeck>();

            if (masterDeckDb == null)
            {
                Debug.LogError("masterDeckDb is Null on gm server start");
            }

            if (discardsBoardp1 == null || discardsBoardp2 == null)
            {
                Debug.LogError("cardBoards were not set in editor and not found");
            }

            if (gmVisibleDrawModal == null)
            {
                Debug.LogError("gmVisibleDrawModal was not set in editor and therefore not found");
            }
        }

        /// <summary>
        /// Sets the 'Players' variables
        /// Initializes Tiles, player stats, turn manager, master deck, player deck collections, and effects layer
        /// </summary>
        [Server]
        public void FullLobby()
        {
            if (effectsLayer == null)
            {
                Debug.LogError($"effectsLayer is Null on {gameObject.name} server start. Make sure to set in inspector");
            }
            else
            {
                effectsLayer.SetActive(true);
            }

            if (gameEndPanel == null)
            {
                Debug.LogError($"GameEndPanel is Null on {gameObject.name} server start. Make sure to set in inspector");
            }
            else
            {
                gameEndPanel.SetActive(false);
            }

            int numberOfPlayers = NetworkServer.connections.Count;

            if (numberOfPlayers == 2) // Full lobby, let's roll
            {
                AssignPlayers();

                TileManager.Instance.MemoizeTiles();

                StartPlayerStats();

                turnManager.StartGame();

                masterDeckDb.InitMasterDeck();

                Player p1 = Player1.identity.GetComponent<Player>();
                Player p2 = Player2.identity.GetComponent<Player>();

                p1.playerSide = 0;
                p2.playerSide = 1;

                // passes master deck to player deck collections
                // either debug or master, depending on whether debug mode is toggled or not
                p1.deckCollection.InitializeDeck(masterDeckDb.GetStartingDeck());
                p2.deckCollection.InitializeDeck(masterDeckDb.GetStartingDeck());
                
                p1.deckCollection.DrawStartingHand(startingHandSize, startingHandCreatureCount);
                p2.deckCollection.DrawStartingHand(startingHandSize, startingHandCreatureCount);
            }
        }

        /// <summary>
        /// set players so server can recognize them
        /// </summary>
        [Server]
        private void AssignPlayers()
        {
            foreach (var conn in NetworkServer.connections.Values)
            {
                if (Player1 is null)
                {
                    Player1 = conn;
                    turnManager.DisablePlayer(Player1, false); // disable upon arrival
                }
                else
                {
                    Player2 = conn;
                    turnManager.DisablePlayer(Player2, false); // disable upon arrival
                }

                playersConnections.Add(conn);
            }
        }

        [Server]
        private void StartPlayerStats()
        {
            _stats1 = Player1.identity.GetComponent<PlayerStats>();
            _stats2 = Player2.identity.GetComponent<PlayerStats>();

            _stats1.currentSoul = _stats1.maxSoul = maxMagic;
            _stats2.currentSoul = _stats2.maxSoul = maxMagic;

            _stats1.shards = money;
            _stats2.shards = money;

            _stats1.health = health;
            _stats2.health = health;

            _stats1.drain = drain;
            _stats2.drain = drain;

            _stats1.startingDrain = drain;
            _stats2.startingDrain = drain;

            _stats1.upgradeCost = upgradeCost;
            _stats2.upgradeCost = upgradeCost;

            _stats1.freeDrawsLeft = defaultFreeDrawsPerTurn;
            _stats2.freeDrawsLeft = defaultFreeDrawsPerTurn;
            
            _stats1.freeDrawsPerTurn = defaultFreeDrawsPerTurn;
            _stats2.freeDrawsPerTurn = defaultFreeDrawsPerTurn;

            _stats1.freeCardPicks = defaultFreeDrawChoices;
            _stats2.freeCardPicks = defaultFreeDrawChoices;

            _stats1.freeCardsOffered = defaultFreeDrawOffering;
            _stats2.freeCardsOffered = defaultFreeDrawOffering;

            if (_stats1.playerTotalScore == 0 || _stats2.playerTotalScore == 0)
                Debug.LogWarning(
                    $"Player {gameObject.name} has default score set to 0 in editor. GameManger can't update UI from here");

            _stats1.playerTotalScore = 0;
            _stats2.playerTotalScore = 0;

            _stats1.roundsWon = 0;
            _stats2.roundsWon = 0;

            _stats1.roundsRequired = roundsToWin;
            _stats2.roundsRequired = roundsToWin;
        }

        public void RoundWin(PlayerStats winningPlayer)
        {
            Debug.Log($"...Player {winningPlayer.netId} won this round");

            winningPlayer.roundsWon++;

            // Purge();

            // reset health
            /*_stats1.health = health + 10; // +10 for now since we aren't purging
            _stats2.health = health + 10;*/
        }

        [ContextMenu("Game Win")]
        [Server]
        public void GameWin(NetworkConnectionToClient winner)
        {
            Debug.Log($"Player {winner.connectionId} has won the whole game !!!");

            NetworkConnectionToClient loser = (winner == Player1) ? Player2 : Player1;

            // each player's own machine shows its own result
            Target_ShowGameEnd(winner, didWin: true);
            Target_ShowGameEnd(loser, didWin: false);

            turnManager.DisablePlayer(Player1, false);
            turnManager.DisablePlayer(Player2, false);
        }

        [TargetRpc]
        private void Target_ShowGameEnd(NetworkConnectionToClient target, bool didWin)
        {
            gameEndPanel.SetActive(true);
            
            GameObject winText = gameEndPanel.transform.Find("WinText").gameObject;
            GameObject loseText = gameEndPanel.transform.Find("LoseText").gameObject;
            
            winText.SetActive(didWin);
            loseText.SetActive(!didWin);
        }

        /*private void Purge()
        {
            Debug.Log($"Purging creatures and buildings");

            // todo find object of type, run discard on each
        }*/

        /*[ContextMenu("Increase Player 1 Choice")]
        public void IncreasePlayer1Choice()
        {
            _stats1.freeCardsChosen += 1;
        }

        [ContextMenu("Increase Player 1 Offer")]
        public void IncreasePlayer1Offer()
        {
            _stats1.freeCardsOffered += 1;
        }

        [ContextMenu("Increase Player 2 Choice")]
        public void IncreasePlayer2Choice()
        {
            _stats2.freeCardsChosen += 1;
        }

        [ContextMenu("Increase Player 2 Offer")]
        public void IncreasePlayer2Offer()
        {
            _stats2.freeCardsOffered += 1;
        }

        [ContextMenu("Increase Player 1 draws left")]
        public void IncreasePlayer1DrawsLeft()
        {
            _stats1.freeDrawsLeft += 1;
        }

        [ContextMenu("Increase Player 2 draws left")]
        public void IncreasePlayer2DrawsLeft()
        {
            _stats2.freeDrawsLeft += 1;
        }*/
    }
}