using System.Collections;
using System.Collections.Generic;
using GameManagement;
using Mirror;
using PlayerStuff;
using TMPro;
using UnityEngine;
using AbilityEvents;


public class TurnManager : NetworkBehaviour
{
    public GameManager gameManager;

    private PlayerStats _player0Stats;
    private PlayerStats _player1Stats;

    [SyncVar(hook = nameof(OnTurnChanged))]
    public int currentTurn = -1;
    
    [Tooltip("Turns (both players act) before the opening player switches")]
    [Min(1), SerializeField] private int turnsBeforeSwitch = 3;

    private int _firstActor;     // 0 or 1: who opens each turn in the current block
    private int _turnsInBlock;   // turns completed in the current block
    
    [SyncVar] private int _readyHit = 0;

    public GameObject turnObj;

    private TextMeshProUGUI turnUI;

    [Tooltip("True (P0 goes first)\nFalse (P1 goes first)")]
    public bool whoFirst;
    
    [SerializeField] private TextMeshProUGUI nextUpUI;

    public void Init(GameManager gm)
    {
        gameManager = gm;

        turnUI = turnObj.GetComponent<TextMeshProUGUI>();

        currentTurn = _readyHit = 0;

        if (turnUI == null) Debug.LogError($"Make sure to set turnUI in inspector on {gameObject.name}");
    }

    private void OnTurnChanged(int oldValue, int newValue)
    {
        if (turnUI == null && turnObj != null)
            turnUI = turnObj.GetComponent<TextMeshProUGUI>();

        if (turnUI != null)
            turnUI.text = "TURN: " + newValue;
    }
    
    /// <summary>
    /// True for enable, false for disable
    /// </summary>
    /// <param name="net"></param>
    /// <param name="enable"></param>
    [Server]
    public void DisablePlayer(NetworkConnectionToClient net, bool enable)
    {
        if (net == null)
        {
            Debug.LogError($"Network connect to Client({net.connectionId}) is null right here");
        }

        net.identity.GetComponent<Player>().Server_ToggleTurn(enable);
        net.identity.GetComponent<Player>().TargetRpc_ToggleButtons(enable);
    }

    /// <summary>
    /// Starts one player and disables the other
    /// Starts turn counter at 1
    /// Sets PlayerStats
    /// </summary>
    [Server]
    public void StartGame()
    {
        _firstActor = whoFirst ? 0 : 1;
        _turnsInBlock = 0;

        currentTurn = 1;
        turnUI.text = "TURN: " + currentTurn;

        _player0Stats = gameManager.Player1.identity.GetComponent<PlayerStats>();
        _player1Stats = gameManager.Player2.identity.GetComponent<PlayerStats>();

        OpenTurn();
    }
    
    [Server]
    private void OpenTurn()
    {
        GlobalBroadcastTurnStart();

        DisablePlayer(gameManager.Player1, _firstActor == 0);
        DisablePlayer(gameManager.Player2, _firstActor == 1);
        
        UpdateTurnsLeft();
    }

    [Server]
    private void UpdateTurnsLeft()
    {
        // includes the turn in progress: 3, 2, 1 across a 3-turn block
        Rpc_UpdateTurnsLeft(turnsBeforeSwitch - _turnsInBlock);
    }

    [ClientRpc]
    private void Rpc_UpdateTurnsLeft(int turnsLeft)
    {
        nextUpUI.text = turnsLeft == 1 ? "FINAL TURN" : $"CHECKING SCORE IN: {turnsLeft}";
    }

    public void PlayerReady(NetworkConnectionToClient net)
    {
        int currentIndex = net.connectionId; // 0 or 1
        int otherIndex = (currentIndex == 0) ? 1 : 0;

        if (_readyHit == 0) // first player to hit ready
        {
            _readyHit = 1;

            // disable current player, enable the other
            DisablePlayer(gameManager.playersConnections[currentIndex], false);
            DisablePlayer(gameManager.playersConnections[otherIndex], true);
        }
        else // both players went, swap phase
        {
            EndTurn();
            _readyHit = 0;
        }
    }
    
    /// <summary>
    /// Swap Phase happens when both players hit ready.
    /// It is essentially the end of a single 'exchange'
    ///
    /// Health is drained and score is checked for winners
    /// </summary>
    [Server]
    private void EndTurn()
    {
        // disable both players
        /*DisablePlayer(gameManager.Player1, false);
        DisablePlayer(gameManager.Player2, false);*/

        PlayerStats stats0 = gameManager.Player1.identity.GetComponent<PlayerStats>();
        PlayerStats stats1 = gameManager.Player2.identity.GetComponent<PlayerStats>();

        stats0.DrainHealth();
        stats1.DrainHealth();
        
        GlobalBroadcastTurnEnd();
        
        Server_EndOfTurnReset_BothPlayers();
        
        Invoke(nameof(NextTurn), .8f);
    }

