using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Mirror;
using UnityEngine;
using FriendSloppy.Core;
using FriendSloppy.Input;
using FriendSloppy.PlayerFeatures;

namespace FriendSloppy.Player
{
    /// <summary>
    /// First-person controller (rigidbody move, mouse look, sprint, jump, crouch, step climb). Knows nothing about features:
    /// it only publishes the view point to <see cref="PlayerFeatureHost"/> and reports ragdoll/lock as an action blocker.
    /// Ragdoll/roll states live here as well (State). Needs a PlayerFeatureHost on the same object (ViewPoint is set there).
    /// </summary>
    [RequireComponent(typeof(PlayerFeatureHost))]
    public class PlayerController : NetworkBehaviour, IOwnerVelocity
    {
        public enum PlayerState
        {
            Free,
            Ragdoll,
            Locked
        }

        [Header("Look")]
        [Tooltip("Degrees of rotation per unit of mouse delta.")]
        [SerializeField] private float lookSensitivity = 0.1f;
        [Tooltip("Max look up/down angle in degrees.")]
        [SerializeField] private float pitchLimit = 89f;
        [Tooltip("How fast remote copies follow the synced pitch (higher = snappier).")]
        [SerializeField] private float remotePitchLerp = 20f;
        [Tooltip("Seconds between pitch reports to the server.")]
        [SerializeField] private float pitchSendInterval = 0.1f;
        [Tooltip("Lock and hide the OS cursor while the input layer is Default (menus unlock it).")]
        [SerializeField] private bool lockCursorWhilePlaying = true;

        [Header("Get up")]
        [Tooltip("Seconds the body and the view take to turn upright after a ragdoll. No walking or jumping until then.")]
        [SerializeField] private float getUpDuration = 0.6f;

        [Header("Other")]
        [SerializeField] private Behaviour sfxPhysicsObject;

        // Replicated copies. Only the server writes SyncVars: the owner reports changes through commands.
        [SyncVar] private PlayerState _state;
        // Written by the server only (never by the owning client).
        [SyncVar] public bool hasBody;
        /// <summary>Setter for other assemblies (Mirror forbids writing a [SyncVar] field from another assembly). Plain local write, not synced from here.</summary>
        public void SetHasBody(bool value) { hasBody = value; }
        [SyncVar] public Vector3 serverVelocity;
        // Look pitch of the owner (degrees), written by the server so remote copies see where the player looks.
        [SyncVar] private float _syncedPitch;
        // Crouch of the owner, so remote copies lower the view point (hands, held item, server-side hit and throw origin) and the body.
        [SyncVar(hook = nameof(OnSyncedCrouchChanged))] private bool _syncedCrouch;

        // Owner-only data (never read by other machines).
        private PlayerState _localState;
        private bool isGrounded;
        private Vector3 _lastSentVelocity;

        private PlayerFeatureHost _host;
        private float _yaw, _pitch;
        private bool _lookLocked;
        private Camera _fovCamera;
        private float _appliedFov;
        private float _lastPitchSendTime;
        private float _lastSentPitch;
        private int _cursorLockApplied = -1;

        private PlayerSettings _ps;
        private Rigidbody _rb;
        private PlayerStagger _stagger;
        private PlayerCrouchBody _crouchBody;

        private bool _crouched;    // owner only: the current crouch, which outlives the key under a low ceiling
        private float _crouchDrop; // every copy: eased metres between standing and crouching
        private Tween _crouchTween;
        private readonly Collider[] _headroomHits = new Collider[16];

        private readonly RaycastHit[] _groundCheckHits = new RaycastHit[16];
        private readonly RaycastHit[] _jumpCheckHits = new RaycastHit[16];

        private Vector2 _moveInput;
        private Vector3 _horizontalMoveDirection;
        private Vector3 _groundVector = Vector3.down;
        private Vector3 _previousVelocity;
        private float _lastJumpTime;
        private bool _canJump;
        private bool _isLocked;
        private bool _isWakingUp;
        private Coroutine _ragdollRoutine;

        // Get up after a ragdoll (owner only): the body turns to the nearest upright rotation, the view fades from where it was.
        private bool _gettingUp;
        private float _getUpStart;
        private Quaternion _getUpFrom, _getUpTo, _getUpViewOffset;

