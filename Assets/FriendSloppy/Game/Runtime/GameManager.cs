using System;
using FriendSloppy.Networking;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Game
{
    /// <summary>High level phase of the online session. Wave 3 adds minigames on top of <see cref="Minigame"/>.</summary>
    public enum GameState
    {
        /// <summary>Online scene loaded, waiting for players to spawn.</summary>
        Lobby,
        /// <summary>Normal gameplay.</summary>
        Playing,
        /// <summary>A minigame is running.</summary>
        Minigame,
        /// <summary>Round / session is over.</summary>
        Ending
    }

    /// <summary>
    /// Server-owned game state, synced to every client. Scene object with a NetworkIdentity in the online scene.
    /// Only the server changes the state (<see cref="ServerSetState"/>).
    /// </summary>
    public class GameManager : NetworkSingleton<GameManager>
    {
        [Tooltip("Server: switch Lobby -> Playing as soon as PlayerSpawnManager reports all players spawned.")]
        [SerializeField] private bool startPlayingWhenAllSpawned = true;

        [Tooltip("Test money: every new host session starts with this much in the team shop wallet, saved unlocks stay. " +
                 "0 = off (the saved wallet, else the shop's own start money).")]
        [SerializeField, Min(0)] private int startMoney;

        [SyncVar(hook = nameof(OnStateSynced))] private GameState _state = GameState.Lobby;

        public GameState State => _state;
        /// <summary>Test money for the team shop; 0 = off.</summary>
        public int StartMoney => startMoney;

        /// <summary>Raised on the server and on every client when the state changed. Args: previous, current.</summary>
        public event Action<GameState, GameState> OnStateChanged;

        private PlayerSpawnManager _spawner;

        public override void OnStartServer()
        {
            base.OnStartServer();
            _spawner = PlayerSpawnManager.Instance;
            if (_spawner != null) _spawner.OnAllPlayersSpawned += HandleAllPlayersSpawned;
        }

        public override void OnStopServer()
        {
            if (_spawner != null) _spawner.OnAllPlayersSpawned -= HandleAllPlayersSpawned;
            _spawner = null;
            base.OnStopServer();
        }

        [Server]
        public void ServerSetState(GameState newState)
        {
            GameState previous = _state;
            if (previous == newState) return;

            _state = newState;
            // The SyncVar hook only runs on clients (and is not guaranteed for the host), so the server raises its own event.
            OnStateChanged?.Invoke(previous, newState);
        }

        private void HandleAllPlayersSpawned()
        {
            if (startPlayingWhenAllSpawned && _state == GameState.Lobby) ServerSetState(GameState.Playing);
        }

        private void OnStateSynced(GameState previous, GameState current)
        {
            if (isServer) return; // already raised in ServerSetState (host)
            OnStateChanged?.Invoke(previous, current);
        }
    }
}
