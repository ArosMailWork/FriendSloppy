// Grab feature - prop side. Put on a networked prop (NetworkIdentity + Rigidbody + NetworkTransformUnreliable ServerToClient, see .claude/features/grab.md).
// SERVER-AUTHORITATIVE: only the server simulates the prop. Every holder (several players at once) pulls the prop toward its own
// target with a damped spring applied at the point it grabbed, each capped by its lift strength; clients just show the result + a beam per holder.
// A prop the holders cannot lift is dragged along the floor at their slowed speed (ServerDrag).
// Throwing: one holder throws at once; several holders vote inside a short window (ThrowVote); too heavy = only a short push.
// To extend: subscribe to Grabbed / Released, tune the serialized fields, or change the force rule in ServerApplyHoldForces.
using System;
using System.Collections.Generic;
using FriendSloppy.PlayerFeatures;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.Grab
{
    [RequireComponent(typeof(Rigidbody))]
    public class Grabbable : NetworkBehaviour, IHandledProp, IRoomResettable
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
        [Tooltip("Hold distance in meters in front of the camera. 0 = use the grabber's default.")]
        [SerializeField] private float holdDistanceOverride;

        [Header("Strength (server)")]
        [Tooltip("How many kg ONE player can lift. A prop heavier than (holders x this x multiplier) cannot be lifted: it is dragged.")]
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

        [Header("Heavy props (server)")]
        [Tooltip("Normal walk speed of a holder (m/s); a loaded prop moves relative to it.")]
        [SerializeField] private float holderWalkSpeed = 5f;
        [Tooltip("Top speed of a lifted loaded prop toward a turned view, as a multiple of the holder's slowed walk speed.")]
        [SerializeField] private float liftFollowFactor = 2f;
        [Tooltip("Top speed of a dragged prop, as a multiple of the holder's slowed walk speed (above 1 so it catches up).")]
        [SerializeField] private float dragCatchUp = 1.25f;
        [Tooltip("How hard a dragged prop is pulled toward the hold point (1/s).")]
        [SerializeField] private float dragGain = 5f;
        [Tooltip("How fast a dragged prop changes its speed (m/s^2): no jerk when a helper joins.")]
        [SerializeField] private float dragAcceleration = 8f;
        [Tooltip("Turn rate (rad/s) of a dragged prop before the load slows it.")]
        [SerializeField] private float dragTurnRate = 4f;
        [Tooltip("How fast a dragged prop is pulled back upright (1/s).")]
        [SerializeField] private float uprightGain = 6f;
        [Tooltip("Lean (degrees) toward the direction of a drag at full speed.")]
        [SerializeField] private float dragLeanDegrees = 6f;
        [Tooltip("Obstacles up to this height (m), e.g. door sills, are climbed.")]
        [SerializeField] private float stepHeight = 0.2f;
        [Tooltip("Upward speed (m/s) while climbing such an obstacle.")]
        [SerializeField] private float stepLiftSpeed = 1.5f;
        [Tooltip("Speed (m/s) of the short push that replaces a throw of a prop too heavy to lift.")]
        [SerializeField] private float pushSpeed = 2f;

        [Header("Carried body (server, only staggered players/dummies)")]
        [Tooltip("On: a held body swings and spins less (the two values below replace the ones above).")]
        [SerializeField] private bool calmHeldBody = true;
        [Tooltip("Spin limit (rad/s) of a held body.")]
        [SerializeField] private float bodyMaxAngularSpeed = 2.5f;
        [Tooltip("Spin damping per second of a held body.")]
        [SerializeField] private float bodyAngularDamping = 10f;

        [Header("Release (server)")]
        [Tooltip("A holder lets go automatically when the grab point is this far (meters) from its target (stuck behind a wall).")]
        [SerializeField] private float breakDistance = 3.5f;
        [Tooltip("Seconds after grabbing in which the break distance is ignored.")]
        [SerializeField] private float breakGraceTime = 0.75f;
        [Tooltip("Throw speed (m/s) of a tap (charge 0) for a prop within the thrower's strength.")]
        [SerializeField] private float throwMinSpeed = 3f;
        [Tooltip("Throw speed (m/s) at full charge for a prop within the thrower's strength.")]
        [SerializeField] private float throwMaxSpeed = 16f;
        [Tooltip("Several holders: seconds after the first throw release in which the others' releases count together.")]
        [SerializeField] private float throwWindow = 0.5f;

        [Header("Beam (all clients)")]
        [Tooltip("Look and feel of the energy beam each holder gets (see GrabBeam).")]
        [SerializeField] private GrabBeam.Style beam = new GrabBeam.Style();

        private const float Gravity = 9.81f;
        private const float MinCommandInterval = 0.02f;   // server rate limit for CmdUpdateHold per player
        private const float MinRequestInterval = 0.1f;    // server rate limit for grab requests per player
        private const float StaleTargetSeconds = 1.5f;    // no update from the holder for this long -> let go
        private const float MaxHolderSpeed = 12f;         // a remote holder reports its own speed: trust it only this far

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
        /// <summary>Server release distance, also used by the beam to show stretching.</summary>
        public float BreakDistance => breakDistance;
        public bool IsDragged => CarryRules.IsDragged(Body.mass, holders.Count, HolderStrength);
        /// <summary>Kg one holder can lift.</summary>
        public float HolderStrength => playerStrength * strengthMultiplier;
        /// <summary>How long a joint throw waits for the other holders.</summary>
        public float ThrowWindow => throwWindow;

        public bool IsHeldBy(uint playerNetId)
        {
            for (int i = 0; i < holders.Count; i++) if (holders[i].playerNetId == playerNetId) return true;
            return false;
        }

        /// <summary>Server only: this player holds the prop now, or let go of / threw it less than graceSeconds ago.</summary>
        public bool IsHandledBy(uint playerNetId, float graceSeconds)
            => IsHeldBy(playerNetId) || (_releaseTimes.TryGetValue(playerNetId, out float at) && Time.time - at < graceSeconds);

        // Server only state per holder (never synced).
        private class ServerHold
        {
            public Vector3 target;
            public Vector3 follow; // the target the spring really pulls to: moves at a limited speed for heavy props
            public Transform body; // the holder's player
            public float startTime, lastUpdate, lastCommand;
            public bool released; // let go while its throw vote is pending: removed when the window resolves
            public IOwnerVelocity player;
        }

        // No static state here: domain reload is disabled, so statics would leak Time.time values and netIds into the next Play session.
        private readonly Dictionary<uint, float> _lastRequests = new Dictionary<uint, float>(); // server: rate limit per player
        private readonly Dictionary<uint, ServerHold> _serverHolds = new Dictionary<uint, ServerHold>();
        private readonly List<uint> _toRemove = new List<uint>();
        private readonly Dictionary<uint, float> _releaseTimes = new Dictionary<uint, float>(); // server: when each player let go
        private readonly Dictionary<uint, float> _lastVotes = new Dictionary<uint, float>(); // server: rate limit per player
        private readonly ThrowVote _vote = new ThrowVote(); // server

        // Per copy: beam + ignored collisions of every holder, reconciled against the SyncList each LateUpdate.
        private class HolderView
        {
            public GrabBeam beam;
            public Collider[] playerColliders;
            public Transform viewPoint;
        }
        private readonly Dictionary<uint, HolderView> _views = new Dictionary<uint, HolderView>();
        private readonly List<uint> _staleViews = new List<uint>();
        private Collider[] _colliders;
        private bool _appliedHeld;
        private IGrabGate _gate;
        private bool _isBody;      // a player/dummy (something that can be staggered)
        private uint _carrierId;   // server: who carries this body with E (0 = nobody)

        // Server, while dragged.
        private bool _dragging;
        private int _simHolders;
        private Vector3 _dragVelocity;   // horizontal
        private Vector3 _restUp;         // local axis that pointed up when the drag started
        private Vector3 _groundNormal;
        private float _bottom;           // lowest point of the colliders
        private bool _hasGround, _lowAhead, _wallAhead;

        private void Awake()
        {
            Body = GetComponent<Rigidbody>();
            _gate = GetComponent<IGrabGate>();
            _isBody = TryGetComponent(out IStaggerable _);
            _colliders = GetComponentsInChildren<Collider>();
        }

        // ---- lifecycle ----

        public override void OnStartServer() => ApplyBodyMode();
        public override void OnStartClient() => ApplyBodyMode();

        public override void OnStopServer() => ClearViews();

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
                    || IsKnockedDown(player)
                    || !_serverHolds.TryGetValue(h.playerNetId, out ServerHold hold) || Time.time - hold.lastUpdate > StaleTargetSeconds)
                    _toRemove.Add(h.playerNetId);
            }
            foreach (uint id in _toRemove) ServerRemoveHolder(id);

            if (_vote.IsDue(Time.time, holders.Count)) ServerResolveVote();
        }

        private void FixedUpdate()
        {
            if (!isServer || holders.Count == 0) return;
            ServerApplyHoldForces();
        }

        // Each holder: damped spring at its anchor point toward its target; the spring part is capped by the holder's strength.
        // The prop's mass is split between holders so n holders feel as stiff as one; gravity stays on.
        // A loaded prop's target moves at a limited speed, and a prop too heavy to lift is dragged instead.
        [Server]
        private void ServerApplyHoldForces()
        {
            int n = holders.Count;
            float effectiveMass = Body.mass / n;
            float k = effectiveMass * spring;                                   // N/m
            float c = 2f * dampingRatio * effectiveMass * Mathf.Sqrt(spring);   // N*s/m
            float maxSpringForce = HolderStrength * Gravity;
            float speed = _isBody ? 1f : CarryRules.SpeedMultiplier(Body.mass, n);
            float followStep = holderWalkSpeed * speed * liftFollowFactor * Time.fixedDeltaTime;
            bool dragged = !_isBody && IsDragged;

            // A helper joined or left: start again from where the prop is, so nothing jumps.
            bool recount = n != _simHolders;
            _simHolders = n;
            foreach (Holder h in holders)
            {
                if (!_serverHolds.TryGetValue(h.playerNetId, out ServerHold hold)) continue;
                if (recount) hold.follow = transform.TransformPoint(h.anchorLocal);
                hold.follow = speed < 1f ? Vector3.MoveTowards(hold.follow, hold.target, followStep) : hold.target;
            }

            if (dragged)
            {
                ServerDrag(speed);
                return;
            }
            _dragging = false;

            _toRemove.Clear();
            for (int i = 0; i < n; i++)
            {
                Holder h = holders[i];
                if (!_serverHolds.TryGetValue(h.playerNetId, out ServerHold hold)) continue;

                Vector3 anchor = transform.TransformPoint(h.anchorLocal);
                Vector3 error = hold.follow - anchor;
                if (Time.time - hold.startTime > breakGraceTime && error.magnitude > breakDistance)
                {
                    _toRemove.Add(h.playerNetId);
                    continue;
                }

                Vector3 holderVelocity = hold.player != null ? Vector3.ClampMagnitude(hold.player.OwnerVelocity, MaxHolderSpeed) : Vector3.zero;
                Vector3 springForce = Vector3.ClampMagnitude(k * error, maxSpringForce);
                Vector3 damping = -c * (Body.GetPointVelocity(anchor) - holderVelocity);
                Body.AddForceAtPosition(springForce + damping, anchor, ForceMode.Force);
            }

            ServerDampSpin();

            foreach (uint id in _toRemove) ServerRemoveHolder(id);
        }

        // Too heavy to lift: the velocity is set directly (along the ground under it), gravity stays, the prop is kept nearly
        // upright and turns its grabbed side toward the holders. Lagging never breaks the hold, only real separation does.
        [Server]
        private void ServerDrag(float speed)
        {
            if (!_dragging)
            {
                _dragging = true;
                _dragVelocity = Vector3.ProjectOnPlane(Body.linearVelocity, Vector3.up);
                _restUp = transform.InverseTransformDirection(Vector3.up);
                _hasGround = _lowAhead = _wallAhead = false;
            }

            Vector3 centre = Body.worldCenterOfMass;
            Vector3 pull = Vector3.zero;
            float yaw = 0f;
            int count = 0;
            _toRemove.Clear();
            foreach (Holder h in holders)
            {
                if (!_serverHolds.TryGetValue(h.playerNetId, out ServerHold hold) || hold.body == null) continue;

                Vector3 anchor = transform.TransformPoint(h.anchorLocal);
                if (Time.time - hold.startTime > breakGraceTime && (hold.body.position - anchor).sqrMagnitude > maxGrabRange * maxGrabRange)
                {
                    _toRemove.Add(h.playerNetId);
                    continue;
                }

                pull += Vector3.ProjectOnPlane(hold.target - anchor, Vector3.up);
                yaw += Vector3.SignedAngle(Vector3.ProjectOnPlane(anchor - centre, Vector3.up),
                    Vector3.ProjectOnPlane(hold.target - centre, Vector3.up), Vector3.up);
                count++;
            }

            if (count > 0)
            {
                pull /= count;
                yaw /= count;
            }

            float maxSpeed = holderWalkSpeed * speed * dragCatchUp;
            Vector3 wanted = Vector3.ClampMagnitude(pull * dragGain, maxSpeed);
            _dragVelocity = Vector3.ClampMagnitude(
                Vector3.MoveTowards(_dragVelocity, wanted, dragAcceleration * Time.fixedDeltaTime), maxSpeed);

            Vector3 velocity = _hasGround
                ? Vector3.ProjectOnPlane(_dragVelocity, _groundNormal).normalized * _dragVelocity.magnitude
                : new Vector3(_dragVelocity.x, Body.linearVelocity.y, _dragVelocity.z);
            if (_lowAhead && !_wallAhead) velocity.y = Mathf.Max(velocity.y, stepLiftSpeed); // a sill, not a wall
            Body.linearVelocity = velocity;

            Vector3 up = _hasGround ? _groundNormal : Vector3.up;
            float lean = dragLeanDegrees * _dragVelocity.magnitude / Mathf.Max(holderWalkSpeed, 0.01f);
            Vector3 wantedUp = Quaternion.AngleAxis(lean, Vector3.Cross(up, _dragVelocity)) * up;
            float turn = dragTurnRate * speed;
            Vector3 spin = Vector3.Cross(transform.TransformDirection(_restUp), wantedUp) * uprightGain
                           + Vector3.up * Mathf.Clamp(yaw * Mathf.Deg2Rad * dragGain, -turn, turn);
            Body.angularVelocity = Vector3.ClampMagnitude(spin, maxAngularSpeed);

            // Collected again by OnCollisionStay during the coming physics step.
            _hasGround = _lowAhead = _wallAhead = false;
            _bottom = float.MaxValue;
            foreach (Collider part in _colliders)
                if (part != null && !part.isTrigger) _bottom = Mathf.Min(_bottom, part.bounds.min.y);

            foreach (uint id in _toRemove) ServerRemoveHolder(id);
        }

        private void OnCollisionStay(Collision collision)
        {
            if (!_dragging || !isServer) return;

            for (int i = 0; i < collision.contactCount; i++)
            {
                ContactPoint contact = collision.GetContact(i);
                float against = Vector3.Dot(contact.normal, _dragVelocity.normalized);
                if (contact.normal.y > 0.5f)
                {
                    // Of several floors (flat one and ramp) take the one facing the movement most.
                    if (!_hasGround || against < Vector3.Dot(_groundNormal, _dragVelocity.normalized)) _groundNormal = contact.normal;
                    _hasGround = true;
                }
                else if (against < -0.5f)
                {
                    if (contact.point.y > _bottom + stepHeight) _wallAhead = true;
                    else _lowAhead = true;
                }
            }
        }

        private void ServerDampSpin()
        {
            bool calm = calmHeldBody && _isBody;
            Vector3 spin = Body.angularVelocity * Mathf.Clamp01(1f - (calm ? bodyAngularDamping : angularDamping) * Time.fixedDeltaTime);
            Body.angularVelocity = Vector3.ClampMagnitude(spin, calm ? bodyMaxAngularSpeed : maxAngularSpeed);
        }

        /// <summary>Server only: everybody lets go (room reset).</summary>
        [Server]
        public void ServerOnRoomReset()
        {
            while (holders.Count > 0) ServerRemoveHolder(holders[holders.Count - 1].playerNetId);
            _vote.Clear();
        }

        [Server]
        private void ServerRemoveHolder(uint playerNetId)
        {
            for (int i = 0; i < holders.Count; i++)
            {
                if (holders[i].playerNetId != playerNetId) continue;
                holders.RemoveAt(i);
                _releaseTimes[playerNetId] = Time.time;
                break;
            }
            _serverHolds.Remove(playerNetId);
            if (_carrierId == playerNetId) _carrierId = 0;
            _vote.Remove(playerNetId);
            if (holders.Count == 0)
            {
                _gate?.ServerHeldChanged(false);
                _dragging = false;
                _simHolders = 0;
            }
        }

        // ---- commands (holder client -> server) ----

        /// <summary>Ask to hold the prop at a point of its surface (anchor in the prop's local space).</summary>
        [Command(requiresAuthority = false)]
        public void CmdRequestGrab(Vector3 anchorLocal, NetworkConnectionToClient sender = null)
            => ServerTryHold(anchorLocal, false, sender);

        /// <summary>Ask to pick up a staggered player/dummy like an item: the only holder until released.</summary>
        [Command(requiresAuthority = false)]
        public void CmdRequestCarry(Vector3 anchorLocal, NetworkConnectionToClient sender = null)
        {
            if (_isBody) ServerTryHold(anchorLocal, true, sender);
        }

        [Server]
        private void ServerTryHold(Vector3 anchorLocal, bool carry, NetworkConnectionToClient sender)
        {
            if (!CanBeGrabbed || sender == null || sender.identity == null || !IsFinite(anchorLocal)) return;
            NetworkIdentity player = sender.identity;
            if (player == netIdentity || IsKnockedDown(player)) return; // nobody grabs themselves or while staggered
            if (player.TryGetComponent(out PlayerFeatureHost host) && host.Context.IsActionBlocked) return; // e.g. handcuffed
            uint id = player.netId;

            // Pressed again before the pending throw resolved: keep the hold instead of dropping it then.
            if (_serverHolds.TryGetValue(id, out ServerHold current)) current.released = false;
            if (!CarryRules.CanJoin(holders.Count, maxHolders, _carrierId != 0, carry) || IsHeldBy(id)) return;
            if (_lastRequests.TryGetValue(id, out float last) && Time.time - last < MinRequestInterval) return;
            _lastRequests[id] = Time.time;
            if (ServerIsHoldingAny(id)) return; // one prop per player

            Vector3 anchorWorld = transform.TransformPoint(anchorLocal);
            if ((player.transform.position - anchorWorld).sqrMagnitude > maxGrabRange * maxGrabRange) return;
            if (!AnchorIsOnProp(anchorWorld)) return;

            holders.Add(new Holder { playerNetId = id, anchorLocal = anchorLocal });
            _serverHolds[id] = new ServerHold
            {
                target = anchorWorld, follow = anchorWorld, body = player.transform, startTime = Time.time, lastUpdate = Time.time, lastCommand = Time.time,
                player = player.GetComponent<IOwnerVelocity>(),
            };
            if (carry) _carrierId = id;
            if (holders.Count == 1) _gate?.ServerHeldChanged(true);
            Body.WakeUp();
        }

        // A player is grabbable exactly while staggered (their IGrabGate): such a player cannot hold anything.
        private static bool IsKnockedDown(NetworkIdentity player) => player.TryGetComponent(out IGrabGate gate) && gate.CanBeGrabbed;

        // Looks at the live spawned objects (not a cached list), so it can never go stale.
        private static bool ServerIsHoldingAny(uint playerNetId)
        {
            foreach (NetworkIdentity identity in NetworkServer.spawned.Values)
                foreach (NetworkBehaviour behaviour in identity.NetworkBehaviours)
                    if (behaviour is Grabbable prop && prop.IsHeldBy(playerNetId)) return true;
            return false;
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

        /// <summary>
        /// Holder -> server: let go (also used for blocked player, UI layer, ...). keepVote = the grab button was released:
        /// a pending throw vote still counts and the holder is removed when the window resolves.
        /// </summary>
        [Command(requiresAuthority = false)]
        public void CmdRelease(bool keepVote, NetworkConnectionToClient sender = null)
        {
            if (sender == null || sender.identity == null || !IsHeldBy(sender.identity.netId)) return;
            uint id = sender.identity.netId;
            if (keepVote && _vote.HasVoted(id) && _serverHolds.TryGetValue(id, out ServerHold hold)) hold.released = true;
            else ServerRemoveHolder(id);
        }

        /// <summary>
        /// Holder -> server: the throw key was released. A single strong-enough holder throws at once; with several holders it is a
        /// vote (see ThrowVote). Too heavy for the current holders: the throw is only a short push.
        /// </summary>
        [Command(requiresAuthority = false)]
        public void CmdThrow(Vector3 direction, float charge, NetworkConnectionToClient sender = null)
        {
            if (sender == null || sender.identity == null || !IsHeldBy(sender.identity.netId)) return;
            uint id = sender.identity.netId;
            bool valid = IsFinite(direction) && float.IsFinite(charge) && direction.sqrMagnitude >= 0.0001f;
            charge = Mathf.Clamp01(charge);

            if (holders.Count == 1)
            {
                bool dragged = IsDragged;
                ServerRemoveHolder(id); // always let go, even when the data is bad
                if (valid) ServerLaunch(direction.normalized, charge, dragged, 1);
                return;
            }

            if (_vote.HasVoted(id)) return; // one vote per window
            bool tooSoon = _lastVotes.TryGetValue(id, out float last) && Time.time - last < MinRequestInterval;
            _lastVotes[id] = Time.time;
            if (!valid || tooSoon || !_vote.Add(id, direction, charge, Time.time, throwWindow))
                TargetThrowFailed(sender);
        }

        // The voters' strength decides; a successful throw releases every holder, or their springs would fight it.
        [Server]
        private void ServerResolveVote()
        {
            bool dragged = IsDragged;
            int count = holders.Count;
            // Liftable: the voters must be able to carry it. Dragged anyway: any vote counts, for a short push.
            bool thrown = _vote.TryResolve(dragged ? float.MaxValue : HolderStrength, Body.mass, out Vector3 direction, out float charge);
            for (int i = holders.Count - 1; i >= 0; i--)
            {
                uint id = holders[i].playerNetId;
                bool released = _serverHolds.TryGetValue(id, out ServerHold hold) && hold.released;
                if (thrown || released) ServerRemoveHolder(id);
                else if (_vote.HasVoted(id) && NetworkServer.spawned.TryGetValue(id, out NetworkIdentity player)) TargetThrowFailed(player.connectionToClient);
            }
            _vote.Clear();
            if (thrown) ServerLaunch(direction, charge, dragged, count);
        }

        // direction is at most 1 long: shorter = weaker. The share per holder slows the throw; bodies are not affected.
        [Server]
        private void ServerLaunch(Vector3 direction, float charge, bool dragged, int count)
        {
            float speed = Mathf.Lerp(throwMinSpeed, throwMaxSpeed, charge);
            if (!_isBody) speed = dragged ? pushSpeed : speed * CarryRules.SpeedMultiplier(Body.mass, count);
            Body.AddForce(direction * speed, ForceMode.VelocityChange);
            Body.WakeUp();
        }

        // Server -> a voter: nothing was thrown, you still hold the prop and may charge again.
        [TargetRpc]
        private void TargetThrowFailed(NetworkConnectionToClient target)
        {
            if (PlayerGrabber.Local != null) PlayerGrabber.Local.OnThrowFailed(this);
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
                if (isClient && view.beam == null && view.viewPoint != null)
                    view.beam = GrabBeam.Create(this, view.viewPoint, h.anchorLocal, beam);
            }
        }

        private static Transform FindViewPoint(NetworkIdentity player)
        {
            var host = player.GetComponent<FriendSloppy.PlayerFeatures.PlayerFeatureHost>();
            return host != null && host.Context.ViewPoint != null ? host.Context.ViewPoint : player.transform;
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