        /// <summary>Owner reads its live state; server and other clients read the replicated copy.</summary>
        [ReadOnly]
        public PlayerState State
        {
            get => isLocalPlayer ? _localState : _state;
            set
            {
                if (_ragdollRoutine != null)
                {
                    StopCoroutine(_ragdollRoutine);
                }

                if (value == PlayerState.Ragdoll)
                {
                    _ragdollRoutine = StartCoroutine(DelayedDisableRagdoll());
                }

                if (value == _localState)
                {
                    return;
                }

                _localState = value;
                if (isServer) _state = value;
                else if (isLocalPlayer) CmdSetState(value);

                SetPlayerState(value);
            }
        }

        [Command]
        private void CmdSetState(PlayerState newState)
        {
            if (!Enum.IsDefined(typeof(PlayerState), newState)) return;

            _state = newState;
        }

        /// <summary>Owner only: true = no walking, jumping, looking or camera placement (another feature drives the view).</summary>
        public bool Suspended { get; set; }

        public bool IsLocked
        {
            get => _isLocked;
            set
            {
                if (value == _isLocked)
                {
                    return;
                }

                _isLocked = value;
                if (_isLocked)
                {
                    _moveInput = Vector2.zero;
                    _horizontalMoveDirection = Vector3.zero;
                }
            }
        }

        /// <summary>Raised whenever the state changes (any code path that calls SetPlayerState), e.g. for optional features.</summary>
        public event Action<PlayerState> StateChanged;
        public event Action<bool> OnClientJumped;
        public event Action<float> OnClientLanded;
        public event Action<bool> OnClientCrouched;

        /// <summary>Eye/camera pivot (set on the PlayerFeatureHost). Pitch lives on it; yaw lives on the body.</summary>
        public Transform ViewPoint => _host.Context.ViewPoint;

        private Quaternion LookRotation => Quaternion.Euler(_pitch, _yaw, 0f);

        private void Awake()
        {
            _ps = Resources.Load<PlayerSettings>("PlayerSettings");
            _rb = GetComponent<Rigidbody>();
            _host = GetComponent<PlayerFeatureHost>();
            _stagger = GetComponent<PlayerStagger>();
            _crouchBody = GetComponent<PlayerCrouchBody>();

            _rb.freezeRotation = true;
        }

        private void OnEnable()
        {
            if (isLocalPlayer) SubscribeInput();
        }

        private void OnDisable() => UnsubscribeInput();

        private void OnDestroy() => _crouchTween?.Kill();

        private void SubscribeInput()
        {
            UnsubscribeInput();
            InputEvents.OnMoveEvent += OnMove;
            InputEvents.OnAimEvent += OnAim;
            InputEvents.OnJumpEvent += OnJump;
        }

        private void UnsubscribeInput()
        {
            InputEvents.OnMoveEvent -= OnMove;
            InputEvents.OnAimEvent -= OnAim;
            InputEvents.OnJumpEvent -= OnJump;
        }

        private void FixedUpdate()
        {
            if (!isLocalPlayer || Suspended) return;

            UpdateCrouch();
            CheckGround();
            MovePlayer();
            ApplyYaw();
            ApplyGetUp();
            StepClimb();
            ApplyGravity();
            HandleVelocityChange();
            SendVelocity();
        }

        private void Update()
        {
            if (!isLocalPlayer)
            {
                // Remote copies and the server copy: yaw comes with the body, pitch from the SyncVar.
                float t = 1f - Mathf.Exp(-remotePitchLerp * Time.deltaTime);
                ViewPoint.localRotation = Quaternion.Slerp(ViewPoint.localRotation, Quaternion.Euler(_syncedPitch, 0f, 0f), t);
                return;
            }

            UpdateCursorLock();
            SendPitch();
        }

        private void LateUpdate()
        {
            if (!isLocalPlayer || Suspended) return;

            // Free: look exactly where the input says (no physics lag). Ragdoll/locked: the view rides with the body.
            // Getting up: the difference between the old view and the look direction fades out, the mouse stays live.
            if (State == PlayerState.Free) ViewPoint.rotation = _gettingUp ? LookRotation * Quaternion.Slerp(_getUpViewOffset, Quaternion.identity, GetUpProgress(Time.time)) : LookRotation;
            else if (TryGetComponent(out ITieable tie) && tie.IsTied) ViewPoint.rotation = LookRotation; // tied: free to look around
            else ViewPoint.localRotation = Quaternion.Euler(_pitch, 0f, 0f);

            Camera cam = _host.Context.ViewCamera;
            if (cam) cam.transform.SetPositionAndRotation(ViewPoint.position, ViewPoint.rotation);
            if (cam && LookSettings.Fov > 0f && (cam != _fovCamera || !Mathf.Approximately(LookSettings.Fov, _appliedFov)))
            {
                cam.fieldOfView = LookSettings.Fov;
                _fovCamera = cam;
                _appliedFov = LookSettings.Fov;
            }
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            if (!isLocalPlayer) ApplyCrouch(_syncedCrouch, 0f); // late joiners: already crouched, no transition
        }

