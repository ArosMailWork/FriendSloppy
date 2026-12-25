// Ghost feature, on the player prefab (added by GhostBuilder as the LAST component of the root). A ghost keeps its player object:
// the body is hidden, without colliders and parked high above the map, a see-through figure floats beside the watched player.
// Use: ServerBecomeGhost() / ServerRevive(), subscribe ServerGhostChanged. This file: state and server; the looks are in
// PlayerGhost.View.cs.
using System;
using System.Collections.Generic;
using FriendSloppy.Core;
using FriendSloppy.Features.Handcuffs;
using FriendSloppy.Features.HandItems;
using FriendSloppy.Networking;
using FriendSloppy.Player;
using FriendSloppy.PlayerFeatures;
using Mirror;
using ProximityVoice;
using UnityEngine;

namespace FriendSloppy.Features.Ghost
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(200)] // the ghost camera and figure are placed after controller and body sync
    public partial class PlayerGhost : NetworkBehaviour, IOutOfPlay, IOutOfAction
    {
        [SerializeField] private GhostSettings settings;
        [Tooltip("Children hidden while this player is a ghost (body, outfit, hands).")]
        [SerializeField] private GameObject[] bodyRoots;

        // Declaration order matters: the spot is read by the death effect that the _ghost hook plays.
        [SyncVar] private Vector3 _freePos; // spot of death; later the ghost's own view point while nobody lives
        [SyncVar(hook = nameof(OnGhostSynced))] private bool _ghost;
        [SyncVar] private uint _watched;    // netId of the watched player, 0 = none
        [SyncVar] private float _viewYaw;
        [SyncVar] private float _viewPitch;

        /// <summary>Server: a player became a ghost or was revived (read IsGhost). Not raised for a scene change.</summary>
        public static event Action<PlayerGhost> ServerGhostChanged;

        private static readonly GhostStore<NetworkConnectionToClient> Store = new GhostStore<NetworkConnectionToClient>();
        private static readonly List<PlayerGhost> All = new List<PlayerGhost>(); // every spawned player of this machine

        // Domain reload is disabled in Play mode.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ServerGhostChanged = null;
            Store.Clear();
            All.Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook()
        {
            FriendSloppyNetworkManager.ServerClientDisconnecting -= Forget;
            FriendSloppyNetworkManager.ServerClientDisconnecting += Forget;
        }

        private static void Forget(NetworkConnectionToClient conn) => Store.Set(conn, false);

        private PlayerFeatureHost _host;
        private PlayerController _controller;
        private Rigidbody _rb;
        private VoicePlayer _voice;
        private readonly List<Collider> _solid = new List<Collider>();
        private bool _applied, _clientStarted;

        public bool IsGhost => _ghost;
        bool IOutOfPlay.IsOutOfPlay => _ghost;
        bool IOutOfAction.IsOutOfAction => _ghost;

        private Transform Head => _host.Context.ViewPoint;

        private void Awake()
        {
            _host = GetComponent<PlayerFeatureHost>();
            _controller = GetComponent<PlayerController>();
            _rb = GetComponent<Rigidbody>();
            _voice = GetComponent<VoicePlayer>();
            // Cached now: held items become children later and keep their own colliders.
            foreach (Collider c in GetComponentsInChildren<Collider>(true))
                if (!c.isTrigger) _solid.Add(c);
        }

        public override void OnStartServer()
        {
            if (!All.Contains(this)) All.Add(this);
            _freePos = transform.position + Vector3.up * settings.freeViewHeight;
            _viewYaw = transform.eulerAngles.y;

            Store.BeginSession(FriendSloppyNetworkManager.ServerSession);
            if (!Store.Contains(connectionToClient)) return;

            // A ghost from the last scene: set before the spawn message goes out, so no copy ever shows the body.
            _ghost = true;
            transform.position = Parked(transform.position);
            if (_rb) _rb.position = transform.position;
            if (!NetworkClient.active) Apply(true, false);
        }

        public override void OnStartClient()
        {
            if (!All.Contains(this)) All.Add(this);
            _clientStarted = true;
            StartView();
            Apply(_ghost, false);
        }

        private void OnDestroy()
        {
            All.Remove(this);
            StopView();
        }

        // ---- server API ----

        /// <summary>Server: the player dies. Items drop here, cuffs and stagger end, the body disappears.</summary>
        [Server]
        public void ServerBecomeGhost()
        {
            if (_ghost) return;

            ServerLetGo();
            _freePos = Head.position;
            _viewYaw = transform.eulerAngles.y;
            _viewPitch = 0f;
            _watched = 0;
            _ghost = true;
            Apply(true, false); // on a host the SyncVar hook already did it (with the effect)
            ServerMoveBody(Parked(transform.position), Upright.Nearest(transform.rotation));
            Changed();
        }

        /// <summary>Server: back to life at a spawn point.</summary>
        [Server]
        public void ServerRevive()
        {
            Transform start = NetworkManager.singleton != null ? NetworkManager.singleton.GetStartPosition() : null;
            ServerRevive(start != null ? start.position : Vector3.up * 2f);
        }

        /// <summary>Server: back to life with the player's pivot at position.</summary>
        [Server]
        public void ServerRevive(Vector3 position)
        {
            if (!_ghost) return;

            ServerMoveBody(position, Upright.Nearest(transform.rotation));
            _ghost = false;
            Apply(false, false);
            Changed();
        }

        [Server]
        private void Changed()
        {
            Store.BeginSession(FriendSloppyNetworkManager.ServerSession);
            Store.Set(connectionToClient, _ghost);
            ServerGhostChanged?.Invoke(this);
        }

        [Server]
        private void ServerLetGo()
        {
            if (TryGetComponent(out PlayerInventory inventory))
            {
                for (int i = 0; i < SlotRules.Count; i++)
                {
                    Item item = inventory.ItemIn(i);
                    if (item) item.ServerDrop(); // a thrown swap stone comes back and drops too
                }
            }

            if (TryGetComponent(out Item carried)) carried.ServerDrop(); // this player is carried as an item
            if (TryGetComponent(out PlayerHandcuffs cuffs) && cuffs.IsCuffed) cuffs.ServerFree();
            if (TryGetComponent(out PlayerStagger stagger)) stagger.ServerEndStagger(); // also ends a grab on the body
        }

        // The owner has authority over its body: tell it too (as FallRespawn does).
        [Server]
        private void ServerMoveBody(Vector3 position, Quaternion rotation)
        {
            MoveBody(position, rotation);
            if (TryGetComponent(out NetworkTransformBase sync)) sync.ServerTeleport(position, rotation);
            if (connectionToClient != null) TargetMoveBody(position, rotation);
        }

        [TargetRpc]
        private void TargetMoveBody(Vector3 position, Quaternion rotation) => MoveBody(position, rotation);

        private void MoveBody(Vector3 position, Quaternion rotation)
        {
            if (_rb)
            {
                _rb.Teleport(position, true); // no interpolation smear
                _rb.rotation = rotation;
            }

            transform.SetPositionAndRotation(position, rotation);
        }

        private Vector3 Parked(Vector3 position) => new Vector3(position.x, settings.parkHeight, position.z);

        // ---- every copy ----

        private void OnGhostSynced(bool oldValue, bool newValue)
        {
            if (_clientStarted) Apply(newValue, true);
        }

        // Idempotent: called by the server methods, by the hook and at spawn.
        private void Apply(bool ghost, bool effect)
        {
            if (_applied == ghost) return;
            _applied = ghost;

            if (ghost && effect) PlayDeathEffect();
            _host.Context.SetBlocked(this, ghost);
            foreach (GameObject root in bodyRoots)
                if (root) root.SetActive(!ghost);
            foreach (Collider c in _solid)
                if (c) c.enabled = !ghost;
            if (_rb)
            {
                _rb.isKinematic = ghost || !isLocalPlayer; // only the owner simulates a living body
                if (!_rb.isKinematic) _rb.linearVelocity = Vector3.zero;
            }

            if (isLocalPlayer && _controller)
            {
                _controller.Suspended = ghost;
                if (ghost) _controller.State = PlayerController.PlayerState.Free;
            }

            ShowGhost(ghost);
        }

        private static bool TryLiving(uint id, out PlayerGhost player)
        {
            player = null;
            if (id == 0) return false;

            foreach (PlayerGhost other in All)
            {
                if (!other || other._ghost || other.netId != id) continue;
                player = other;
                return true;
            }

            return false;
        }
    }
}
