// Weapons feature: MeleeWeapon = a hand Item (HandItems) swung with left mouse (a bat, club, frying pan...). The server checks the hit,
// staggers IStaggerable targets (players) and knocks loose rigidbodies away. Add a weapon = a new item prefab with this component + other numbers.
// The pose in the hand is Item.gripPoint/gripEuler; the swing arc (swing* fields) moves the holding hand (IHandSwing), or the Model child
// when the holder has no hands; nothing here animates scale.
using System;
using System.Collections;
using System.Collections.Generic;
using FriendSloppy.Features.HandItems;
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
        [Tooltip("Length of the swing animation (s).")]
        public float swingTime = 0.4f;
        [Tooltip("Moment inside the swing (s after the press) when the server checks the hit.")]
        public float hitDelay = 0.18f;
        [Tooltip("Minimum time between two swings (s).")]
        public float cooldown = 0.7f;

        [Header("Force")]
        [Tooltip("Velocity change given to a staggerable target, along the swing direction (m/s).")]
        public float playerImpulse = 9f;
        [Tooltip("Extra upward velocity change for a staggerable target (m/s).")]
        public float upwardBias = 3f;
        [Tooltip("How long the target tumbles (s). 0 = the target's own default.")]
        public float staggerDuration = 2f;
        [Tooltip("Impulse (N*s, ForceMode.Impulse: heavy props move less) applied to a loose rigidbody.")]
        public float propImpulse = 12f;

        [Header("Swing visual (hand arc around the grip point; the model's +Y axis should run along the weapon)")]
        [Tooltip("Extra rotation (euler, hand space) at the swing curve value 1.")]
        public Vector3 swingEuler = new Vector3(100f, 0f, 35f);
        [Tooltip("Extra position (m) at the swing curve value 1: the hand travels this far (the weapon goes with it).")]
        public Vector3 swingOffset = new Vector3(-0.14f, 0.02f, 0.1f);
        [Tooltip("0..1 over swingTime: how far the swing offset/rotation is applied (negative = wind-up).")]
        public AnimationCurve swingCurve = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.25f, -0.2f), new Keyframe(0.6f, 1f), new Keyframe(1f, 0f));

        /// <summary>Client (every client): something was hit; argument = hit position. Hook sounds / VFX here.</summary>
        public event Action<Vector3> Hit;

        // The model keeps its authored scale (the base class would tween it to 1).
        protected override bool ShowModelOnPickUp => false;

        private const int MaxHits = 32;
        private readonly Collider[] _hits = new Collider[MaxHits];
        private readonly HashSet<object> _hitTargets = new HashSet<object>();
        private float _nextLocalSwing;
        private float _nextServerSwing;
        private float _swingStart;
        private bool _swinging;
        private IHandSwing _swingHand; // the holder's hand while this weapon moves it

        protected override void OnHolderChanged(PlayerInventory oldHolder, PlayerInventory newHolder)
        {
            base.OnHolderChanged(oldHolder, newHolder);
            _swinging = false;
            EndHandSwing();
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
            _swingHand = Holder.Context?.Get<IHandSwing>();
        }

        private void EndHandSwing()
        {
            _swingHand?.SetSwingOffset(Vector3.zero, Quaternion.identity);
            _swingHand = null;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            EndHandSwing();
        }

        // Swing arc while the item is in the hand, pivoting on the grip point. Update (not LateUpdate): HandMotion applies it in LateUpdate.
        private void Update()
        {
            if (!modelTransform || !Holder || isInPocket)
            {
                EndHandSwing();
                return;
            }

            float c = 0f;
            if (_swinging)
            {
                float t = (Time.time - _swingStart) / Mathf.Max(0.01f, swingTime);
                if (t >= 1f) _swinging = false;
                else c = swingCurve.Evaluate(t);
            }

            // Hand available: it makes the arc and the weapon (its child) follows; the Model stays at rest.
            if (_swingHand != null && _swingHand.SetSwingOffset(swingOffset * c, Quaternion.Euler(swingEuler * c)))
            {
                modelTransform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                return;
            }

            // The item root already carries the grip rotation: express the hand-space swing in the root's space.
            Quaternion grip = Quaternion.Euler(gripEuler);
            Quaternion toRoot = Quaternion.Inverse(grip);
            Quaternion swing = toRoot * Quaternion.Euler(swingEuler * c) * grip;
            modelTransform.SetLocalPositionAndRotation(gripPoint - swing * gripPoint + toRoot * (swingOffset * c), swing);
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
            yield return new WaitForSeconds(hitDelay);
            if (Holder != swinger || isInPocket) yield break;

            Transform view = swinger.Context != null && swinger.Context.ViewPoint ? swinger.Context.ViewPoint : swinger.transform;
            Vector3 forward = view.forward;
            Vector3 center = view.position + forward * reach;

            // Horizontal push direction (looking up/down must not change how far a player flies).
            Vector3 flat = Vector3.ProjectOnPlane(forward, Vector3.up);
            Vector3 pushDir = flat.sqrMagnitude > 1e-4f ? flat.normalized : forward;

            int count = Physics.OverlapSphereNonAlloc(center, radius, _hits, hitMask, QueryTriggerInteraction.Ignore);
            _hitTargets.Clear();
            bool hitAnything = false;
            Vector3 hitPoint = center;

            for (int i = 0; i < count; i++)
            {
                Collider col = _hits[i];
                if (col.GetComponentInParent<PlayerInventory>() == swinger) continue; // own body
                if (col.GetComponentInParent<MeleeWeapon>() == this) continue;        // the weapon itself

                IStaggerable staggerable = col.GetComponentInParent<IStaggerable>();
                if (staggerable != null)
                {
                    if (!_hitTargets.Add(staggerable)) continue; // once per swing, however many colliders it has
                    staggerable.ServerStagger(pushDir * playerImpulse + Vector3.up * upwardBias, staggerDuration);
                }
                else
                {
                    Rigidbody rb = col.attachedRigidbody;
                    if (!rb || rb.isKinematic) continue;
                    // A player that cannot be staggered is simulated by its owner: a server force would just be overwritten.
                    if (rb.GetComponentInParent<PlayerFeatureHost>() != null) continue;
                    if (!_hitTargets.Add(rb)) continue;
                    rb.AddForce((pushDir + Vector3.up * 0.2f).normalized * propImpulse, ForceMode.Impulse);
                }

                if (!hitAnything) hitPoint = col.bounds.ClosestPoint(center);
                hitAnything = true;
            }

            if (hitAnything) RpcHit(hitPoint);
        }

        [ClientRpc]
        private void RpcHit(Vector3 point) => Hit?.Invoke(point);
    }
}