        public override void OnStartLocalPlayer()
        {
            base.OnStartLocalPlayer();
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _yaw = transform.eulerAngles.y;
            SubscribeInput();
        }

        public override void OnStopClient()
        {
            base.OnStopClient();
            if (!isLocalPlayer) return;

            UnsubscribeInput();
            if (lockCursorWhilePlaying) ApplyCursorLock(false);
        }

        private void OnAim(Vector2 delta)
        {
            if (Suspended || IsLocked || _lookLocked || (_host && _host.Context.IsLookBlocked)) return;

            float sensitivity = lookSensitivity * LookSettings.Sensitivity;
            float ySign = LookSettings.InvertY ? -1f : 1f;
            _yaw = Mathf.Repeat(_yaw + delta.x * sensitivity, 360f);
            _pitch = Mathf.Clamp(_pitch - delta.y * sensitivity * ySign, -pitchLimit, pitchLimit);
        }

        /// <summary>Turns the body to the look yaw (not while ragdoll/locked or while it is still getting up).</summary>
        private void ApplyYaw()
        {
            if (State != PlayerState.Free || _gettingUp) return;

            _rb.MoveRotation(Quaternion.Euler(0f, _yaw, 0f));
        }

        private float GetUpProgress(float now) => Mathf.SmoothStep(0f, 1f, (now - _getUpStart) / Mathf.Max(getUpDuration, 0.01f));

        // Every way out of a ragdoll (stagger end, ragdoll timer, wake up) comes through here.
        private void BeginGetUp()
        {
            _getUpFrom = _rb.rotation;
            _getUpTo = Upright.Nearest(_getUpFrom);

            Camera cam = _host.Context.ViewCamera;
            Quaternion view = cam ? cam.transform.rotation : ViewPoint.rotation;
            _yaw = _getUpTo.eulerAngles.y; // the player ends up facing where the body ends
            _getUpViewOffset = Quaternion.Inverse(LookRotation) * view;

            _getUpStart = Time.time;
            _gettingUp = true;
        }

        // Rotation only: the capsule's pivot is its lower sphere, so standing up around it stays on the floor, and physics
        // (still simulating) handles walls, gravity and the upside-down case.
        private void ApplyGetUp()
        {
            if (!_gettingUp) return;

            float progress = GetUpProgress(Time.time);
            _rb.MoveRotation(Quaternion.Slerp(_getUpFrom, _getUpTo, progress));
            if (!_rb.isKinematic)
            {
                Vector3 velocity = _rb.linearVelocity; // stay in place, and do not let the floor bounce the body up
                _rb.linearVelocity = new Vector3(0f, Mathf.Min(velocity.y, 0f), 0f);
            }

            if (progress >= 1f) _gettingUp = false;
        }

        private void SendPitch()
        {
            if (Time.time - _lastPitchSendTime < pitchSendInterval) return;
            if (Mathf.Abs(_pitch - _lastSentPitch) < 0.25f) return;

            _lastPitchSendTime = Time.time;
            _lastSentPitch = _pitch;
            if (isServer) _syncedPitch = _pitch;
            else CmdSendPitch(_pitch);
        }

        [Command]
        private void CmdSendPitch(float pitch)
        {
            if (float.IsNaN(pitch) || float.IsInfinity(pitch)) return;

            _syncedPitch = Mathf.Clamp(pitch, -pitchLimit, pitchLimit);
        }

        private void UpdateCursorLock()
        {
            if (!lockCursorWhilePlaying) return;

            bool wantLocked = InputEvents.ActiveLayer == InputLayer.Default || InputEvents.ActiveLayer == InputLayer.SpawnBox;
            if (_cursorLockApplied == (wantLocked ? 1 : 0)) return;

            ApplyCursorLock(wantLocked);
        }

