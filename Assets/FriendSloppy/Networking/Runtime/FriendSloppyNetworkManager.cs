using System;
using System.Collections;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Networking
{
    public enum NetworkTransportKind
    {
        /// <summary>KCP over UDP: LAN / direct IP (also ParrelSync testing).</summary>
        Kcp,
        /// <summary>FizzySteamworks: Steam lobby, address = host SteamID64.</summary>
        Steam
    }

    /// <summary>
    /// Project NetworkManager. Responsibilities:
    /// - pick the transport (KCP or Steam) before the session starts,
    /// - forward ready / connect / disconnect / scene-changed to <see cref="PlayerSpawnManager"/> (server-driven spawning),
    /// - tell other modules about scene changes (<see cref="SceneChangeStarted"/>) and optionally hold the scene
    ///   activation so a loading screen can cover the screen first (<see cref="HoldSceneActivation"/>).
    /// Inspector: set Online Scene / Offline Scene, Player Prefab, both transports (components on the same object).
    /// </summary>
    public class FriendSloppyNetworkManager : NetworkManager
    {
        [Header("Transports (components on this object)")]
        [SerializeField] private Transport kcpTransport;
        [SerializeField] private Transport steamTransport;

        /// <summary>Raised when a scene load that should be covered by a loading screen starts (server/host or client). Argument = scene name.</summary>
        public event Action<string> SceneChangeStarted;
        /// <summary>Raised on the client when the server is about to change scene (see <see cref="ChangeSceneCovered"/>).</summary>
        public event Action<string> SceneCoverRequested;
        /// <summary>Raised on the client (also the host) once it is connected.</summary>
        public event Action ClientConnected;
        /// <summary>Raised whenever the client (also the host's) stops: leave, shutdown, failed or lost connection.</summary>
        public event Action ClientStopped;
        /// <summary>Raised on the client when the connection to the server ended.</summary>
        public event Action ClientDisconnected;
        /// <summary>Server only: raised just BEFORE Mirror destroys the objects owned by a disconnecting client, so features can hand owned props back to the server.</summary>
        public static event Action<NetworkConnectionToClient> ServerClientDisconnecting;
        /// <summary>Server only: a scene change starts, the objects of the old scene (players included) still exist.</summary>
        public static event Action ServerSceneLeaving;
        /// <summary>Raised on the client for transport errors.</summary>
        public event Action<string> ClientErrored;

        /// <summary>Goes up with every server start; session-long statics compare it to know when to reset.</summary>
        public static int ServerSession { get; private set; }

        private const float CoverSeconds = 0.35f; // time the clients get to fade their loading screen in

        private bool _holdSceneActivation;
        private bool _changePending;

        // Domain reload is disabled in Play mode.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ServerClientDisconnecting = null;
            ServerSceneLeaving = null;
        }

        /// <summary>
        /// While true, the scene load started by Mirror stays at 90% (allowSceneActivation = false) so the old scene stays
        /// visible. Set it to true inside a <see cref="SceneChangeStarted"/> handler, back to false once the screen is covered.
        /// </summary>
        public bool HoldSceneActivation
        {
            get => _holdSceneActivation;
            set
            {
                _holdSceneActivation = value;
                ApplyHold();
            }
        }

        public NetworkTransportKind CurrentTransportKind { get; private set; } = NetworkTransportKind.Kcp;

        public override void Awake()
        {
            // Spawning is server-driven by PlayerSpawnManager; clients must not send AddPlayer on their own.
            autoCreatePlayer = false;
            base.Awake();
        }

        /// <summary>Swap <see cref="Transport.active"/> before starting host/client. Refused while a session is running.</summary>
        public bool SelectTransport(NetworkTransportKind kind)
        {
            if (NetworkServer.active || NetworkClient.active)
            {
                Debug.LogWarning("SelectTransport ignored: a network session is already running.");
                return false;
            }

            Transport selected = kind == NetworkTransportKind.Kcp ? kcpTransport : steamTransport;
            if (selected == null)
            {
                Debug.LogError($"No transport assigned for {kind} on {name}.");
                return false;
            }

            transport = selected;
            Transport.active = selected;
            CurrentTransportKind = kind;
            return true;
        }

        public override void Update()
        {
            ApplyHold();
            base.Update();
        }

        public override void LateUpdate()
        {
            ApplyHold();
            base.LateUpdate();
        }

        private void ApplyHold()
        {
            AsyncOperation op = loadingSceneAsync;
            if (op == null || op.isDone) return;
            // Mirror's own UpdateScene waits for isDone, so a held operation just stays pending.
            op.allowSceneActivation = !_holdSceneActivation;
        }

        // ---- scene hooks ----

        /// <summary>Server: tells every copy to cover the screen, waits for the fade, then changes scene.</summary>
        public static void ChangeSceneCovered(string sceneName)
        {
            if (singleton is FriendSloppyNetworkManager manager) manager.CoverThenChange(sceneName);
            else singleton.ServerChangeScene(sceneName); // scene played directly, with a plain NetworkManager
        }

        private void CoverThenChange(string sceneName)
        {
            if (_changePending || !NetworkServer.active) return;

            _changePending = true;
            NetworkServer.SendToAll(new SceneCoverMessage { scene = sceneName });
            StartCoroutine(ChangeAfterCover(sceneName, ServerSession));
        }

        private IEnumerator ChangeAfterCover(string sceneName, int session)
        {
            yield return new WaitForSecondsRealtime(CoverSeconds);
            _changePending = false;
            if (NetworkServer.active && session == ServerSession) ServerChangeScene(sceneName);
        }

        public struct SceneCoverMessage : NetworkMessage
        {
            public string scene;
        }

        public override void OnServerChangeScene(string newSceneName)
        {
            base.OnServerChangeScene(newSceneName);
            ServerSceneLeaving?.Invoke();
            if (newSceneName != offlineScene && !Application.isBatchMode) SceneChangeStarted?.Invoke(newSceneName);
        }

        public override void OnClientChangeScene(string newSceneName, SceneOperation sceneOperation, bool customHandling)
        {
            base.OnClientChangeScene(newSceneName, sceneOperation, customHandling);
            // Host: the server side already raised the event and does the load.
            if (NetworkServer.active || sceneOperation != SceneOperation.Normal || newSceneName == offlineScene) return;
            SceneChangeStarted?.Invoke(newSceneName);
        }

        public override void OnClientSceneChanged()
        {
            // Before Ready (sent by the base call): the server's spawns and Rpcs must find awake objects.
            if (!NetworkServer.active) SceneObjectWaker.WakeLoaded();
            base.OnClientSceneChanged();
        }

        public override void OnServerSceneChanged(string sceneName)
        {
            base.OnServerSceneChanged(sceneName);
            if (TryGetSpawner(out PlayerSpawnManager spawner)) spawner.ServerOnSceneChanged(sceneName);
        }

        // ---- connection hooks (server) ----

        public override void OnStartServer()
        {
            base.OnStartServer();
            _changePending = false;
            ServerSession++;
        }

        public override void OnServerConnect(NetworkConnectionToClient conn)
        {
            base.OnServerConnect(conn);
            if (TryGetSpawner(out PlayerSpawnManager spawner)) spawner.RegisterConnection(conn);
        }

        public override void OnServerReady(NetworkConnectionToClient conn)
        {
            base.OnServerReady(conn);
            if (TryGetSpawner(out PlayerSpawnManager spawner)) spawner.OnClientSceneReady(conn);
        }

        public override void OnServerDisconnect(NetworkConnectionToClient conn)
        {
            ServerClientDisconnecting?.Invoke(conn);
            if (TryGetSpawner(out PlayerSpawnManager spawner)) spawner.ServerOnDisconnected(conn);
            base.OnServerDisconnect(conn);
        }

        /// <summary>Players are only spawned by <see cref="PlayerSpawnManager"/>; client AddPlayer requests are ignored.</summary>
        public override void OnServerAddPlayer(NetworkConnectionToClient conn)
        {
            Debug.LogWarning($"Ignoring AddPlayer from connection {conn.connectionId}: players are spawned by PlayerSpawnManager.");
        }

        // ---- connection hooks (client) ----

        public override void OnClientConnect()
        {
            base.OnClientConnect();
            NetworkClient.ReplaceHandler<SceneCoverMessage>(message => SceneCoverRequested?.Invoke(message.scene));
            ClientConnected?.Invoke();
        }

        public override void OnStopClient()
        {
            base.OnStopClient();
            ClientStopped?.Invoke();
        }

        public override void OnClientDisconnect()
        {
            base.OnClientDisconnect();
            ClientDisconnected?.Invoke();
        }

        public override void OnClientError(TransportError error, string reason)
        {
            base.OnClientError(error, reason);
            ClientErrored?.Invoke($"{error}: {reason}");
        }

        private PlayerSpawnManager _spawner;

        // The spawner is a scene object of the online scene; it does not exist in the menu. No error log when missing.
        private bool TryGetSpawner(out PlayerSpawnManager spawner)
        {
            if (_spawner == null) _spawner = FindAnyObjectByType<PlayerSpawnManager>();
            spawner = _spawner;
            return spawner != null;
        }
    }
}
