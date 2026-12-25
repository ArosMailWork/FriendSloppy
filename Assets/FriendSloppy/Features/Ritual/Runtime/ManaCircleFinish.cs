// Ritual feature: hold E on the main circle to finish a ready round. Its trigger collider exists for the aim ray only while the
// round is ready, so it never blocks props or aiming otherwise. Put next to ManaCircle (RitualBuilder.AddManaCircle does).
using FriendSloppy.Features.Interact;
using FriendSloppy.PlayerFeatures;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.Ritual
{
    [RequireComponent(typeof(Collider))]
    public class ManaCircleFinish : InteractableBase
    {
        [SerializeField] private RitualSettings settings;

        private Collider _collider;

        private RitualSettings Settings => RitualSettings.Or(settings);

        /// <summary>Hold progress 0..1 of the local player, for the HUD.</summary>
        public static float LocalProgress { get; private set; }

        protected override void OnAwake()
        {
            _collider = GetComponent<Collider>();
            _collider.enabled = false;
            HoldInteract = true;
            HoldDuration = Settings.finishHoldSeconds;
        }

        private void Update()
        {
            _collider.enabled = RitualManager.Instance && RitualManager.Instance.Ready;
            LocalProgress = IsBeingHold ? HoldProgress : 0f;
        }

        private void OnDisable() => LocalProgress = 0f;

        [Server]
        public override void ServerOnInteract(PlayerInteract playerInteract)
        {
            if (RitualManager.Instance && IsPlayerInRange(playerInteract, transform.position, Settings.finishDistance)
                && PlayerActivity.CanAct(playerInteract.gameObject))
                RitualManager.Instance.ServerTryFinish();
        }
    }
}
