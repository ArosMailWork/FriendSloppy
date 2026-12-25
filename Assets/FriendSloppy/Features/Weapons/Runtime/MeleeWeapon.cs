// Weapons feature: MeleeWeapon = a hand Item (HandItems) swung with left mouse (a bat, club, frying pan...). The server checks the hit,
// staggers IStaggerable targets (players) and knocks loose rigidbodies away. Add a weapon = a new item prefab with this component + other numbers.
// The pose in the hand is Item.gripPoint/gripEuler; the swing (HorizontalSwing) moves the holding hand (IHandSwing), or the Model child
// when the holder has no hands; nothing here animates scale. An optional Animator on the Model gets the trigger "Swing" in parallel.
using System;
using System.Collections;
using System.Collections.Generic;
using FriendSloppy.Audio;
using FriendSloppy.Features.HandItems;
using FriendSloppy.Features.ItemPush;
using FriendSloppy.PlayerFeatures;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.Weapons
{
    public class MeleeWeapon : Item
    {
        [Header("Hit (server)")]
        [Tooltip("Distance from the eye to the centre of the hit sphere (m).")]
        public float reach = 1f;
        [Tooltip("Radius of the hit sphere (m). The sphere covers reach - radius .. reach + radius in front of the eye.")]
        public float radius = 0.7f;
        [Tooltip("Layers the swing can hit.")]
        public LayerMask hitMask = ~0;

        [Header("Timing")]
        [Tooltip("Minimum time between two swings (s).")]
        public float cooldown = 0.7f;

        [Header("Force")]
        [Tooltip("Velocity change given to a staggerable target, along the swing direction (m/s).")]
        public float playerImpulse = 9f;
        [Tooltip("Extra upward velocity change for a staggerable target (m/s).")]
        public float upwardBias = 3f;
        [Tooltip("How long a target without its own knock-out time (IBatVictim) tumbles (s). 0 = the target's own default.")]
        public float staggerDuration = 2f;
        [Tooltip("Impulse (N*s) on a loose rigidbody: its new speed = impulse / mass, so heavy props move less. Keep below 35 or hit props can stagger players.")]
        public float propImpulse = 20f;
        [Tooltip("Fastest a very light prop flies (m/s).")]
        public float maxPropSpeed = 11f;
        [Tooltip("How much of the push goes sideways with the sweep (the bat swings right to left).")]
        public float sweepSide = 0.35f;
        [Tooltip("Balls (IBatHittable) only: they are checked every physics step this long (s) before and after the hit moment.")]
        public float ballWindow = 0.12f;

        [Header("Swing visual (hand sweep around the grip point; the model's +Y axis should run along the weapon)")]
        public HorizontalSwing swing = new HorizontalSwing();

        /// <summary>Client (every client): something was hit; argument = hit position. Hook sounds / VFX here.</summary>
        public event Action<Vector3> Hit;

        // The model keeps its authored scale (the base class would tween it to 1).
        protected override bool ShowModelOnPickUp => false;

        private const int MaxHits = 32;
        private readonly Collider[] _hits = new Collider[MaxHits];
        private readonly HashSet<object> _hitTargets = new HashSet<object>();
        private readonly HashSet<IBatHittable> _batted = new HashSet<IBatHittable>();
        private float _nextLocalSwing;
        private float _nextServerSwing;
        private float _swingStart;
        private bool _swinging;
        private IHandSwing _swingHand; // the holder's hand while this weapon moves it
        private Animator _modelAnimator; // optional, on the Model
        private static readonly int SwingTrigger = Animator.StringToHash("Swing");

        protected override void OnHolderChanged(PlayerInventory oldHolder, PlayerInventory newHolder)
        {
            base.OnHolderChanged(oldHolder, newHolder);
            StopSwing();
        }

        // Runs on the holder only (the base class also calls it on other clients for the same press: they get the visual from RpcSwing).
        protected override void OnUseItem(bool isPressed)
        {
            if (!isPressed || !Holder || !Holder.isLocalPlayer) return;
            if (Time.time < _nextLocalSwing) return;

            _nextLocalSwing = Time.time + cooldown;
            PlaySwing();
            CmdSwing();
        }

        private void PlaySwing()
        {
            _swingStart = Time.time;
            _swinging = true;
            GameSfx.Play(GameSfx.BatSwing, transform.position);
            _swingHand = Holder.Context?.Get<IHandSwing>();

            if (modelTransform && !_modelAnimator) _modelAnimator = modelTransform.GetComponent<Animator>();
            if (_modelAnimator && _modelAnimator.isActiveAndEnabled) _modelAnimator.SetTrigger(SwingTrigger);
        }

        private void StopSwing()
        {
            if (!_swinging) return;
            _swinging = false;

            _swingHand?.SetSwingOffset(Vector3.zero, Quaternion.identity);
            _swingHand = null;
            if (modelTransform) modelTransform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            StopSwing();
        }

        // Update (not LateUpdate): HandMotion applies the offset in LateUpdate.
        private void Update()
        {
            if (!_swinging) return;

            float time = Time.time - _swingStart;
            if (!modelTransform || !Holder || isInPocket || time >= swing.Duration)
            {
                StopSwing();
                return;
            }

            Vector3 rest = _swingHand?.SwingRestPosition ?? HorizontalSwing.DefaultRest;
            swing.Evaluate(time, rest, gripEuler, out Vector3 offset, out Quaternion rotation);

            // Hand available: it makes the sweep and the weapon (its child) follows.
            if (_swingHand != null && _swingHand.SetSwingOffset(offset, rotation)) return;

            // No hand: the same motion on the Model. The item root already carries the grip rotation.
            Quaternion grip = Quaternion.Euler(gripEuler);
            Quaternion toRoot = Quaternion.Inverse(grip);
            Quaternion local = toRoot * rotation * grip;
            modelTransform.SetLocalPositionAndRotation(gripPoint - local * gripPoint + toRoot * offset, local);
        }

        [Command(requiresAuthority = false)]
        private void CmdSwing(NetworkConnectionToClient sender = null)
        {
            // Only the connection that owns the holder may swing, in hand (not pocket), respecting the cooldown (20 % slack for latency).
            if (!Holder || isInPocket || sender == null || Holder.connectionToClient != sender) return;
            if (Time.time < _nextServerSwing) return;

            _nextServerSwing = Time.time + cooldown * 0.8f;
            RpcSwing();
            StartCoroutine(ServerHitRoutine(Holder));
            StartCoroutine(ServerBallRoutine(Holder));
        }

        [ClientRpc]
        private void RpcSwing()
        {
            // The holder already played it at once.
            if (!Holder || Holder.isLocalPlayer) return;
            PlaySwing();
        }

        // Server only (started from CmdSwing).
        private IEnumerator ServerHitRoutine(PlayerInventory swinger)
        {
            yield return new WaitForSeconds(swing.HitTime(HorizontalSwing.DefaultRest, gripEuler));
            if (Holder != swinger || isInPocket) yield break;

            Transform view = swinger.Context != null && swinger.Context.ViewPoint ? swinger.Context.ViewPoint : swinger.transform;
            Vector3 forward = view.forward;
            Vector3 center = view.position + forward * reach;

            // Horizontal push direction (looking up/down must not change how far a player flies).
            Vector3 flat = Vector3.ProjectOnPlane(forward, Vector3.up);
            Vector3 pushDir = flat.sqrMagnitude > 1e-4f ? flat.normalized : forward;

            int count = Physics.OverlapSphereNonAlloc(center, radius, _hits, hitMask, QueryTriggerInteraction.Ignore);
            _hitTargets.Clear();
            bool hitAnything = false, hitPlayer = false, hitObject = false;
            Vector3 hitPoint = center;

            for (int i = 0; i < count; i++)
            {
                Collider col = _hits[i];
                if (col.GetComponentInParent<PlayerInventory>() == swinger) continue; // own body
                if (col.GetComponentInParent<MeleeWeapon>() == this) continue;        // the weapon itself
                if (col.GetComponentInParent<IBatHittable>() is { IsBattable: true }) continue; // ServerBallRoutine

                IStaggerable staggerable = col.GetComponentInParent<IStaggerable>();
                if (staggerable != null)
                {
                    if (!_hitTargets.Add(staggerable)) continue; // once per swing, however many colliders it has
                    var victim = staggerable as IBatVictim;
                    staggerable.ServerStagger(pushDir * playerImpulse + Vector3.up * upwardBias, victim?.KnockoutSeconds ?? staggerDuration);
                    victim?.ServerHitBy(swinger.transform);
                    hitPlayer = true;
                }
                else
                {
                    Rigidbody rb = col.attachedRigidbody;
                    if (!rb || rb.isKinematic) continue;
                    // A player that cannot be staggered is simulated by its owner: a server force would just be overwritten.
                    if (rb.GetComponentInParent<PlayerFeatureHost>() != null) continue;
                    if (PushMath.BehindWall(view.position, rb.worldCenterOfMass)) continue;
                    if (!_hitTargets.Add(rb)) continue;
                    Vector3 away = (pushDir - Vector3.Cross(Vector3.up, pushDir) * sweepSide + Vector3.up * 0.2f).normalized;
                    rb.AddForce(away * PushMath.HitSpeed(propImpulse, rb.mass, maxPropSpeed), ForceMode.VelocityChange);
                    hitObject = true;
                }

                if (!hitAnything) hitPoint = col.bounds.ClosestPoint(center);
                hitAnything = true;
            }

            if (hitAnything) RpcHit(hitPoint, hitPlayer, hitObject);
        }

        // Server only. A thrown ball crosses the hit sphere in a few physics steps, so one instant is not enough.
        private IEnumerator ServerBallRoutine(PlayerInventory swinger)
        {
            float hitTime = swing.HitTime(HorizontalSwing.DefaultRest, gripEuler);
            yield return new WaitForSeconds(Mathf.Max(0f, hitTime - ballWindow));

            _batted.Clear();
            float end = Time.time + ballWindow * 2f;
            var step = new WaitForFixedUpdate();
            do
            {
                if (Holder != swinger || isInPocket) yield break;

                Transform view = swinger.Context != null && swinger.Context.ViewPoint ? swinger.Context.ViewPoint : swinger.transform;
                Vector3 center = view.position + view.forward * reach;
                int count = Physics.OverlapSphereNonAlloc(center, radius, _hits, hitMask, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    if (!(_hits[i].GetComponentInParent<IBatHittable>() is { IsBattable: true } ball)) continue;
                    Rigidbody rb = _hits[i].attachedRigidbody;
                    if (!rb || rb.isKinematic || PushMath.BehindWall(view.position, rb.worldCenterOfMass)) continue;
                    if (!_batted.Add(ball)) continue; // once per swing

                    ball.ServerBatHit(view.forward);
                    RpcHit(rb.worldCenterOfMass, false, true);
                }

                yield return step;
            } while (Time.time <= end);
        }

        [ClientRpc]
        private void RpcHit(Vector3 point, bool player, bool prop)
        {
            if (player) GameSfx.Play(GameSfx.BatHitPlayer, point);
            if (prop) GameSfx.Play(GameSfx.BatHitObject, point);
            Hit?.Invoke(point);
        }
    }
}