    [Server]
    private bool CheckScore()
    {
        bool p0Cleared = _player0Stats.playerTotalScore >= _player0Stats.health;
        bool p1Cleared = _player1Stats.playerTotalScore >= _player1Stats.health;

        PlayerStats roundWinner = DecideRoundWinner(p0Cleared, p1Cleared);

        if (roundWinner != null)
        {
            return AwardRound(roundWinner);
        }
        
        return false;
    }

    /// <summary>Returns the round winner, or null if nobody won (or it's a tie).</summary>
    private PlayerStats DecideRoundWinner(bool p0Cleared, bool p1Cleared)
    {
        if (p0Cleared && p1Cleared)
        {
            // both cleared: higher total score wins, equal means a tie
            if (_player0Stats.playerTotalScore > _player1Stats.playerTotalScore) return _player0Stats;
            if (_player1Stats.playerTotalScore > _player0Stats.playerTotalScore) return _player1Stats;
            return null; // tie: do nothing for now
        }

        if (p0Cleared) return _player0Stats;
        if (p1Cleared) return _player1Stats;
        return null;
    }

    /// <summary>Gives the round to a player and checks whether that wins the game.</summary>
    private bool AwardRound(PlayerStats winner)
    {
        gameManager.RoundWin(winner);

        if (winner.roundsWon == gameManager.roundsToWin)
        {
            gameManager.GameWin(ConnectionOf(winner));
            return true;
        }
        return false;
    }

    private NetworkConnectionToClient ConnectionOf(PlayerStats stats)
        => stats == _player0Stats ? gameManager.Player1 : gameManager.Player2;
    
    [Server]
    private void GlobalBroadcastTurnStart()
    {
        if (GlobalAbilityEventManager.GlobalAbilityManagerInstance != null)
        {
            AbilityEventData turnStartData = new AbilityEventData
            (
                AbilityEventType.AnyTurnStart
            );

            // tell event manager to tell everyone (that cares) that the turn ended
            GlobalAbilityEventManager.GlobalAbilityManagerInstance
                .TriggerEvents_ForAllSubscribersOfType(turnStartData);
        }
        else
        {
            Debug.LogError($"{gameObject.name} couldn't find the ability event manager");
        }
    }
    
    [Server]
    private void GlobalBroadcastTurnEnd()
    {
        if (GlobalAbilityEventManager.GlobalAbilityManagerInstance != null)
        {
            AbilityEventData turnEndData = new AbilityEventData
            (
                AbilityEventType.AnyTurnEnd
            );

            // tell event manager to tell everyone (that cares) that the turn ended
            GlobalAbilityEventManager.GlobalAbilityManagerInstance
                .TriggerEvents_ForAllSubscribersOfType(turnEndData);
        }
        else
        {
            Debug.LogError($"{gameObject.name} couldn't find the ability event manager");
        }
    }

    [Server]
    public void NextTurn()
    {
        _player0Stats.ResetDrain();
        _player1Stats.ResetDrain();
        
        currentTurn++;
        _turnsInBlock++;

        // block finished: the other player opens now
        // but first, check score
        if (_turnsInBlock >= turnsBeforeSwitch)   
        {
            bool gameWinnerDecided = CheckScore();

            if (gameWinnerDecided)
            {
                // games over
            }
            else
            {
                // if the player one the round or something, increase drain, idk I haven't made it there yet 
            }

            _firstActor = 1 - _firstActor;
            _turnsInBlock = 0;
        }

        OpenTurn();
    }

    /// <summary>
    /// reset card tracking stats in each card tracker
    /// </summary>
    [Server]
    private void Server_EndOfTurnReset_BothPlayers()
    {
        PlayerCardTracker ct0 = _player0Stats.GetComponent<PlayerCardTracker>();
        PlayerCardTracker ct1 = _player1Stats.GetComponent<PlayerCardTracker>();
        
        // reset card tracking
        ct0.Server_EndOfTurnCardTrackerIncrement();
        ct1.Server_EndOfTurnCardTrackerIncrement();

        // reset draws
        _player0Stats.freeDrawsLeft = _player0Stats.freeDrawsPerTurn;
        _player1Stats.freeDrawsLeft = _player1Stats.freeDrawsPerTurn;
    }
}