        private void ApplyCursorLock(bool locked)
        {
            _cursorLockApplied = locked ? 1 : 0;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void OnMove(Vector2 input)
        {
            _moveInput = input;
        }

        private void OnJump(bool isPressed)
        {
            if (!isPressed)
            {
                return;
            }

            if (Time.time - _lastJumpTime < 0.05f)
            {
                return;
            }

            _lastJumpTime = Time.time;
            CheckJump();
            Jump();
        }

        // Never ground: our own body, and a staggered friend we are carrying. Grab already ignores that collision, but these
        // probes would still "stand" on the body and let the carrier jump or climb on it forever.
        private bool IsSelfOrCarried(Collider hit)
        {
            Rigidbody body = hit.attachedRigidbody;
            if (body == null) return false;
            return body == _rb || (body.TryGetComponent(out IStaggerable _) && body.TryGetComponent(out IHandledProp held) && held.IsHandledBy(netId, 0f));
        }

        private void CheckGround()
        {
            Vector3 spherePos = transform.position + transform.up * (_ps.playerRadius - _ps.playerHeadRadius);
            Vector3 origin = spherePos + Vector3.up * 0.04f;
            float maxDistance = _ps.groundCheckDistance + 0.05f;
            float radius = _ps.playerRadius - 0.01f;

            if (!hasBody)
            {
                spherePos = transform.position;
                origin = spherePos + Vector3.up * 0.04f;
                maxDistance = _ps.groundCheckDistance + 0.05f;
                radius = _ps.playerHeadRadius - 0.01f;
            }

            int hitCount = Physics.SphereCastNonAlloc(
                new Ray(origin, Vector3.down),
                radius,
                _groundCheckHits,
                maxDistance,
                _ps.groundMask,
                QueryTriggerInteraction.Ignore
            );

            List<Vector3> validPoints = new List<Vector3>();
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _groundCheckHits[i];
                if (hit.collider &&
                    !IsSelfOrCarried(hit.collider) &&
                    Vector3.Angle(hit.point - spherePos, Vector3.down) <= _ps.maxSlopeAngle)
                {
                    validPoints.Add(hit.point);
                }
            }

            if (validPoints.Count > 0)
            {
                Vector3 closest = validPoints[0];
                foreach (Vector3 point in validPoints)
                {
                    if ((point - spherePos).sqrMagnitude < (closest - spherePos).sqrMagnitude)
                    {
                        closest = point;
                    }
                }

                isGrounded = true;
                _groundVector = (closest - spherePos).normalized;
                return;
            }

            isGrounded = false;
            _groundVector = Vector3.down;
        }

        private void CheckJump()
        {
            Vector3 origin = ViewPoint.position + Vector3.up * 0.04f;
            float maxDistance = ViewPoint.localPosition.y + _ps.groundCheckDistance + 0.05f;
            float radius = _ps.playerHeadRadius - 0.01f;

            if (hasBody && State == PlayerState.Ragdoll)
            {
                origin = transform.position + transform.up * (_ps.playerRadius - _ps.playerHeadRadius) + Vector3.up * 0.04f;
                maxDistance = _ps.groundCheckDistance + 0.05f;
                radius = _ps.playerRadius - 0.01f;
            }

            int hitCount = Physics.SphereCastNonAlloc(
                new Ray(origin, Vector3.down),
                radius,
                _jumpCheckHits,
                maxDistance,
                _ps.groundMask,
                QueryTriggerInteraction.Ignore
            );

            bool canJump = false;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _jumpCheckHits[i];
                if (hit.collider && !IsSelfOrCarried(hit.collider))
                {
                    canJump = true;
                    break;
                }
            }

            _canJump = canJump;
        }

        /// <summary>Knocked into a tumbling ragdoll by <see cref="PlayerStagger"/>: no input movement, jump or crouch until it ends.</summary>
        private bool IsStaggered => _stagger != null && _stagger.IsStaggered;

        private void MovePlayer()
        {
            if (IsLocked || IsStaggered || _gettingUp)
            {
                return;
            }

            if (State == PlayerState.Free && hasBody)
            {
                MoveFree();
                return;
            }

            if (State == PlayerState.Ragdoll && !hasBody)
            {
                MoveRoll();
            }
        }

