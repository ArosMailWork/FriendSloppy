using System;
using System.Collections;
using System.Collections.Generic;
using FriendSloppy.Input;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Networking
{
    // TODO(W2b): the spawn state machine (SpawnRoutine, InitialSpawnSequenceRoutine, SpawnTimeoutRoutine) was stripped
    // by a decompiler and is stubbed below. Wave W2b rewrites spawning, so these routines are left as-is on purpose.
    public class PlayerSpawnManager : NetworkSingleton<PlayerSpawnManager>
    {
        [SerializeField] private GameObject playerPrefab;
        [SerializeField] private GameObject emptyPlayerPrefab;

        private readonly HashSet<int> _registered = new HashSet<int>();
        private readonly HashSet<int> _ready = new HashSet<int>();
        private readonly HashSet<int> _spawning = new HashSet<int>();
        private readonly Dictionary<int, int> _spawnIndexByConnId = new Dictionary<int, int>();
        private readonly HashSet<int> _usedSpawnPoints = new HashSet<int>();

        private int _sceneEpoch;
        private bool _sceneAcceptingSpawns;
        private bool _spawningEnabled;
        private bool _initialSpawnSequenceStarted;
        private int _initializedEpoch = -1;
        private Coroutine _timeoutCoroutine;

        public event Action OnAllPlayersSpawned;
        public event Action OnPlayerLateJoined;

        public int RegisteredCount => _registered.Count;

        protected override void OnAwake()
        {
            base.OnAwake();
            if (emptyPlayerPrefab == null) emptyPlayerPrefab = Resources.Load<GameObject>("EmptyPlayer");
        }

        [Server]
        public void ServerOnSceneChanged(string sceneName)
        {
            if (!NetworkServer.active) return;

            _sceneEpoch++;
            _sceneAcceptingSpawns = false;
            _spawningEnabled = false;
            _initialSpawnSequenceStarted = false;
            _initializedEpoch = -1;

            _ready.Clear();
            _spawning.Clear();
            _usedSpawnPoints.Clear();
            _spawnIndexByConnId.Clear();

            foreach (KeyValuePair<int, NetworkConnectionToClient> pair in NetworkServer.connections)
            {
                NetworkConnectionToClient conn = pair.Value;
                if (conn == null) continue;

                _registered.Add(conn.connectionId);
                if (conn.identity != null) NetworkServer.RemovePlayerForConnection(conn, RemovePlayerOptions.Destroy);
            }

            _sceneAcceptingSpawns = true;

            if (_timeoutCoroutine != null) StopCoroutine(_timeoutCoroutine);
            _timeoutCoroutine = StartCoroutine(SpawnTimeoutRoutine());

            foreach (KeyValuePair<int, NetworkConnectionToClient> pair in NetworkServer.connections)
            {
                NetworkConnectionToClient conn = pair.Value;
                if (conn != null && conn.isReady) TrySpawnForConnection(conn);
            }
        }

        [Server]
        public void RegisterConnection(NetworkConnectionToClient conn)
        {
            if (!NetworkServer.active || conn == null) return;

            int connId = conn.connectionId;
            if (_registered.Add(connId))
            {
                Debug.Log($"Registered connection {connId}. Total registered: {_registered.Count}");
            }

            CheckSpawningReady();
        }

        [Server]
        public void OnClientSceneReady(NetworkConnectionToClient conn)
        {
            if (!NetworkServer.active || conn == null) return;

            int connId = conn.connectionId;
            if (_ready.Add(connId))
            {
                Debug.Log($"Connection {connId} is ready. Total ready: {_ready.Count}");
            }

            CheckSpawningReady();

            if (!_sceneAcceptingSpawns)
            {
                Debug.LogWarning($"Connection {connId} ready but scene not accepting spawns yet");
                return;
            }

            TrySpawnForConnection(conn);
        }

        [Server]
        public void ServerOnDisconnected(NetworkConnectionToClient conn)
        {
            if (!NetworkServer.active || conn == null) return;

            int connId = conn.connectionId;
            _registered.Remove(connId);
            _ready.Remove(connId);
            _spawning.Remove(connId);

            if (_spawnIndexByConnId.TryGetValue(connId, out int spawnIndex)) _usedSpawnPoints.Remove(spawnIndex);
            _spawnIndexByConnId.Remove(connId);
        }

        [Server]
        private void TryInitializeIfComplete()
        {
            if (!NetworkServer.active || !_sceneAcceptingSpawns) return;

            int expectedCount = Mathf.Max(1, _registered.Count);
            if (_registered.Count < expectedCount || _ready.Count < expectedCount) return;

            int spawnedCount = 0;
            foreach (KeyValuePair<int, NetworkConnectionToClient> pair in NetworkServer.connections)
            {
                NetworkConnectionToClient conn = pair.Value;
                if (conn == null) continue;

                int connId = conn.connectionId;
                if (_registered.Contains(connId) && _ready.Contains(connId) && conn.identity != null) spawnedCount++;
            }

            if (spawnedCount < expectedCount || _initializedEpoch == _sceneEpoch) return;

            _initializedEpoch = _sceneEpoch;
            OnAllPlayersSpawned?.Invoke();
        }

        [Server]
        private void CheckSpawningReady()
        {
            if (!NetworkServer.active || _spawningEnabled || !_sceneAcceptingSpawns) return;

            int expectedCount = Mathf.Max(1, _registered.Count);
            if (_registered.Count < expectedCount || _ready.Count < expectedCount) return;

            _spawningEnabled = true;

            if (_timeoutCoroutine != null)
            {
                StopCoroutine(_timeoutCoroutine);
                _timeoutCoroutine = null;
            }

            StartInitialSpawnSequence();
        }

        [Server]
        private void TrySpawnForConnection(NetworkConnectionToClient conn)
        {
            if (!NetworkServer.active || conn == null || !conn.isReady) return;

            int connId = conn.connectionId;

            if (!_spawningEnabled)
            {
                Debug.Log($"TrySpawnForConnection: Spawning not enabled yet for connection {connId}");
                return;
            }

            if (!_initialSpawnSequenceStarted)
            {
                Debug.Log($"TrySpawnForConnection: Initial spawn sequence not started for connection {connId}");
                return;
            }

            if (!_registered.Contains(connId))
            {
                Debug.LogWarning($"TrySpawnForConnection: Connection {connId} not registered");
                return;
            }

            if (!_ready.Contains(connId))
            {
                Debug.LogWarning($"TrySpawnForConnection: Connection {connId} not ready");
                return;
            }

            if (_spawning.Contains(connId))
            {
                Debug.LogWarning($"TrySpawnForConnection: Connection {connId} already spawning");
                return;
            }

            if (conn.identity != null)
            {
                Debug.LogWarning($"TrySpawnForConnection: Connection {connId} already has identity");
                return;
            }

            List<Transform> startPositions = NetworkManager.startPositions;
            if (startPositions == null || startPositions.Count == 0)
            {
                Debug.LogError($"TrySpawnForConnection: No spawn points available! Connection {connId} cannot spawn.");
                return;
            }

            Debug.Log($"Attempting to spawn player for connection {connId}");
            _spawning.Add(connId);
            StartCoroutine(SpawnRoutine(conn, startPositions));
        }

        [Server]
        private IEnumerator SpawnRoutine(NetworkConnectionToClient conn, List<Transform> starts)
        {
            if (!NetworkServer.active) yield break;

            // TODO(W2b): Decompiled state machine (<SpawnRoutine>d__30) was stripped; restore spawn sequence here if needed.
            yield return null;
        }

        [TargetRpc]
        private void TargetLockPlayerInputs(NetworkConnection conn) => InputEvents.ActiveLayer = InputLayer.SpawnBox;

        [Server]
        private void StartInitialSpawnSequence()
        {
            if (!NetworkServer.active || _initialSpawnSequenceStarted) return;

            _initialSpawnSequenceStarted = true;
            StartCoroutine(InitialSpawnSequenceRoutine());
        }

        [Server]
        private IEnumerator InitialSpawnSequenceRoutine()
        {
            if (!NetworkServer.active) yield break;

            // TODO(W2b): Decompiled state machine (<InitialSpawnSequenceRoutine>d__33) was stripped; restore sequence here if needed.
            yield return null;
        }

    
        //remember this shiet
        [TargetRpc]
        private void TargetSceneTransition(NetworkConnection conn)
        {
            //MonoSingleton<SceneTransitioner>.Instance.SetLoadingScreen(false, 0.5f, true);
        }

        [Server]
        private IEnumerator SpawnTimeoutRoutine()
        {
            if (!NetworkServer.active) yield break;

            // TODO(W2b): Decompiled state machine (<SpawnTimeoutRoutine>d__35) was stripped; restore timeout logic here if needed.
            yield return null;
        }

        [Server]
        private int GetSpawnIndexFor(int connId, int total)
        {
            if (!NetworkServer.active) return 0;
            if (_spawnIndexByConnId.TryGetValue(connId, out int cachedIndex)) return cachedIndex;

            List<int> available = new List<int>();
            for (int i = 0; i < total; i++)
            {
                if (!_usedSpawnPoints.Contains(i)) available.Add(i);
            }

            int index = available.Count > 0 ? available[UnityEngine.Random.Range(0, available.Count)] : UnityEngine.Random.Range(0, total);
            _usedSpawnPoints.Add(index);
            _spawnIndexByConnId[connId] = index;
            return index;
        }
    }
}