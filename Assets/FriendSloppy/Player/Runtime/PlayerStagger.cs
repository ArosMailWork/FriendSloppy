// Stagger = the player is knocked into a tumbling ragdoll for a few seconds, then gets up. Builds on PlayerController's Ragdoll state.
// While staggered the SERVER simulates the body (body sync flips to ServerToClient, the owner turns kinematic and just watches);
// on recovery the owner gets the body back (ClientToServer) with position/velocity continuity. Other players may grab the staggered body
// (IGrabGate, see Features/Grab). The player gets up only while on the ground (StaggerRecovery): lifted or flying = down.
// Triggers: call IStaggerable.ServerStagger (server) or add StaggerImpactDetector (hits by heavy moving bodies). Tune the serialized fields.
using FriendSloppy.PlayerFeatures;
using FriendSloppy.Audio;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Player
{
    [RequireComponent(typeof(PlayerController), typeof(Rigidbody))]
    public class PlayerStagger : NetworkBehaviour, IStaggerable, IGrabGate, IBatVictim
    {
        [Header("Timing")]
        [Tooltip("Seconds staggered when ServerStagger is called with duration 0.")]
        [SerializeField] private float defaultDuration = 3.5f;
        [Tooltip("After the last grabber lets go, wait this long before getting up.")]
        [SerializeField] private float recoverDelayAfterRelease = 1.2f;

        [Tooltip("A staggered body that falls below this height is put back at a spawn point (it could never land otherwise).")]
        [SerializeField] private float fallLimitY = -30f;

        [Tooltip("Seconds a bat hit knocks the player out.")]
        [SerializeField] private float batKnockoutSeconds = 5f;

        [Header("Tumble (server simulation)")]
        [Tooltip("Extra random spin (rad/s) added on top of the spin the hit direction gives, so the body really tumbles.")]
        [SerializeField] private float tumbleSpin = 5f;
        [Tooltip("Slows the sliding body (per second). The player capsule itself is frictionless, so this stands in for friction.")]
        [SerializeField] private float linearDamping = 0.4f;
        [Tooltip("Slows the spinning body (per second).")]
        [SerializeField] private float angularDamping = 0.6f;
        [Tooltip("Friction of the body while staggered (the normal capsule has none).")]
        [SerializeField] private float staggerFriction = 0.7f;

        // Written by the server only. Every copy applies it (hook) so the sync direction, kinematic flag and state agree everywhere.
        [SyncVar(hook = nameof(OnStaggeredChanged))] private bool _staggered;

        public bool IsStaggered => _staggered;
        public bool CanBeGrabbed => _staggered;
        public float KnockoutSeconds => batKnockoutSeconds;
        public void ServerHitBy(Transform attacker) { }
        /// <summary>Server only: someone holds the staggered body right now.</summary>
        public bool IsHeldServer { get; private set; }

        private Rigidbody _rb;
        private PlayerController _controller;
        private PlayerFeatureHost _host;
        private PlayerSettings _ps;
        private NetworkTransformBase[] _syncs;
        private SyncDirection[] _originalDirections;
        private Collider[] _colliders;
        private PhysicsMaterial[] _originalMaterials;
        private PhysicsMaterial _staggerMaterial;
        private RigidbodyConstraints _originalConstraints;
        private float _originalLinearDamping, _originalAngularDamping;
        private bool _applied, _clientStarted;
        private float _endTime, _lastHeldTime = float.NegativeInfinity;
        private readonly GroundContact _ground = new GroundContact(); // server

        private IFallRespawn _fallRespawn;
        private ITieable _tie; // tied = stays down

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _fallRespawn = GetComponent<IFallRespawn>();
            _tie = GetComponent<ITieable>();
            _controller = GetComponent<PlayerController>();
            _host = GetComponent<PlayerFeatureHost>();
            _ps = Resources.Load<PlayerSettings>("PlayerSettings");
            _syncs = GetComponents<NetworkTransformBase>();
            _originalDirections = new SyncDirection[_syncs.Length];
            for (int i = 0; i < _syncs.Length; i++) _originalDirections[i] = _syncs[i].syncDirection;
            _colliders = GetComponentsInChildren<Collider>();
            _originalMaterials = new PhysicsMaterial[_colliders.Length];
            for (int i = 0; i < _colliders.Length; i++) _originalMaterials[i] = _colliders[i].sharedMaterial;
            _originalConstraints = _rb.constraints;
            _originalLinearDamping = _rb.linearDamping;
            _originalAngularDamping = _rb.angularDamping;
        }

        public override void OnStartClient()
        {
            _clientStarted = true;
            Apply(_staggered);
        }

        // ---- server: trigger + timer ----

        /// <summary>Server only. Knocks the player into a tumbling ragdoll. impulse = velocity change; duration 0 = default.</summary>
        [Server]
        public void ServerStagger(Vector3 impulse, float duration)
        {
            if (_controller.IsLocked || _controller.State == PlayerController.PlayerState.Locked) return;

            if (OutOfPlay.Is(this)) return;

            float length = duration > 0f ? duration : defaultDuration;
            _endTime = Mathf.Max(_endTime, Time.time + length);

            if (!_staggered)
            {
                // Direction + body first, then the SyncVar, so the first server snapshot already goes out in the right mode.
                Vector3 velocity = isLocalPlayer ? _rb.linearVelocity : _controller.serverVelocity; // the owner reports its velocity
                _staggered = true;
                _ground.Reset();
                Apply(true);
                _rb.linearVelocity = velocity;
                // Only on entering stagger: features react (HandItems knocks the held item out). Argument = where the body is heading.
                if (_host != null) _host.Context.RaiseServerKnockedBack(velocity + impulse);
            }

            _rb.AddForce(impulse, ForceMode.VelocityChange);
            Vector3 spin = Vector3.Cross(Vector3.up, impulse) * 0.5f + Random.onUnitSphere * tumbleSpin;
            _rb.AddTorque(spin, ForceMode.VelocityChange);
        }

        /// <summary>Server only: gets up at once (the player is taken out of play).</summary>
        [Server]
        public void ServerEndStagger()
        {
            if (_staggered) ServerRecover();
        }

        public void ServerHeldChanged(bool held)
        {
            IsHeldServer = held;
            if (!held) _lastHeldTime = Time.time;
        }

        private void FixedUpdate()
        {
            if (!isServer || !_staggered) return;
            _ground.Step(Time.fixedDeltaTime);
            _rb.WakeUp(); // a sleeping body reports no contacts
            if (_rb.position.y < fallLimitY && _fallRespawn?.IsActive != true) ServerReturnToStart(); // else it waits its 10 s
            // The owner's controller applies gravity for itself (host); for a remote owner the server body needs it here.
            if (!isLocalPlayer && _ps != null) _rb.AddForce(Vector3.down * _ps.gravity, ForceMode.Acceleration);
        }

        private void OnCollisionStay(Collision collision)
        {
            if (isServer && _staggered) _ground.Report(collision);
        }

        private void Update()
        {
            if (!isServer || !_staggered) return;

            if (IsHeldServer) _lastHeldTime = Time.time;
            if (_tie != null && _tie.IsTied) return;
            // Getting up while held closes the grab gate, so the holders lose their grip.
            if (StaggerRecovery.CanGetUp(Time.time, _endTime, IsHeldServer, _lastHeldTime, recoverDelayAfterRelease, _ground.Seconds))
                ServerRecover();
        }

        [Server]
        private void ServerReturnToStart()
        {
            Transform start = NetworkManager.singleton != null ? NetworkManager.singleton.GetStartPosition() : null;
            Vector3 position = start != null ? start.position : Vector3.up * 2f;
            _rb.linearVelocity = Vector3.zero;
            _rb.position = position;
            if (_syncs.Length > 0) _syncs[0].ServerTeleport(position, _rb.rotation);
        }

        [Server]
        private void ServerRecover()
        {
            Vector3 velocity = _rb.linearVelocity;
            _staggered = false;
            Apply(false);
            TargetEndStagger(netIdentity.connectionToClient, velocity);
        }

        // The owner keeps the pose it is showing (a remote owner lags the server slightly: moving it there would make the view jump),
        // only the velocity is handed over. The server copy then follows the owner again.
        [TargetRpc]
        private void TargetEndStagger(NetworkConnectionToClient conn, Vector3 velocity)
        {
            Apply(false);
            if (_rb.isKinematic) return;
            _rb.linearVelocity = velocity;
        }

        // ---- all copies ----

        private void OnStaggeredChanged(bool oldValue, bool newValue)
        {
            if (_clientStarted) Apply(newValue);
        }

        // Idempotent: the SyncVar hook and the end RPC can arrive in either order.
        private void Apply(bool staggered)
        {
            if (_applied == staggered) return;
            _applied = staggered;
            if (staggered) GameSfx.Play(GameSfx.Stagger, transform.position); // runs on every copy

            // 1) Sync direction first (before anything that depends on who has authority), and drop buffered snapshots of the old mode.
            for (int i = 0; i < _syncs.Length; i++)
            {
                _syncs[i].syncDirection = staggered ? SyncDirection.ServerToClient : _originalDirections[i];
                _syncs[i].ResetState();
            }

            bool simulatesBody = staggered ? isServer : isLocalPlayer; // who runs physics on the body in this mode
            if (staggered) ApplyStaggerPhysics(simulatesBody); else ApplyNormalPhysics(simulatesBody);

            // A remote owner's controller state does not block the server copy, so block it here: server commands check it.
            if (isServer && _host != null) _host.Context.SetBlocked(this, staggered);

            // 2) The owner's controller state (blocks input, features, camera rides the body). Not touched on other copies: State replicates.
            if (isLocalPlayer)
                _controller.State = staggered ? PlayerController.PlayerState.Ragdoll : PlayerController.PlayerState.Free;
        }

        private void ApplyStaggerPhysics(bool simulate)
        {
            _rb.isKinematic = !simulate;
            if (!simulate) return;

            _rb.constraints = RigidbodyConstraints.None;
            _rb.linearDamping = linearDamping;
            _rb.angularDamping = angularDamping;
            if (_staggerMaterial == null)
                _staggerMaterial = new PhysicsMaterial("Stagger") { dynamicFriction = staggerFriction, staticFriction = staggerFriction, bounciness = 0.1f, frictionCombine = PhysicsMaterialCombine.Maximum };
            foreach (Collider c in _colliders) if (c != null) c.sharedMaterial = _staggerMaterial;
        }

        private void ApplyNormalPhysics(bool simulate)
        {
            for (int i = 0; i < _colliders.Length; i++) if (_colliders[i] != null) _colliders[i].sharedMaterial = _originalMaterials[i];
            _rb.linearDamping = _originalLinearDamping;
            _rb.angularDamping = _originalAngularDamping;
            _rb.constraints = _originalConstraints;
            _rb.isKinematic = !simulate; // owner simulates again, everybody else (incl. the server for a remote owner) just follows the transform
        }
    }
}