        private void MoveFree()
        {
            Quaternion yawRotation = Quaternion.Euler(0f, _yaw, 0f);
            Vector3 forwardFlat = yawRotation * Vector3.forward;
            Vector3 rightFlat = yawRotation * Vector3.right;
            _horizontalMoveDirection = (forwardFlat * _moveInput.y + rightFlat * _moveInput.x).normalized;

            Vector3 slopeDir = Vector3.ProjectOnPlane(_horizontalMoveDirection, _groundVector).normalized;
            float targetSpeed = _ps.maxSpeed;

            if (_crouched)
            {
                targetSpeed = _ps.crouchMaxSpeed;
            }
            else if (InputEvents.IsSprintPressed)
            {
                targetSpeed = _ps.sprintMaxSpeed;
            }

            if (_host) targetSpeed *= _host.Context.SpeedMultiplier;

            Vector3 desiredVel = slopeDir * targetSpeed;
            Vector3 currentFlatVel = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
            if (_host && _host.Context.HasLeash) // tethered (holding something too heavy): no walking farther away
            {
                desiredVel = _host.Context.LimitByLeashes(_rb.position, desiredVel);
                currentFlatVel = _host.Context.LimitByLeashes(_rb.position, currentFlatVel);
                _rb.linearVelocity = new Vector3(currentFlatVel.x, _rb.linearVelocity.y, currentFlatVel.z);
            }
            Vector3 force = (desiredVel - currentFlatVel) * _ps.acceleration;
            _rb.AddForce(force, ForceMode.Acceleration);
        }

        private void MoveRoll()
        {
            Vector3 forward = LookRotation * Vector3.forward;
            Vector3 right = LookRotation * Vector3.right;
            Vector3 moveDir = (forward * _moveInput.y + right * _moveInput.x).normalized;

            if (moveDir.sqrMagnitude < 0.01f)
            {
                return;
            }

            float rollMaxSpeed = _ps.rollMaxSpeed;
            Vector3 torqueAxis = -Vector3.Cross(moveDir, LookRotation * Vector3.up).normalized;
            float currentAngularSpeed = Vector3.Dot(_rb.angularVelocity, torqueAxis);
            float speedDelta = rollMaxSpeed - currentAngularSpeed;
            Vector3 torque = torqueAxis * (speedDelta * _ps.rollAcceleration);
            _rb.AddTorque(torque, ForceMode.Acceleration);
        }

        private void Jump()
        {
            if (Suspended || IsLocked || IsStaggered || _gettingUp)
            {
                return;
            }

            if (State == PlayerState.Locked)
            {
                return;
            }

            if (!_canJump)
            {
                return;
            }

            if (hasBody)
            {
                _rb.linearVelocity = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
                _rb.AddForce(Vector3.up * _ps.jumpForce, ForceMode.VelocityChange);
            }
            else
            {
                Vector3 forward = LookRotation * Vector3.forward;
                Vector3 flatForward = Vector3.ProjectOnPlane(forward, Vector3.up);
                float upFactor = Mathf.Clamp01(Vector3.Dot(forward, Vector3.up));
                Vector3 targetDir = (flatForward + Vector3.up * upFactor).normalized;
                Vector3 rotAxis = Vector3.Cross(Vector3.up, targetDir).normalized;
                Vector3 jumpDir = (Quaternion.AngleAxis(Vector3.Angle(Vector3.up, targetDir) / 3f, rotAxis) * Vector3.up).normalized;

                _rb.linearVelocity = Vector3.zero;
                _rb.AddForce(jumpDir * _ps.jumpForce * 3f / 4f, ForceMode.VelocityChange);
            }

            OnJumpFeedback(isGrounded);
        }

        // Owner, polled: the key alone is not enough, a low ceiling keeps the player down. Skipped while ragdoll, staggered,
        // lying or in the Locked state: the shape stays as it is until the player is upright again.
        private void UpdateCrouch()
        {
            if (IsStaggered || _gettingUp || State != PlayerState.Free) return;

            bool wanted = hasBody && !IsLocked && InputEvents.IsCrouchPressed;
            bool crouched = CrouchShape.StaysCrouched(wanted, _crouched, !_crouched || wanted || HasRoomToStand());
            if (crouched == _crouched) return;

            _crouched = crouched;
            ApplyCrouch(crouched, _ps.headMoveDuration);
            if (isServer) _syncedCrouch = crouched;
            else CmdSetCrouch(crouched);

            OnClientCrouched?.Invoke(crouched);
        }

        private bool HasRoomToStand()
        {
            if (_crouchBody == null) return true;

            _crouchBody.GetHeadroom(out Vector3 from, out Vector3 to, out float radius);
            // Slightly thinner than the capsule, so a wall we lean against is not a ceiling.
            int count = Physics.OverlapCapsuleNonAlloc(from, to, radius - 0.02f, _headroomHits, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = _headroomHits[i];
                if (hit.transform.IsChildOf(transform) || Physics.GetIgnoreLayerCollision(gameObject.layer, hit.gameObject.layer)) continue;

                Rigidbody body = hit.attachedRigidbody;
                if (body != null && (body == _rb || (body.TryGetComponent(out IHandledProp held) && held.IsHandledBy(netId, 0f)))) continue;

                return false;
            }

            return true;
        }

