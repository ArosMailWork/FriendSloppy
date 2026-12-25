// A bottle Item: left mouse smashes it on the surface in front, a hard hit after a Q throw breaks it too. Breaking
// makes every player nearby drunk. It is never destroyed: "broken" is synced and a room reset makes it whole again.
using System.Collections;
using FriendSloppy.Audio;
using FriendSloppy.Features.HandItems;
using FriendSloppy.Features.Interact;
using FriendSloppy.PlayerFeatures;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.Drunk
{
    public class Bottle : Item, IRoomResettable
    {
        [Header("Break")]
        [Tooltip("Players this close to the break point get drunk (m), the smasher included.")]
        public float drunkRadius = 3f;
        [Tooltip("A thrown bottle breaks when it hits something at least this fast (m/s).")]
        public float breakSpeed = 3f;
        [Tooltip("How far in front of the eye a smash reaches (m).")]
        public float smashReach = 1.4f;

        // Hand motion of a smash: a short lift, then down (offsets in view space).
        private const float LiftTime = 0.12f, HitTime = 0.25f, EndTime = 0.45f;
        private static readonly Vector3 LiftOffset = new Vector3(0f, 0.12f, -0.05f), HitOffset = new Vector3(-0.08f, -0.3f, 0.18f);
        private const float LiftPitch = -30f, HitPitch = 75f;

        [SyncVar(hook = nameof(OnBrokenChanged))] private bool _broken;

        private bool _armed;              // server: thrown and not yet landed
        private PlayerInventory _thrower; // server
        private bool _smashing;           // server: a smash is on its way
        private IHandSwing _hand;         // the holder's hand while this bottle moves it
        private Coroutine _swing;
        private bool _clientReady;        // no pick-up sound for the state a late joiner receives

        public bool IsBroken => _broken;

        protected override bool ShowModelOnPickUp => false;

        public override void OnStartClient()
        {
            base.OnStartClient();
            _clientReady = true;
            if (_broken) ApplyBroken(true);
        }

        public override void OnStopClient()
        {
            base.OnStopClient();
            _clientReady = false;
        }

        protected override void OnHolderChanged(PlayerInventory oldHolder, PlayerInventory newHolder)
        {
            base.OnHolderChanged(oldHolder, newHolder);
            StopSwing();
            if (_clientReady && !oldHolder && newHolder) GameSfx.Play(GameSfx.BottlePickup, transform.position);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            StopSwing();
        }

        // Runs on the holder only (other clients get the motion from RpcSmash).
        protected override void OnUseItem(bool isPressed)
        {
            if (!isPressed || !Holder || !Holder.isLocalPlayer || _swing != null) return;

            _swing = StartCoroutine(SwingRoutine());
            CmdSmash();
        }

        private IEnumerator SwingRoutine()
        {
            _hand = Holder.Context?.Get<IHandSwing>();
            for (float time = 0f; time < EndTime && Holder && !isInPocket; time += Time.deltaTime)
            {
                Vector3 offset;
                float pitch;
                if (time < LiftTime)
                {
                    float k = time / LiftTime;
                    offset = Vector3.Lerp(Vector3.zero, LiftOffset, k);
                    pitch = Mathf.Lerp(0f, LiftPitch, k);
                }
                else if (time < HitTime)
                {
                    float k = (time - LiftTime) / (HitTime - LiftTime);
                    offset = Vector3.Lerp(LiftOffset, HitOffset, k * k);
                    pitch = Mathf.Lerp(LiftPitch, HitPitch, k * k);
                }
                else
                {
                    float k = (time - HitTime) / (EndTime - HitTime);
                    offset = Vector3.Lerp(HitOffset, Vector3.zero, k);
                    pitch = Mathf.Lerp(HitPitch, 0f, k);
                }

                // Without hands the model itself makes the motion.
                if (_hand == null || !_hand.SetSwingOffset(offset, Quaternion.Euler(pitch, 0f, 0f)))
                    modelTransform.localPosition = Quaternion.Inverse(Quaternion.Euler(gripEuler)) * offset;
                yield return null;
            }

            _swing = null;
            StopSwing();
        }

        private void StopSwing()
        {
            if (_swing != null) StopCoroutine(_swing);
            _swing = null;
            _hand?.SetSwingOffset(Vector3.zero, Quaternion.identity);
            _hand = null;
            if (modelTransform) modelTransform.localPosition = Vector3.zero;
        }

        [Command(requiresAuthority = false)]
        private void CmdSmash(NetworkConnectionToClient sender = null)
        {
            // Only the connection that owns the holder, with the bottle in the hand.
            if (!Holder || isInPocket || _broken || _smashing || sender == null || Holder.connectionToClient != sender) return;

            RpcSmash();
            StartCoroutine(ServerSmashRoutine(Holder));
        }

        [ClientRpc]
        private void RpcSmash()
        {
            if (!Holder || Holder.isLocalPlayer || _swing != null) return;
            _swing = StartCoroutine(SwingRoutine());
        }

        private IEnumerator ServerSmashRoutine(PlayerInventory smasher)
        {
            _smashing = true;
            yield return new WaitForSeconds(HitTime);
            _smashing = false;
            if (_broken || Holder != smasher || isInPocket) yield break;

            ServerBreak(SmashPoint(smasher));
        }

        // The surface the player looks at; looking into the air, the ground just in front.
        private Vector3 SmashPoint(PlayerInventory smasher)
        {
            Transform view = smasher.Context != null && smasher.Context.ViewPoint ? smasher.Context.ViewPoint : smasher.transform;
            if (Cast(view.position, view.forward, smashReach, smasher, out Vector3 point)) return point;

            Vector3 front = view.position + view.forward * (smashReach * 0.5f);
            return Cast(front, Vector3.down, 2.5f, smasher, out point) ? point : front;
        }

        private bool Cast(Vector3 origin, Vector3 direction, float distance, PlayerInventory ignore, out Vector3 point)
        {
            point = default;
            float best = float.MaxValue;
            foreach (RaycastHit hit in Physics.RaycastAll(origin, direction, distance, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance >= best || hit.collider.GetComponentInParent<PlayerInventory>() == ignore
                    || hit.collider.GetComponentInParent<Bottle>() == this) continue;
                best = hit.distance;
                point = hit.point;
            }

            return best < float.MaxValue;
        }

        [Server]
        public override void ServerThrow(Vector3 position, Quaternion rotation, Vector3 velocity, Vector3 angularVelocity)
        {
            if (_broken) return;
            _thrower = Holder;
            base.ServerThrow(position, rotation, velocity, angularVelocity);
            _armed = true;
        }

        protected override void OnPickedUp(PlayerInventory playerInventory)
        {
            base.OnPickedUp(playerInventory);
            _armed = false;
        }

        public override void ServerOnInteract(PlayerInteract playerInteract)
        {
            if (!_broken) base.ServerOnInteract(playerInteract);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!NetworkServer.active || !_armed || Holder) return;
            if (_thrower && collision.collider.GetComponentInParent<PlayerInventory>() == _thrower) return;

            _armed = false; // only the first thing it hits counts
            if (collision.relativeVelocity.magnitude >= breakSpeed) ServerBreak(collision.GetContact(0).point);
        }

        [Server]
        private void ServerBreak(Vector3 point)
        {
            if (_broken) return;

            _armed = false;
            ServerDrop(); // no-op when not held
            _broken = true;
            Rb.linearVelocity = Vector3.zero;
            Rb.angularVelocity = Vector3.zero;
            Rb.isKinematic = true;
            ApplyBroken(true);
            RpcBreak(point);

            foreach (NetworkConnectionToClient connection in NetworkServer.connections.Values)
            {
                if (connection?.identity == null) continue;
                var drunk = connection.identity.GetComponentInChildren<DrunkEffect>();
                if (drunk && drunk.isActiveAndEnabled && drunk.IsNear(point, drunkRadius)) drunk.ServerGetDrunk();
            }
        }

        [Server]
        public void ServerOnRoomReset()
        {
            _armed = false;
            ServerDrop();
            if (!_broken) return;

            _broken = false;
            Rb.isKinematic = false;
            ApplyBroken(false);
        }

        private void OnBrokenChanged(bool _, bool broken) => ApplyBroken(broken);

        private void ApplyBroken(bool broken)
        {
            modelTransform.gameObject.SetActive(!broken);
            SetEnableColliders(!broken);
            IsInteractable = !broken;
            if (broken) Rb.isKinematic = true; // stays where it broke; only the server frees it again
        }

        [ClientRpc]
        private void RpcBreak(Vector3 point)
        {
            GameSfx.Play(GameSfx.BottleBreak, point);
            var model = modelTransform.GetComponentInChildren<MeshRenderer>(true);
            BottleShards.Spawn(point, model ? model.sharedMaterial : null);
        }
    }
}
