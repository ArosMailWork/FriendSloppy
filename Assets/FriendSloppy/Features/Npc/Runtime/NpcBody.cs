// Npc feature: base of every NPC. Server: NavMeshAgent movement, hearing, stagger (tumbles like a dummy, gets up by StaggerRecovery,
// walks on from the nearest NavMesh point). Clients follow through NetworkTransform. A standing NPC passes through players and resting
// props, so it shoves nothing and blocks no door. New NPC kind = derive, override Think / Hear / OnGotUp.
using System.Collections.Generic;
using FriendSloppy.Audio;
using FriendSloppy.PlayerFeatures;
using Mirror;
using UnityEngine;
using UnityEngine.AI;

namespace FriendSloppy.Features.Npc
{
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider), typeof(NavMeshAgent))]
    public abstract class NpcBody : NetworkBehaviour, IStaggerable, IGrabGate, ISwapTarget, IBatVictim
    {
        private const float PassRadius = 2.5f; // things closer than this are checked for pass-through

        [SerializeField] protected NpcSettings settings;

        [SyncVar(hook = nameof(OnStaggeredChanged))] private bool _staggered;

        public bool IsStaggered => _staggered;
        /// <summary>Server: somebody carries or drags the body.</summary>
        protected bool IsHeld => _held;
        public bool CanBeGrabbed => _staggered;
        /// <summary>Server: standing on the NavMesh (not down, not getting up).</summary>
        public bool CanTeleport => !_staggered && !_righting && _agent && _agent.enabled && _agent.isOnNavMesh;

        private NavMeshAgent _agent;
        private Rigidbody _rb;
        private CapsuleCollider _collider;
        private bool _held, _righting;
        private ITieable _tie; // null = this kind cannot be tied
        private Quaternion _upright;
        private float _endTime, _lastHeldTime = float.NegativeInfinity, _nextThink;
        private Vector3 _lastGood; // last NavMesh point stood on
        private readonly GroundContact _ground = new GroundContact();
        private readonly HashSet<Collider> _passed = new HashSet<Collider>();
        private static readonly Collider[] Near = new Collider[64];

        protected virtual void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _rb = GetComponent<Rigidbody>();
            _collider = GetComponent<CapsuleCollider>();
            _tie = GetComponent<ITieable>();
        }

        public override void OnStartServer()
        {
            GameSfx.Played += OnSound;
            NpcNoise.Emitted += OnNoise;
            _lastGood = transform.position;
            _nextThink = Time.time + Random.value * settings.thinkInterval; // spread the NPCs over frames
            if (!NpcNavMesh.Instance)
            {
                Debug.LogWarning("[Npc] No NpcNavMesh in the scene: NPCs stand still.");
                return;
            }

            NpcNavMesh.Instance.EnsureBuilt();
            Stand();
        }

        public override void OnStopServer()
        {
            GameSfx.Played -= OnSound;
            NpcNoise.Emitted -= OnNoise;
        }

        public override void OnStartClient()
        {
            if (!isServer) _rb.isKinematic = true;
        }

        // ---- brain (server) ----

        /// <summary>Server, every thinkInterval while standing: decide and move.</summary>
        protected abstract void Think();
        /// <summary>Server: a noise somewhere (any distance).</summary>
        protected virtual void Hear(Vector3 position, NoiseKind kind) { }
        /// <summary>Server: just got up from a stagger.</summary>
        protected virtual void OnGotUp() { }

        protected void MoveTo(Vector3 destination, float speed)
        {
            if (!CanTeleport) return;
            _agent.speed = speed;
            _agent.isStopped = false;
            _agent.SetDestination(destination);
        }

        protected void Stop()
        {
            if (!CanTeleport) return;
            _agent.isStopped = true;
            _agent.ResetPath();
        }

        protected bool Arrived => CanTeleport && !_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance + 0.3f;

        /// <summary>A far reachable point to walk to, away from the given one.</summary>
        protected bool TryFarPoint(Vector3 away, float minDistance, out Vector3 point)
        {
            point = transform.position;
            return NpcNavMesh.Instance && NpcNavMesh.Instance.TryRandomPoint(_lastGood, away, minDistance, out point);
        }

        // Swap stone (ISwapTarget): positions are the floor point under the body. Standing, or lying tied.
        public bool CanSwap => CanTeleport || (_tie != null && _tie.IsTied && !_held);
        public Vector3 SwapPosition => new Vector3(transform.position.x, _collider.bounds.min.y, transform.position.z);

        public void ServerSwapTo(Vector3 position)
        {
            if (!_staggered)
            {
                ServerTeleport(position);
                return;
            }

            // A tied body stays down: move it as it lies.
            Vector3 pivot = position + Vector3.up * (transform.position.y - _collider.bounds.min.y);
            _rb.position = pivot;
            transform.position = pivot;
            _rb.linearVelocity = _rb.angularVelocity = Vector3.zero;
            _lastGood = position;
            _ground.Reset();
            GetComponent<NetworkTransformBase>().ServerTeleport(pivot, transform.rotation);
        }

        [Server]
        public void ServerTeleport(Vector3 position)
        {
            if (!CanTeleport || !NavMesh.SamplePosition(position, out NavMeshHit hit, 2f, NavMesh.AllAreas)) return;
            _agent.Warp(hit.position);
            _lastGood = hit.position;
            GetComponent<NetworkTransformBase>().ServerTeleport(transform.position, transform.rotation);
        }

        // Back onto the NavMesh at the nearest point that connects to where we last walked.
        private void Stand()
        {
            if (!NpcNavMesh.Instance) return;

            Vector3 feet = transform.position + Vector3.down * _collider.radius;
            Vector3 target = _lastGood;
            if (NavMesh.SamplePosition(feet, out NavMeshHit hit, 3f, NavMesh.AllAreas)
                && (!NavMesh.SamplePosition(_lastGood, out NavMeshHit last, 3f, NavMesh.AllAreas)
                    || NpcNavMesh.Instance.CanReach(last.position, hit.position)))
                target = hit.position;
            else if (NavMesh.SamplePosition(_lastGood, out NavMeshHit fallback, 10f, NavMesh.AllAreas))
                target = fallback.position;

            transform.position = target + Vector3.up * _agent.baseOffset; // enabling an agent away from the mesh logs an error
            _agent.enabled = true;
            _agent.Warp(target);
            _agent.acceleration = settings.acceleration;
            _agent.angularSpeed = settings.turnSpeed;
            _lastGood = target;
        }

        // ---- stagger ----

        public virtual float KnockoutSeconds => settings.wandererKnockSeconds;

        public virtual void ServerHitBy(Transform attacker) { }

        [Server]
        public void ServerStagger(Vector3 impulse, float duration)
        {
            _endTime = Mathf.Max(_endTime, Time.time + (duration > 0f ? duration : settings.staggerSeconds));
            if (!_staggered)
            {
                _agent.enabled = false;
                _staggered = true;
                _righting = false;
                _ground.Reset();
                ApplyStaggered(true);
            }

            _rb.AddForce(impulse, ForceMode.VelocityChange);
            _rb.AddTorque(Vector3.Cross(Vector3.up, impulse) * 0.5f + Random.onUnitSphere * settings.tumbleSpin, ForceMode.VelocityChange);
        }

        public void ServerHeldChanged(bool held)
        {
            _held = held;
            if (!held) _lastHeldTime = Time.time;
        }

        private void OnStaggeredChanged(bool oldValue, bool newValue)
        {
            if (!isServer && newValue) PlayStagger();
        }

        private void PlayStagger() => GameSfx.Play(GameSfx.Stagger, transform.position);

        private void ApplyStaggered(bool staggered)
        {
            _rb.isKinematic = !staggered;
            _rb.interpolation = staggered ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;
            if (staggered) PlayStagger();
        }

        private void OnCollisionStay(Collision collision)
        {
            if (isServer && _staggered) _ground.Report(collision);
        }

        private void Update()
        {
            if (!isServer) return;

            if (_staggered)
            {
                if (_held) _lastHeldTime = Time.time;
                if (_tie != null && _tie.IsTied) return;
                if (!StaggerRecovery.CanGetUp(Time.time, _endTime, _held, _lastHeldTime, settings.releaseDelay, _ground.Seconds)) return;

                _staggered = false; // grab gate closes now
                ApplyStaggered(false);
                _upright = Upright.Nearest(transform.rotation);
                _righting = true;
                return;
            }

            if (_righting || Time.time < _nextThink || !CanTeleport) return;
            _nextThink = Time.time + settings.thinkInterval;
            _lastGood = _agent.nextPosition + Vector3.down * _agent.baseOffset;
            Think();
        }

        private void FixedUpdate()
        {
            UpdatePassThrough();
            if (!isServer) return;

            if (_staggered)
            {
                _ground.Step(Time.fixedDeltaTime);
                _rb.WakeUp(); // a sleeping body reports no contacts
            }

            if (transform.position.y < settings.fallLimitY)
            {
                _tie?.ServerUntie();
                _staggered = _righting = false;
                ApplyStaggered(false);
                transform.SetPositionAndRotation(_lastGood + Vector3.up, Quaternion.identity);
                Stand();
                GetComponent<NetworkTransformBase>().ServerTeleport(transform.position, transform.rotation);
            }

            if (!_righting) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, _upright, settings.rightingSpeed * Time.fixedDeltaTime);
            if (Quaternion.Angle(transform.rotation, _upright) >= 1f) return;
            _righting = false;
            Stand();
            OnGotUp();
        }

        // Standing: players on their feet and resting props pass through (nothing gets shoved, no door stays blocked).
        // Down, or hit by a flung player / a fast prop: solid. Runs on every copy (each simulates its own player).
        private void UpdatePassThrough()
        {
            if (_staggered)
            {
                foreach (Collider c in _passed)
                    if (c) Physics.IgnoreCollision(_collider, c, false);
                _passed.Clear();
                return;
            }

            int count = Physics.OverlapSphereNonAlloc(transform.position, PassRadius, Near, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider other = Near[i];
                Rigidbody body = other.attachedRigidbody;
                if (!body || body == _rb) continue;

                bool pass = body.TryGetComponent(out IGrabGate gate)
                    ? !gate.CanBeGrabbed // gate open = a staggered body
                    : body.linearVelocity.sqrMagnitude < settings.solidPropSpeed * settings.solidPropSpeed;
                if (pass ? _passed.Add(other) : _passed.Remove(other)) Physics.IgnoreCollision(_collider, other, pass);
            }
        }

        // ---- hearing (server) ----

        // Every game sound plays on the host too, so the sounds are the noises.
        private void OnSound(string sound, Vector3 position, float volume)
        {
            if (sound == GameSfx.Stagger) OnNoise(position, NoiseKind.Stagger);
            else if ((sound == GameSfx.ItemImpact && volume >= settings.hardImpactVolume) || sound == GameSfx.BatHitObject
                     || sound == GameSfx.BatHitPlayer || sound == GameSfx.BottleBreak)
                OnNoise(position, NoiseKind.Impact);
        }

        private void OnNoise(Vector3 position, NoiseKind kind)
        {
            if ((position - transform.position).sqrMagnitude < 1f) return; // our own
            if (!_staggered) Hear(position, kind);
        }
    }
}