        /// <summary>Crouched right now (owner and server).</summary>
        public bool IsCrouched => isLocalPlayer ? _crouched : _syncedCrouch;

        /// <summary>Owner: crouch at once (teleported into a low spot). Stands up again by itself when there is room.</summary>
        public void LocalForceCrouch()
        {
            if (_crouched) return;
            _crouched = true;
            ApplyCrouch(true, 0f);
            if (isServer) _syncedCrouch = true;
            else CmdSetCrouch(true);
            OnClientCrouched?.Invoke(true);
        }

        // View point, collider and body mesh all follow one eased value.
        private void ApplyCrouch(bool crouched, float duration)
        {
            float target = crouched ? _ps.headHeight - _ps.headHeightCrouch : 0f;
            _crouchTween?.Kill();
            if (duration <= 0f)
            {
                SetCrouchDrop(target);
                return;
            }

            _crouchTween = DOTween.To(() => _crouchDrop, SetCrouchDrop, target, duration).SetEase(Ease.InOutSine);
        }

        private void SetCrouchDrop(float drop)
        {
            _crouchDrop = drop;
            Vector3 eye = ViewPoint.localPosition;
            eye.y = _ps.headHeight - drop;
            ViewPoint.localPosition = eye;
            if (_crouchBody != null) _crouchBody.SetDrop(drop);
        }

        [Command]
        private void CmdSetCrouch(bool crouched)
        {
            _syncedCrouch = crouched;
            if (!isClient) ApplyCrouch(crouched, _ps.headMoveDuration); // a dedicated server gets no SyncVar hook
        }

        private void OnSyncedCrouchChanged(bool oldValue, bool newValue)
        {
            if (!isLocalPlayer) ApplyCrouch(newValue, _ps.headMoveDuration);
        }

        private void StepClimb()
        {
            if (IsLocked)
            {
                return;
            }

            if (State != PlayerState.Free || _gettingUp)
            {
                return;
            }

            Vector3 moveDir = _horizontalMoveDirection;
            Vector3 footPos = transform.position + transform.up * -_ps.playerRadius;
            Vector3 lowerRayOrigin = footPos + transform.up * 0.01f;

            if (Physics.Raycast(lowerRayOrigin, moveDir, out RaycastHit lowerHit, _ps.stepCheckDistance, _ps.groundMask) && !IsSelfOrCarried(lowerHit.collider))
            {
                Vector3 upperRayOrigin = footPos + transform.up * _ps.maxStepHeight;
                float hitDist = (lowerHit.point - lowerRayOrigin).magnitude;

                if (!Physics.Raycast(upperRayOrigin, moveDir, out _, hitDist, _ps.groundMask) &&
                    Physics.Raycast(upperRayOrigin + moveDir * (hitDist + 0.01f), Vector3.down, out RaycastHit downHit, _ps.maxStepHeight + 0.01f, _ps.groundMask))
                {
                    if (Vector3.Angle(downHit.normal, Vector3.up) > 5f)
                    {
                        return;
                    }

                    Vector3 stepDelta = Vector3.up * (downHit.point.y - lowerHit.point.y + 0.1f);
                    _rb.MovePosition(transform.position + stepDelta * _ps.stepUpDistance);
                }
            }
        }

        private void ApplyGravity()
        {
            if (State == PlayerState.Locked)
            {
                return;
            }

            if (!_rb || _rb.isKinematic || _ps.gravity == 0f)
            {
                return;
            }

            // Lying down, the ground probe can point sideways: straight down until upright.
            _rb.AddForce((_gettingUp || IsStaggered ? Vector3.down : _groundVector) * _ps.gravity, ForceMode.Acceleration);
        }

        private void HandleVelocityChange()
        {
            float deltaY = _rb.linearVelocity.y - _previousVelocity.y;
            if (isGrounded && deltaY >= _ps.landThreshold && _rb.linearVelocity.y < 1f)
            {
                OnLandFeedback(deltaY);
            }

            _previousVelocity = _rb.linearVelocity;
        }

        Vector3 IOwnerVelocity.OwnerVelocity => isLocalPlayer ? _rb.linearVelocity : serverVelocity;

        private void SendVelocity()
        {
            Vector3 vel = _rb.linearVelocity;
            if ((vel - _lastSentVelocity).sqrMagnitude <= 0.005f) return;

            _lastSentVelocity = vel;
            if (isServer) serverVelocity = vel;
            else CmdSendVelocity(vel);
        }

