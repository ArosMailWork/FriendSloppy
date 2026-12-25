using System;
using FriendSloppy.Lobby;
using FriendSloppy.Networking;
using FriendSloppy.UI.Settings;
using Mirror;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FriendSloppy.Game
{
    /// <summary>
    /// Entry point for starting / joining / leaving a session. Lives on the NetworkManager object (Menu scene) next to
    /// <see cref="SteamLobbyService"/>. KCP = direct IP (LAN, ParrelSync). Steam = lobby first; the host presses Start,
    /// members connect over FizzySteamworks with the host SteamID64 as address. The online scene is loaded by Mirror.
    /// The NetworkManager object is recreated on every return to the menu, so <see cref="Status"/> and a pending
    /// invite are static.
    /// </summary>
    public class NetworkBootstrap : MonoBehaviour
    {
        public static NetworkBootstrap Instance { get; private set; }

        /// <summary>Progress / error text for the menu.</summary>
        public static string Status { get; private set; } = "";
        public static bool StatusIsError { get; private set; }

        private static ulong s_pendingJoin; // invite accepted while it could not be followed yet
        private static bool s_launchArgumentsRead;

        // Domain reload is disabled in Play mode.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            Status = "";
            StatusIsError = false;
            s_pendingJoin = 0;
            s_launchArgumentsRead = false;
        }

        [SerializeField] private FriendSloppyNetworkManager manager;
        [SerializeField] private SteamLobbyService lobby;

        private bool _connecting, _connected, _leaving;
        private string _error;

        public SteamLobbyService Lobby => lobby;
        public bool IsRunning => NetworkServer.active || NetworkClient.active;
        public bool IsBusy => _connecting || s_pendingJoin != 0 || (lobby != null && lobby.IsBusy);

        private void Awake()
        {
            // A duplicate Network object (its NetworkManager destroys itself) must not take over.
            if (NetworkManager.singleton != null && NetworkManager.singleton.gameObject != gameObject) return;

            Instance = this;
            if (manager == null) manager = GetComponent<FriendSloppyNetworkManager>();
            if (lobby == null) lobby = GetComponent<SteamLobbyService>();
        }

        private void OnEnable()
        {
            EscapeMenu.LeaveConfirmed += OnLeaveConfirmed;
            if (lobby != null)
            {
                lobby.LobbyEntered += OnLobbyEntered;
                lobby.LobbyChanged += OnLobbyChanged;
                lobby.LobbyFailed += OnLobbyFailed;
                lobby.InviteAccepted += OnInviteAccepted;
            }

            if (manager != null)
            {
                manager.ClientConnected += OnClientConnected;
                manager.ClientStopped += OnClientStopped;
                manager.ClientErrored += OnClientErrored;
            }
        }

        private void OnDisable()
        {
            EscapeMenu.LeaveConfirmed -= OnLeaveConfirmed;
            if (lobby != null)
            {
                lobby.LobbyEntered -= OnLobbyEntered;
                lobby.LobbyChanged -= OnLobbyChanged;
                lobby.LobbyFailed -= OnLobbyFailed;
                lobby.InviteAccepted -= OnInviteAccepted;
            }

            if (manager != null)
            {
                manager.ClientConnected -= OnClientConnected;
                manager.ClientStopped -= OnClientStopped;
                manager.ClientErrored -= OnClientErrored;
            }
        }

        private void Start()
        {
            if (s_launchArgumentsRead) return;
            s_launchArgumentsRead = true;
            s_pendingJoin = LobbyCode.FromLaunchArguments(Environment.GetCommandLineArgs());
        }

        private void Update() => FollowPendingJoin();

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ---- public API (the menu) ----

        public void HostLan()
        {
            if (!CanStart() || !manager.SelectTransport(NetworkTransportKind.Kcp)) return;

            lobby.LeaveLobby();
            SetStatus("Hosting (LAN)...");
            try
            {
                manager.StartHost();
            }
            catch (System.Net.Sockets.SocketException e)
            {
                Debug.LogWarning($"[NetworkBootstrap] {e.Message}");
                manager.StopHost();
                SetStatus("Could not host on LAN: the port is already in use.", true);
            }
        }

        public void JoinLan(string ip)
        {
            if (!CanStart() || !manager.SelectTransport(NetworkTransportKind.Kcp)) return;

            lobby.LeaveLobby();
            ip = string.IsNullOrWhiteSpace(ip) ? "localhost" : ip.Trim();
            SetStatus($"Connecting to {ip}...");
            Connect(ip);
        }

        /// <summary>Creates a Steam lobby; the game starts later with <see cref="StartGame"/>.</summary>
        public void CreateLobby(bool friendsOnly)
        {
            if (!CanStart()) return;

            SetStatus("Creating lobby...");
            lobby.CreateLobby(friendsOnly);
        }

        /// <summary>Join code or numeric lobby id.</summary>
        public void Join(string codeOrId)
        {
            if (!CanStart()) return;

            if (!LobbyCode.TryParse(codeOrId, out string code, out ulong id))
            {
                SetStatus($"Enter a {LobbyCode.Length}-character code or a numeric lobby id.", true);
                return;
            }

            SetStatus("Joining lobby...");
            if (code != null) lobby.JoinByCode(code);
            else lobby.JoinLobby(id);
        }

        /// <summary>Host of the lobby: start the server, then tell the members to connect.</summary>
        public void StartGame()
        {
            if (!CanStart() || !lobby.IsHost || !manager.SelectTransport(NetworkTransportKind.Steam)) return;

            SetStatus("Starting...");
            manager.StartHost();
            if (NetworkServer.active && manager.transport.ServerActive())
            {
                lobby.MarkStarted();
                return;
            }

            _leaving = true;
            manager.StopHost();
            SetStatus("Could not start the Steam server. See the log.", true);
        }

        /// <summary>Opens the Steam overlay to invite friends to the current lobby.</summary>
        public void InviteFriends() => lobby.OpenInviteDialog();

        /// <summary>[Server] Tells every copy why the session is about to end, shown in the menu instead of the
        /// connection-lost text. Call a moment before Leave so the message gets out.</summary>
        public void AnnounceEndReason(string reason)
        {
            if (NetworkServer.active) NetworkServer.SendToAll(new EndReasonMessage { reason = reason });
        }

        /// <summary>Stops host / client / server and leaves the Steam lobby. Mirror returns to NetworkManager.offlineScene.</summary>
        public void Leave()
        {
            _leaving = IsRunning;
            _connecting = false;
            lobby.LeaveLobby();
            SetStatus("");

            if (NetworkServer.active && NetworkClient.active) manager.StopHost();
            else if (NetworkServer.active) manager.StopServer();
            else if (NetworkClient.active) manager.StopClient();
        }

        // ---- internals ----

        private string _endReason; // set by the server's EndReasonMessage

        private bool CanStart() => manager != null && lobby != null && !IsRunning && !IsBusy;

        private void Connect(string address)
        {
            _connecting = true;
            manager.networkAddress = address;
            manager.StartClient();
        }

        private void FollowPendingJoin()
        {
            if (s_pendingJoin == 0 || manager == null || IsRunning || _connecting || lobby.IsBusy) return;
            // Wait until Mirror is back in the menu scene.
            if (NetworkManager.loadingSceneAsync != null || SceneManager.GetActiveScene().path != manager.offlineScene) return;

            ulong id = s_pendingJoin;
            s_pendingJoin = 0;
            SetStatus("Joining lobby...");
            lobby.JoinLobby(id);
        }

        private void OnInviteAccepted(ulong lobbyId)
        {
            if (lobby.CurrentLobbyId == lobbyId) return;

            if (IsRunning) Leave();
            s_pendingJoin = lobbyId;
        }

        private void OnLeaveConfirmed() => _leaving = true;

        private void OnLobbyEntered(ulong lobbyId, ulong hostSteamId, bool isLocalHost) => SetStatus("");

        // Members: follow the host into the game, or go back when the host left before starting.
        private void OnLobbyChanged()
        {
            if (!lobby.InLobby || lobby.IsHost || IsRunning) return;

            if (!lobby.HostPresent)
            {
                lobby.LeaveLobby();
                SetStatus("The host left the lobby.", true);
            }
            else if (lobby.Started && manager.SelectTransport(NetworkTransportKind.Steam))
            {
                SetStatus("Connecting to the host...");
                Connect(lobby.HostSteamId.ToString());
            }
        }

        private void OnLobbyFailed(string message) => SetStatus(message, true);

        private void OnClientConnected()
        {
            _endReason = null;
            NetworkClient.ReplaceHandler<EndReasonMessage>(message => _endReason = message.reason);
            _connecting = false;
            _connected = true;
            SetStatus("");
        }

        private void OnClientStopped()
        {
            bool hosting = NetworkServer.active;
            string reason = _endReason ?? (_leaving || (hosting && _connected) ? "You left the game."
                : _connected ? "The host closed the game or the connection was lost."
                : "Could not connect to the host." + (_error != null ? $" ({_error})" : ""));
            bool isError = _endReason != null || (!_leaving && !hosting);
            _endReason = null;

            _connecting = _connected = _leaving = false;
            _error = null;
            if (lobby != null) lobby.LeaveLobby();
            SetStatus(reason, isError);
        }

        public struct EndReasonMessage : NetworkMessage
        {
            public string reason;
        }

        private void OnClientErrored(string message) => _error = message;

        private static void SetStatus(string text, bool isError = false)
        {
            if (text.Length > 0) Debug.Log($"[NetworkBootstrap] {text}");
            Status = text;
            StatusIsError = isError;
        }
    }
}
