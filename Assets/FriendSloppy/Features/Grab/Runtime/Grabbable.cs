// Grab feature - prop side. Put on a networked prop (NetworkIdentity + Rigidbody + NetworkTransformUnreliable, see .claude/features/grab.md).
// Server decides who holds the prop (client authority while held); every copy picks its Rigidbody/NetworkTransform mode from that.
// To extend: subscribe to Grabbed / Released, or tune the serialized fields below.
using System;
using System.Collections.Generic;
using FriendSloppy.Networking;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.Grab
{
    [RequireComponent(typeof(Rigidbody))]
    public class Grabbable : NetworkBehaviour
    {
        [Header("Rules")]
        [Tooltip("Master switch: false = nobody can pick this prop up.")]
        [SerializeField] private bool canBeGrabbed = true;
        [Tooltip("Server check: the player must be within this many meters of the prop to grab it.")]
        [SerializeField] private float maxGrabRange = 6f;
        [Tooltip("Server check on release: the position sent by the holder may differ at most this many meters from the server's copy, else the server copy is used.")]
        [SerializeField] private float maxReleaseDrift = 3f;
        [Tooltip("Server clamp for the velocity (m/s) a holder can give the prop when releasing/throwing.")]
        [SerializeField] private float maxReleaseSpeed = 25f;

        [Header("Feel (read by PlayerGrabber)")]
        [Tooltip("Hold distance in meters in front of the camera. 0 = use the grabber's default.")]
        [SerializeField] private float holdDistanceOverride;
        [Tooltip("Per-prop strength multiplier for the carry spring: 1 = normal, below 1 = extra sluggish, above 1 = snappier.")]
        [SerializeField] private float carryStrength = 1f;

        /// <summary>Server-written: netId of the player holding the prop, 0 = free.</summary>
        [SyncVar(hook = nameof(OnHolderChanged))] private uint holderNetId;

        /// <summary>Raised on every copy when the prop becomes held / is dropped (hook up SFX here).</summary>
        public event Action<Grabbable> Grabbed;
        public event Action<Grabbable> Released;

        public Rigidbody Body { get; private set; }
        public bool IsHeld => holderNetId != 0;
        public float HoldDistanceOverride => holdDistanceOverride;
        public float CarryStrength => carryStrength;
        public bool CanBeGrabbed => canBeGrabbed;

        // Server only: props currently held, so a disconnect can release them before Mirror destroys owned objects.
        private static readonly HashSet<Grabbable> ServerHeld = new HashSet<Grabbable>();

        private NetworkTransformBase[] _transforms;
        private bool _appliedHeld;

        private void Awake()
        {
            Body = GetComponent<Rigidbody>();
            _transforms = GetComponents<NetworkTransformBase>();
        }

        // ---- lifecycle ----

        public override void OnStartServer()
        {
            FriendSloppyNetworkManager.ServerClientDisconnecting += ServerOnClientDisconnecting;
            ApplyHolderState();
        }

        public override void OnStopServer()
        {
            FriendSloppyNetworkManager.ServerClientDisconnecting -= ServerOnClientDisconnecting;
            ServerHeld.Remove(this);
        }

        public override void OnStartClient() => ApplyHolderState();
        public override void OnStartAuthority() => ApplyHolderState();
        public override void OnStopAuthority() => ApplyHolderState();

        private void OnHolderChanged(uint oldValue, uint newValue) => ApplyHolderState();

        // Server: release when the holder's player object is gone (death/despawn). Cheap dictionary lookup, only while held.
        private void Update()
        {
            if (!isServer || holderNetId == 0) return;
            if (!NetworkServer.spawned.TryGetValue(holderNetId, out NetworkIdentity holder) || holder == null || connectionToClient == null)
                ServerRelease();
        }

        // ---- shared state (all copies) ----

        // Who simulates: the holder's client while held, the server otherwise. Everyone else gets a kinematic body
        // and the transform arrives through NetworkTransform. Idempotent, safe to call from any callback/order.
        private void ApplyHolderState()
        {
            bool held = holderNetId != 0 || isOwned;
            bool simulating = isOwned || (holderNetId == 0 && isServer);

            // ClientToServer only while held; free props are driven by the server (ServerToClient) so it can broadcast them.
            SyncDirection direction = held ? SyncDirection.ClientToServer : SyncDirection.ServerToClient;
            foreach (NetworkTransformBase t in _transforms) t.syncDirection = direction;

            Body.isKinematic = !simulating;
            Body.interpolation = simulating ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;

            if (held == _appliedHeld) return;
            _appliedHeld = held;
            if (held) Grabbed?.Invoke(this);
            else Released?.Invoke(this);
        }

        // ---- server rules ----

        [Command(requiresAuthority = false)]
        public void CmdRequestGrab(NetworkConnectionToClient sender = null)
        {
            if (!canBeGrabbed || holderNetId != 0 || sender == null || sender.identity == null) return;
            if ((sender.identity.transform.position - transform.position).sqrMagnitude > maxGrabRange * maxGrabRange) return;
            foreach (Grabbable other in ServerHeld) if (other.connectionToClient == sender) return; // one prop per player

            // Direction must be ClientToServer BEFORE the authority change so NetworkTransform resets its buffers.
            foreach (NetworkTransformBase t in _transforms) t.syncDirection = SyncDirection.ClientToServer;
            if (!netIdentity.AssignClientAuthority(sender))
            {
                ApplyHolderState();
                return;
            }

            holderNetId = sender.identity.netId;
            ServerHeld.Add(this);
            ApplyHolderState();
        }

        /// <summary>Holder (client) -> server: drop/throw with the state the holder simulated.</summary>
        [Command]
        public void CmdRelease(Vector3 pos, Quaternion rot, Vector3 vel, Vector3 angVel, NetworkConnectionToClient sender = null)
        {
            if (holderNetId == 0 || sender == null || sender != connectionToClient) return;

            ServerRelease();

            // Validate what the client sent; fall back to the server's own state for anything suspicious.
            bool posOk = IsFinite(pos) && (pos - transform.position).sqrMagnitude <= maxReleaseDrift * maxReleaseDrift;
            if (posOk) transform.position = pos;
            if (IsFinite(rot) && Mathf.Abs(Quaternion.Dot(rot, rot)) > 0.001f) transform.rotation = rot.normalized;
            Body.linearVelocity = IsFinite(vel) ? Vector3.ClampMagnitude(vel, maxReleaseSpeed) : Vector3.zero;
            Body.angularVelocity = IsFinite(angVel) ? Vector3.ClampMagnitude(angVel, maxReleaseSpeed) : Vector3.zero;
            Body.WakeUp();
        }

        [Server]
        private void ServerRelease()
        {
            if (holderNetId == 0) return;
            netIdentity.RemoveClientAuthority();
            holderNetId = 0;
            ServerHeld.Remove(this);
            ApplyHolderState(); // after RemoveClientAuthority: direction flips to ServerToClient, body becomes server-simulated
        }

        // Runs before NetworkManager.OnServerDisconnect destroys the connection's owned objects: hand the prop back first.
        private void ServerOnClientDisconnecting(NetworkConnectionToClient conn)
        {
            if (holderNetId != 0 && connectionToClient == conn) ServerRelease();
        }

        private static bool IsFinite(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);
        private static bool IsFinite(Quaternion q) => float.IsFinite(q.x) && float.IsFinite(q.y) && float.IsFinite(q.z) && float.IsFinite(q.w);
    }
}