        [Command]
        private void CmdSendVelocity(Vector3 velocity)
        {
            if (float.IsNaN(velocity.x) || float.IsNaN(velocity.y) || float.IsNaN(velocity.z)) return;
            if (float.IsInfinity(velocity.x) || float.IsInfinity(velocity.y) || float.IsInfinity(velocity.z)) return;

            serverVelocity = velocity;
        }

        private void SetPlayerState(PlayerState newState)
        {
            if (!_rb.isKinematic)
            {
                _rb.linearVelocity = Vector3.zero;
            }

            _rb.isKinematic = newState == PlayerState.Locked;
            _rb.constraints = newState == PlayerState.Ragdoll ? RigidbodyConstraints.None : RigidbodyConstraints.FreezeRotation;

            _gettingUp = false;
            if (newState == PlayerState.Free && isLocalPlayer && Vector3.Angle(_rb.rotation * Vector3.up, Vector3.up) > 1f)
            {
                BeginGetUp();
            }

            StateChanged?.Invoke(newState);
            if (_host) _host.Context.SetBlocked(this, newState != PlayerState.Free);

            if (sfxPhysicsObject)
            {
                sfxPhysicsObject.enabled = newState == PlayerState.Ragdoll;
            }
        }

        private IEnumerator DelayedDisableRagdoll()
        {
            if (!hasBody)
            {
                yield break;
            }

            yield return new WaitForSeconds(_ps.ragdollDuration);

            // A stagger gets the player up itself (it waits for grabbers), so the plain timer must not.
            if (!hasBody || IsStaggered)
            {
                yield break;
            }

            State = PlayerState.Free;
        }

        [Server]
        public void ServerTeleport(Vector3 position)
        {
            if (!NetworkServer.active)
            {
                Debug.LogWarning("[Server] function 'System.Void PlayerController::ServerTeleport(UnityEngine.Vector3)' called when server was not active");
                return;
            }

            TargetTeleport(netIdentity.connectionToClient, position);
        }

        [TargetRpc]
        private void TargetTeleport(NetworkConnection conn, Vector3 position)
        {
            LocalTeleport(position);
        }

        public void LocalTeleport(Vector3 position)
        {
            transform.SetParent(null);
            _rb.Teleport(position, true);
            _rb.Rotate(Quaternion.identity, true);
        }

        [Server]
        public void ServerRotate(Vector2 rotation)
        {
            if (!NetworkServer.active)
            {
                Debug.LogWarning("[Server] function 'System.Void PlayerController::ServerRotate(UnityEngine.Vector2)' called when server was not active");
                return;
            }

            TargetRotate(netIdentity.connectionToClient, rotation);
        }

        [TargetRpc]
        private void TargetRotate(NetworkConnection conn, Vector2 rotation)
        {
            LocalRotate(rotation);
        }

        /// <summary>x = yaw, y = pitch (degrees).</summary>
        public void LocalRotate(Vector2 rotation)
        {
            transform.SetParent(null);
            _yaw = Mathf.Repeat(rotation.x, 360f);
            _pitch = Mathf.Clamp(rotation.y, -pitchLimit, pitchLimit);
        }

        [Server]
        public void ServerKnockback(Vector3 force, Vector3 torque)
        {
            if (!NetworkServer.active)
            {
                Debug.LogWarning("[Server] function 'System.Void PlayerController::ServerKnockback(UnityEngine.Vector3,UnityEngine.Vector3)' called when server was not active");
                return;
            }

            if (_host) _host.Context.RaiseServerKnockedBack(serverVelocity);
            TargetKnockback(netIdentity.connectionToClient, force, torque);
        }

        [TargetRpc]
        private void TargetKnockback(NetworkConnection conn, Vector3 force, Vector3 torque)
        {
            LocalKnockback(force, torque);
        }

        public void LocalKnockback(Vector3 force, Vector3 torque)
        {
            if (IsLocked || State == PlayerState.Locked)
            {
                return;
            }

            State = PlayerState.Ragdoll;
            _rb.AddForce(force, ForceMode.VelocityChange);
            _rb.AddTorque(torque, ForceMode.VelocityChange);
        }

        [Server]
        public void ServerLock(bool isLocked)
        {
            if (!NetworkServer.active)
            {
                Debug.LogWarning("[Server] function 'System.Void PlayerController::ServerLock(System.Boolean)' called when server was not active");
                return;
            }

            TargetLock(netIdentity.connectionToClient, isLocked);
        }

