using System;
using FriendSloppy.Lobby;
using FriendSloppy.Networking;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Game
{
    /// <summary>
    /// Entry point for starting / joining / leaving a session. Lives on the NetworkManager object (Menu scene) next to
    /// <see cref="SteamLobbyService"/>. KCP = direct IP (LAN, ParrelSync). Steam = lobby, then FizzySteamworks with the
    /// host SteamID64 as address. The online scene is loaded by Mirror (NetworkManager.onlineScene).
    /// </summary>
    public class NetworkBootstrap : MonoBehaviour
    {
        private enum Pending { None, HostSteam, JoinSteam }

        public static NetworkBootstrap Instance { get; private set; }

        [SerializeField] private FriendSloppyNetworkManager manager;
        [SerializeField] private SteamLobbyService lobby;

        /// <summary>Human readable progress / error text for a UI label.</summary>
        public event Action<string> StatusChanged;

        private Pending _pending;

        public bool IsRunning => NetworkServer.active || NetworkClient.active;

        private void Awake()
        {
            Instance = this;
            if (manager == null) manager = GetComponent<FriendSloppyNetworkManager>();
            if (lobby == null) lobby = GetComponent<SteamLobbyService>();
        }

        private void OnEnable()
        {
            if (lobby != null)
            {
                lobby.LobbyEntered += OnLobbyEntered;
                lobby.LobbyFailed += OnLobbyFailed;
            }

            if (manager != null)
            {
                manager.ClientDisconnected += OnClientDisconnected;
                manager.ClientErrored += OnClientErrored;
            }
        }

        private void OnDisable()
        {
            if (lobby != null)
            {
                lobby.LobbyEntered -= OnLobbyEntered;
                lobby.LobbyFailed -= OnLobbyFailed;
            }

            if (manager != null)
            {
                manager.ClientDisconnected -= OnClientDisconnected;
                manager.ClientErrored -= OnClientErrored;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ---- public API (uGUI buttons go through MainMenuController) ----

        public void HostLan()
        {
            if (!CanStart() || !manager.SelectTransport(NetworkTransportKind.Kcp)) return;
            SetStatus("Hosting (LAN)...");
            manager.StartHost();
        }

        public void JoinLan(string ip)
        {
            if (!CanStart()) return;

            ip = string.IsNullOrWhiteSpace(ip) ? "localhost" : ip.Trim();
            if (!manager.SelectTransport(NetworkTransportKind.Kcp)) return;

            manager.networkAddress = ip;
            SetStatus($"Connecting to {ip}...");
            manager.StartClient();
        }

        public void HostSteam()
        {
            if (!CanStart() || !CanUseSteam()) return;

            _pending = Pending.HostSteam;
            SetStatus("Creating Steam lobby...");
            lobby.CreateLobby();
        }

        public void JoinSteam(ulong lobbyId)
        {
            if (!CanStart() || !CanUseSteam()) return;

            _pending = Pending.JoinSteam;
            SetStatus("Joining Steam lobby...");
            lobby.JoinLobby(lobbyId);
        }

        /// <summary>Opens the Steam overlay to invite friends to the current lobby (host).</summary>
        public void InviteFriends()
        {
            if (lobby != null) lobby.OpenInviteDialog();
        }

        /// <summary>Stops host / client / server and leaves the Steam lobby. Mirror returns to NetworkManager.offlineScene.</summary>
        public void Leave()
        {
            _pending = Pending.None;
            if (lobby != null) lobby.LeaveLobby();

            if (manager == null) return;
            if (NetworkServer.active && NetworkClient.isConnected) manager.StopHost();
            else if (NetworkServer.active) manager.StopServer();
            else if (NetworkClient.active) manager.StopClient();
        }

        // ---- internals ----

        private bool CanStart()
        {
            if (manager == null)
            {
                SetStatus("No FriendSloppyNetworkManager assigned.");
                return false;
            }

            if (IsRunning || _pending != Pending.None)
            {
                SetStatus("Already starting or running a session.");
                return false;
            }

            return true;
        }

        private bool CanUseSteam()
        {
            if (lobby == null || !SteamManager.Initialized)
            {
                SetStatus("Steam is not available (is the Steam client running?).");
                return false;
            }

            return true;
        }

        // Fires for the creator (isLocalHost) and for joiners, including invites accepted from the Steam overlay.
        private void OnLobbyEntered(ulong lobbyId, ulong hostSteamId, bool isLocalHost)
        {
            if (IsRunning) return;
            if (manager == null || !manager.SelectTransport(NetworkTransportKind.Steam)) return;

            if (isLocalHost)
            {
                if (_pending != Pending.HostSteam) return;
                _pending = Pending.None;
                SetStatus($"Lobby {lobbyId} created. Hosting...");
                manager.StartHost();
            }
            else
            {
                _pending = Pending.None;
                SetStatus($"Connecting to host {hostSteamId}...");
                manager.networkAddress = hostSteamId.ToString();
                manager.StartClient();
            }
        }

        private void OnLobbyFailed(string message)
        {
            _pending = Pending.None;
            SetStatus(message);
        }

        private void OnClientDisconnected()
        {
            _pending = Pending.None;
            if (lobby != null) lobby.LeaveLobby();
            SetStatus("Disconnected.");
        }

        private void OnClientErrored(string message) => SetStatus($"Network error: {message}");

        private void SetStatus(string text)
        {
            Debug.Log($"[NetworkBootstrap] {text}");
            StatusChanged?.Invoke(text);
        }
    }
}
