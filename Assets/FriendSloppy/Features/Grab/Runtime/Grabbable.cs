// Grab feature - prop side. Put on a networked prop (NetworkIdentity + Rigidbody + NetworkTransformUnreliable ServerToClient, see .claude/features/grab.md).
// SERVER-AUTHORITATIVE: only the server simulates the prop. Every holder (several players at once) pulls the prop toward its own
// target with a damped spring applied at the point it grabbed, each capped by its lift strength; clients just show the result + a beam per holder.
// To extend: subscribe to Grabbed / Released, tune the serialized fields, or change the force rule in ServerApplyHoldForces.
using System;
using System.Collections.Generic;
using FriendSloppy.PlayerFeatures;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.Grab
{
    [RequireComponent(typeof(Rigidbody))]
    public class Grabbable : NetworkBehaviour
    {
        /// <summary>One holder: the player's netId and where on the prop (local space) the ray hit.</summary>
        public struct Holder
        {
            public uint playerNetId;
            public Vector3 anchorLocal;
        }

        [Header("Rules")]
        [Tooltip("Master switch: false = nobody can pick this prop up.")]
        [SerializeField] private bool canBeGrabbed = true;
        [Tooltip("true = this script makes the body server-simulated (clients kinematic): right for props. Turn off when something else owns the body's authority, e.g. a staggered player.")]
        [SerializeField] private bool manageBodyMode = true;
        [Tooltip("Server check: a player must be within this many meters of the prop to grab it, and every hold target must be within this many meters of the player.")]
        [SerializeField] private float maxGrabRange = 6f;
        [Tooltip("How many players may hold this prop at once.")]
        [SerializeField] private int maxHolders = 4;
        [Tooltip("Hold distance in meters in front of the camera. 0 = use the grabber's default (distance where the ray hit).")]
        [SerializeField] private float holdDistanceOverride;

        [Header("Strength (server)")]
        [Tooltip("How many kg ONE player can lift. A prop heavier than (holders x this x multiplier) cannot be lifted: it drags/sags.")]
        [SerializeField] private float playerStrength = 45f;
        [Tooltip("Per-prop multiplier on every holder's strength: 1 = normal, below 1 = slippery/awkward, above 1 = easy to hold.")]
        [SerializeField] private float strengthMultiplier = 1f;
        [Tooltip("Pull toward the hold point (1/s^2, mass independent). Higher = stiffer.")]
        [SerializeField] private float spring = 80f;
        [Tooltip("1 = no bounce, lower = bouncier.")]
        [SerializeField] private float dampingRatio = 1f;
        [Tooltip("Prop spin limit (rad/s) while held.")]
        [SerializeField] private float maxAngularSpeed = 8f;
        [Tooltip("Spin damping per second while held (0 = none, 5 = strong).")]
        [SerializeField] private float angularDamping = 4f;

        [Header("Release (server)")]
        [Tooltip("A holder lets go automatically when the grab point is this far (meters) from its target (stuck behind a wall).")]
        [SerializeField] private float breakDistance = 3.5f;
        [Tooltip("Seconds after grabbing in which the break distance is ignored.")]
        [SerializeField] private float breakGraceTime = 0.75f;
        [Tooltip("Throw speed (m/s) of a tap (charge 0) for a prop within the thrower's strength.")]
        [SerializeField] private float throwMinSpeed = 3f;
        [Tooltip("Throw speed (m/s) at full charge for a prop within the thrower's strength.")]
        [SerializeField] private float throwMaxSpeed = 16f;
        [Tooltip("Heaviest props are never thrown with less than this fraction of the speed.")]
        [SerializeField] private float minThrowScale = 0.1f;

        [Header("Beam (all clients)")]
        [Tooltip("Material of the grab beam. Empty = Sprites/Default.")]
        [SerializeField] private Material beamMaterial;
        [SerializeField] private float beamWidth = 0.025f;
        [Tooltip("Where the beam starts, relative to the holder's view point (right, up, forward) in meters: roughly the right hand.")]
        [SerializeField] private Vector3 beamOriginOffset = new Vector3(0.25f, -0.25f, 0.35f);
        [Tooltip("How much the beam droops in the middle, as a fraction of its length (0 = straight).")]
        [SerializeField] private float beamSag = 0.06f;

        private const float Gravity = 9.81f;
        private const int BeamPoints = 10;
        private const float MinCommandInterval = 0.02f;   // server rate limit for CmdUpdateHold per player
        private const float MinRequestInterval = 0.1f;    // server rate limit for grab requests per player
        private const float StaleTargetSeconds = 1.5f;    // no update from the holder for this long -> let go

        private readonly SyncList<Holder> holders = new SyncList<Holder>();

        /// <summary>Raised on every copy when the prop becomes held / is dropped (hook up SFX here).</summary>
        public event Action<Grabbable> Grabbed;
        public event Action<Grabbable> Released;

        public Rigidbody Body { get; private set; }
        public bool IsHeld => holders.Count > 0;
        public int HolderCount => holders.Count;
        public float HoldDistanceOverride => holdDistanceOverride;
        /// <summary>Master switch AND the optional <see cref="IGrabGate"/> next to it (e.g. "only while staggered"). Same answer on every copy.</summary>
        public bool CanBeGrabbed => canBeGrabbed && (_gate == null || _gate.CanBeGrabbed);
        /// <summary>Total kg the current holders can lift (computed identically on every copy).</summary>
        public float LiftCapacity => holders.Count * playerStrength * strengthMultiplier;
        public bool IsTooHeavy => holders.Count > 0 && Body.mass > LiftCapacity;

        public bool IsHeldBy(uint playerNetId)
        {
            for (int i = 0; i < holders.Count; i++) if (holders[i].playerNetId == playerNetId) return true;
            return false;
        }

        // Server only state per holder (never synced).
        private class ServerHold
        {
            public Vector3 target;
            public float startTime, lastUpdate, lastCommand;
            public Rigidbody playerBody;
        }

        private static readonly HashSet<Grabbable> ServerHeld = new HashSet<Grabbable>();   // server: props with holders
        private static readonly Dictionary<uint, float> LastRequest = new Dictionary<uint, float>(); // server: rate limit per player
        private readonly Dictionary<uint, ServerHold> _serverHolds = new Dictionary<uint, ServerHold>();
        private readonly List<uint> _toRemove = new List<uint>();

        // Per copy: beam + ignored collisions of every holder, reconciled against the SyncList each LateUpdate.
        private class HolderView
        {
            public LineRenderer beam;
            public Collider[] playerColliders;
            public Transform viewPoint;
        }
        private readonly Dictionary<uint, HolderView> _views = new Dictionary<uint, HolderView>();
        private readonly List<uint> _staleViews = new List<uint>();
        private Collider[] _colliders;
        private bool _appliedHeld;
        private IGrabGate _gate;

        private void Awake()
        {
            Body = GetComponent<Rigidbody>();
            _gate = GetComponent<IGrabGate>();
            _colliders = GetComponentsInChildren<Collider>();
        }

        // ---- lifecycle ----

        public override void OnStartServer() => ApplyBodyMode();
        public override void OnStartClient() => ApplyBodyMode();

        public override void OnStopServer()
        {
            ServerHeld.Remove(this);
            ClearViews();
        }

        public override void OnStopClient() => ClearViews();

        private void OnDestroy() => ClearViews();

        // Only the server simulates; clients show what NetworkTransform delivers.
        private void ApplyBodyMode()
        {
            if (!manageBodyMode) return;
            Body.isKinematic = !isServer;
            Body.interpolation = isServer ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;
        }

        // ---- server simulation ----

        private void Update()
        {
            if (!isServer || holders.Count == 0) return;

            // Server: the gate closed (e.g. the staggered player got up): everybody lets go.
            if (!CanBeGrabbed)
            {
                while (holders.Count > 0) ServerRemoveHolder(holders[holders.Count - 1].playerNetId);
                return;
            }

            // Server: drop holders whose player is gone (death/despawn/disconnect) or went silent.
            _toRemove.Clear();
            foreach (Holder h in holders)
            {
                if (!NetworkServer.spawned.TryGetValue(h.playerNetId, out NetworkIdentity player) || player == null || player.connectionToClient == null
                    || !_serverHolds.TryGetValue(h.playerNetId, out ServerHold hold) || Time.time - hold.lastUpdate > StaleTargetSeconds)
                    _toRemove.Add(h.playerNetId);
            }
            foreach (uint id in _toRemove) ServerRemoveHolder(id);
        }

        private void FixedUpdate()
        {
            if (!isServer || holders.Count == 0) return;
            ServerApplyHoldForces();
        }

        // Each holder: damped spring at its anchor point toward its target; the spring part is capped by the holder's strength.
        // The prop's mass is split between holders so n holders feel as stiff as one; gravity stays on.
        [Server]
        private void ServerApplyHoldForces()
        {
            int n = holders.Count;
            float effectiveMass = Body.mass / n;
            float k = effectiveMass * spring;                                   // N/m
            float c = 2f * dampingRatio * effectiveMass * Mathf.Sqrt(spring);   // N*s/m
            float maxSpringForce = playerStrength * strengthMultiplier * Gravity;

            _toRemove.Clear();
            for (int i = 0; i < n; i++)
            {
                Holder h = holders[i];
                if (!_serverHolds.TryGetValue(h.playerNetId, out ServerHold hold)) continue;

                Vector3 anchor = transform.TransformPoint(h.anchorLocal);
                Vector3 error = hold.target - anchor;
                if (Time.time - hold.startTime > breakGraceTime && error.magnitude > breakDistance)
                {
                    _toRemove.Add(h.playerNetId);
                    continue;
                }

                Vector3 holderVelocity = hold.playerBody != null ? hold.playerBody.linearVelocity : Vector3.zero;
                Vector3 springForce = Vector3.ClampMagnitude(k * error, maxSpringForce);
                Vector3 damping = -c * (Body.GetPointVelocity(anchor) - holderVelocity);
                Body.AddForceAtPosition(springForce + damping, anchor, ForceMode.Force);
            }

            Vector3 spin = Body.angularVelocity * Mathf.Clamp01(1f - angularDamping * Time.fixedDeltaTime);
            Body.angularVelocity = Vector3.ClampMagnitude(spin, maxAngularSpeed);

            foreach (uint id in _toRemove) ServerRemoveHolder(id);
        }

        [Server]
        private void ServerRemoveHolder(uint playerNetId)
        {
            for (int i = 0; i < holders.Count; i++)
            {
                if (holders[i].playerNetId != playerNetId) continue;
                holders.RemoveAt(i);
                break;
            }
            _serverHolds.Remove(playerNetId);
            if (holders.Count == 0)
            {
                ServerHeld.Remove(this);
                _gate?.ServerHeldChanged(false);
            }
        }

        // ---- commands (holder client -> server) ----

        /// <summary>Ask to hold the prop at a point of its surface (anchor in the prop's local space).</summary>
        [Command(requiresAuthority = false)]
        public void CmdRequestGrab(Vector3 anchorLocal, NetworkConnectionToClient sender = null)
        {
            if (!CanBeGrabbed || sender == null || sender.identity == null || !IsFinite(anchorLocal)) return;
            NetworkIdentity player = sender.identity;
            if (player == netIdentity) return; // nobody grabs themselves
            uint id = player.netId;

            if (holders.Count >= maxHolders || IsHeldBy(id)) return;
            if (LastRequest.TryGetValue(id, out float last) && Time.time - last < MinRequestInterval) return;
            LastRequest[id] = Time.time;
            foreach (Grabbable other in ServerHeld) if (other.IsHeldBy(id)) return; // one prop per player

            Vector3 anchorWorld = transform.TransformPoint(anchorLocal);
            if ((player.transform.position - anchorWorld).sqrMagnitude > maxGrabRange * maxGrabRange) return;
            if (!AnchorIsOnProp(anchorWorld)) return;

            holders.Add(new Holder { playerNetId = id, anchorLocal = anchorLocal });
            _serverHolds[id] = new ServerHold
            {
                target = anchorWorld, startTime = Time.time, lastUpdate = Time.time, lastCommand = Time.time,
                playerBody = player.GetComponent<Rigidbody>(),
            };
            ServerHeld.Add(this);
            if (holders.Count == 1) _gate?.ServerHeldChanged(true);
            Body.WakeUp();
        }

        /// <summary>Holder -> server, ~20x per second: where the holder wants the grab point to be (world space).</summary>
        [Command(requiresAuthority = false, channel = Channels.Unreliable)]
        public void CmdUpdateHold(Vector3 targetWorld, NetworkConnectionToClient sender = null)
        {
            if (sender == null || sender.identity == null || !IsFinite(targetWorld)) return;
            if (!_serverHolds.TryGetValue(sender.identity.netId, out ServerHold hold)) return;
            if (Time.time - hold.lastCommand < MinCommandInterval) return;
            if ((targetWorld - sender.identity.transform.position).sqrMagnitude > maxGrabRange * maxGrabRange) return;

            hold.lastCommand = Time.time;
            hold.lastUpdate = Time.time;
            hold.target = targetWorld;
        }

        /// <summary>Holder -> server: let go (also used for blocked player, UI layer, ...).</summary>
        [Command(requiresAuthority = false)]
        public void CmdRelease(NetworkConnectionToClient sender = null)
        {
            if (sender == null || sender.identity == null || !IsHeldBy(sender.identity.netId)) return;
            ServerRemoveHolder(sender.identity.netId);
        }

        /// <summary>Holder -> server: let go and throw along direction. charge 0..1 (tap = small throw); heavy props fly slower.</summary>
        [Command(requiresAuthority = false)]
        public void CmdThrow(Vector3 direction, float charge, NetworkConnectionToClient sender = null)
        {
            if (sender == null || sender.identity == null || !IsHeldBy(sender.identity.netId)) return;
            uint id = sender.identity.netId;
            ServerRemoveHolder(id); // always let go, even when the data below is bad
            if (!IsFinite(direction) || !float.IsFinite(charge) || direction.sqrMagnitude < 0.0001f) return;

            charge = Mathf.Clamp01(charge);
            float strengthScale = Mathf.Clamp(playerStrength * strengthMultiplier / Mathf.Max(Body.mass, 0.0001f), minThrowScale, 1f);
            float speed = Mathf.Lerp(throwMinSpeed, throwMaxSpeed, charge) * strengthScale;
            Body.AddForce(direction.normalized * speed, ForceMode.VelocityChange);
            Body.WakeUp();
        }

        // Anchor must be on/near the prop so a client cannot grab a far point and drag it around like a lever.
        private bool AnchorIsOnProp(Vector3 anchorWorld)
        {
            foreach (Collider col in _colliders)
                if (col != null && (col.ClosestPoint(anchorWorld) - anchorWorld).sqrMagnitude < 0.25f * 0.25f) return true;
            return false;
        }

        // ---- all copies: beams, ignored collisions, events ----

        private void LateUpdate()
        {
            if (holders.Count == 0 && _views.Count == 0 && !_appliedHeld) return;
            Reconcile();
        }

        private void Reconcile()
        {
            bool held = holders.Count > 0;
            if (held != _appliedHeld)
            {
                _appliedHeld = held;
                if (held) Grabbed?.Invoke(this);
                else Released?.Invoke(this);
            }

            _staleViews.Clear();
            foreach (KeyValuePair<uint, HolderView> pair in _views)
                if (!IsHeldBy(pair.Key)) _staleViews.Add(pair.Key);
            foreach (uint id in _staleViews) RemoveView(id);

            Dictionary<uint, NetworkIdentity> spawned = NetworkServer.active ? NetworkServer.spawned : NetworkClient.spawned;
            for (int i = 0; i < holders.Count; i++)
            {
                Holder h = holders[i];
                if (!_views.TryGetValue(h.playerNetId, out HolderView view))
                {
                    // Holder's player may not be spawned on this copy yet (late join): retry next frame.
                    if (!spawned.TryGetValue(h.playerNetId, out NetworkIdentity player) || player == null) continue;
                    view = new HolderView { playerColliders = player.GetComponentsInChildren<Collider>(), viewPoint = FindViewPoint(player) };
                    SetIgnore(view.playerColliders, true); // held prop must not push the player (any copy simulating one of them)
                    _views[h.playerNetId] = view;
                }
                if (isClient) UpdateBeam(view, h);
            }
        }

        private static Transform FindViewPoint(NetworkIdentity player)
        {
            var host = player.GetComponent<FriendSloppy.PlayerFeatures.PlayerFeatureHost>();
            return host != null && host.Context.ViewPoint != null ? host.Context.ViewPoint : player.transform;
        }

        private void UpdateBeam(HolderView view, Holder h)
        {
            if (view.viewPoint == null) return;
            if (view.beam == null) view.beam = CreateBeam();

            Vector3 start = view.viewPoint.TransformPoint(beamOriginOffset);
            Vector3 end = transform.TransformPoint(h.anchorLocal);
            Vector3 control = (start + end) * 0.5f + Vector3.down * ((end - start).magnitude * beamSag);
            for (int p = 0; p < BeamPoints; p++)
            {
                float t = p / (BeamPoints - 1f);
                view.beam.SetPosition(p, Vector3.Lerp(Vector3.Lerp(start, control, t), Vector3.Lerp(control, end, t), t)); // quadratic curve
            }
        }

        private LineRenderer CreateBeam()
        {
            var go = new GameObject("GrabBeam");
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = BeamPoints;
            line.startWidth = line.endWidth = beamWidth;
            line.numCapVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.sharedMaterial = beamMaterial != null ? beamMaterial : new Material(Shader.Find("Sprites/Default"));
            return line;
        }

        private void RemoveView(uint playerNetId)
        {
            if (!_views.TryGetValue(playerNetId, out HolderView view)) return;
            _views.Remove(playerNetId);
            SetIgnore(view.playerColliders, false);
            if (view.beam != null) Destroy(view.beam.gameObject);
        }

        private void ClearViews()
        {
            _staleViews.Clear();
            _staleViews.AddRange(_views.Keys);
            foreach (uint id in _staleViews) RemoveView(id);
        }

        private void SetIgnore(Collider[] playerColliders, bool ignore)
        {
            foreach (Collider propCollider in _colliders)
            {
                if (propCollider == null) continue;
                foreach (Collider playerCollider in playerColliders)
                    if (playerCollider != null) Physics.IgnoreCollision(propCollider, playerCollider, ignore);
            }
        }

        private static bool IsFinite(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);
    }
}