        [TargetRpc]
        private void TargetLock(NetworkConnection conn, bool isLocked)
        {
            LocalLock(isLocked);
        }

        public void LocalLock(bool isLocked)
        {
            if (_isWakingUp)
            {
                return;
            }

            transform.SetParent(null);
            IsLocked = isLocked;

            if (isLocked && !_rb.isKinematic)
            {
                _rb.linearVelocity = Vector3.zero;
            }

            _rb.isKinematic = isLocked;
        }

        [Server]
        public void ServerLockHead(bool isLocked)
        {
            if (!NetworkServer.active)
            {
                Debug.LogWarning("[Server] function 'System.Void PlayerController::ServerLockHead(System.Boolean)' called when server was not active");
                return;
            }

            TargetLockHead(netIdentity.connectionToClient, isLocked);
        }

        [TargetRpc]
        private void TargetLockHead(NetworkConnection conn, bool isLocked)
        {
            LocalLockHead(isLocked);
        }

        public void LocalLockHead(bool isLocked)
        {
            _lookLocked = isLocked;
        }

        [Server]
        public void ServerWakeUp()
        {
            if (!NetworkServer.active)
            {
                Debug.LogWarning("[Server] function 'System.Void PlayerController::ServerWakeUp()' called when server was not active");
                return;
            }

            TargetWakeUp(netIdentity.connectionToClient);
        }

        [TargetRpc]
        private void TargetWakeUp(NetworkConnection conn)
        {
            WakeUp();
            StartCoroutine(DelayedWakeUp());
        }

        private void WakeUp()
        {
            _isWakingUp = true;
            InputEvents.ActiveLayer = InputLayer.Default;
            IsLocked = false;

            bool wasRagdoll = State == PlayerState.Ragdoll;
            if (wasRagdoll)
            {
                _rb.isKinematic = false;
                _rb.constraints = RigidbodyConstraints.None;
                if (sfxPhysicsObject)
                {
                    sfxPhysicsObject.enabled = true;
                }
            }

            State = PlayerState.Ragdoll;

            if (wasRagdoll)
            {
                _rb.AddTorque(transform.right * UnityEngine.Random.Range(-5f, 5f), ForceMode.VelocityChange);
                Vector3 randomDir = UnityEngine.Random.insideUnitSphere;
                randomDir.y = 0f;
                randomDir.Normalize();
                Vector3 force = Vector3.up * 20f + randomDir * 10f;
                _rb.AddForce(force, ForceMode.VelocityChange);
                return;
            }

            _rb.AddTorque(transform.right * UnityEngine.Random.Range(-5f, 5f), ForceMode.VelocityChange);
            _rb.AddForce(Vector3.up * 15f + -transform.up * 10f, ForceMode.VelocityChange);
        }

        private IEnumerator DelayedWakeUp()
        {
            yield return new WaitForSeconds(3f);
            IsLocked = false;
            InputEvents.ActiveLayer = InputLayer.Default;
            _isWakingUp = false;
        }

        public void TriggerRagdoll()
        {
            if (IsLocked || State != PlayerState.Free)
            {
                return;
            }

            State = PlayerState.Ragdoll;
            _rb.AddTorque(
                new Vector3(
                    UnityEngine.Random.Range(-5f, 5f),
                    UnityEngine.Random.Range(-5f, 5f),
                    UnityEngine.Random.Range(-5f, 5f)
                ),
                ForceMode.VelocityChange
            );
            _rb.AddForce(Vector3.up * 10f + LookRotation * Vector3.forward * 10f, ForceMode.VelocityChange);
        }

        private void OnLandFeedback(float fallImpact)
        {
            OnClientLanded?.Invoke(fallImpact);
            CmdOnLand(fallImpact);
        }

        [Command]
        private void CmdOnLand(float fallImpact)
        {
            RpcOnLand(fallImpact);
        }

        [ClientRpc]
        private void RpcOnLand(float fallImpact)
        {
            if (isLocalPlayer)
            {
                return;
            }

            OnClientLanded?.Invoke(fallImpact);
        }

        private void OnJumpFeedback(bool wasGrounded)
        {
            OnClientJumped?.Invoke(wasGrounded);
            CmdOnJump(wasGrounded);
        }

        [Command]
        private void CmdOnJump(bool wasGrounded)
        {
            RpcOnJump(wasGrounded);
        }

        [ClientRpc]
        private void RpcOnJump(bool wasGrounded)
        {
            if (isLocalPlayer)
            {
                return;
            }

            OnClientJumped?.Invoke(wasGrounded);
        }
    }
}
