// Ghost feature: the revival altar of the waiting room (scene object, GhostBuilder.AddRevivalAltar). A living player holds E and
// every ghost in the room stands around it alive; with no living player around it happens by itself.
using System.Collections.Generic;
using FriendSloppy.Features.Interact;
using FriendSloppy.PlayerFeatures;
using Mirror;
using TMPro;
using UnityEngine;

namespace FriendSloppy.Features.Ghost
{
    public class RevivalAltar : InteractableBase
    {
        private const float BodyRadius = 0.4f;    // room a revived player needs: capsule radius,
        private const float BodySegment = 0.35f;  // distance between the capsule's sphere centres,
        private const float FloorGap = 0.05f;     // and a little air above the floor
        private const int SpotTries = 32;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private GhostSettings settings;
        [SerializeField] private TMP_Text sign;
        [SerializeField] private Renderer glow;

        [SyncVar] private int _ghosts;

        private readonly Dictionary<PlayerInteract, double> _holds = new Dictionary<PlayerInteract, double>(); // server
        private readonly List<PlayerGhost> _waiting = new List<PlayerGhost>(); // server
        private readonly ReviveTimer _abandoned = new ReviveTimer();
        private MaterialPropertyBlock _block;
        private int _living, _loading; // server
        private int _shown = -1;

        public override bool HoldInteract { get => true; set { } }
        public override float HoldDuration { get => settings.reviveHoldSeconds; set { } }
        public override bool PlaysPressAnimation => false;

        protected override void OnAwake()
        {
            InteractableName = "Revival altar";
            TooltipMessage = "[E] Hold to revive";
            IsInteractable = false;
        }

        public override void OnStartClient()
        {
            // The hover outline takes every child renderer that is active when it is created: keep the text out of it.
            if (sign) sign.gameObject.SetActive(false);
            base.OnStartClient();
            if (sign) sign.gameObject.SetActive(true);
        }

        [Server]
        public override void ServerOnHold(PlayerInteract who)
        {
            if (CanRevive(who)) _holds[who] = NetworkTime.time;
        }

        // The hold exit arrives just before the interact, so the start is kept and the time checked here.
        [Server]
        public override void ServerOnInteract(PlayerInteract who)
        {
            if (!CanRevive(who) || !_holds.TryGetValue(who, out double start)) return;
            if (NetworkTime.time - start < settings.reviveHoldSeconds - settings.holdTolerance) return;

            _holds.Clear();
            ServerReviveAll();
        }

        private bool CanRevive(PlayerInteract who) =>
            who && !who.IsBlockedOnServer && IsPlayerInRange(who, transform.position, settings.reviveRange);

        private void Update()
        {
            if (isServer) ServerTick();
            if (isClient) Show();
        }

        [Server]
        private void ServerTick()
        {
            Count();
            _ghosts = _waiting.Count;
            // A player still loading may be a living one: wait for them.
            bool abandoned = _waiting.Count > 0 && _living == 0 && _loading == 0;
            if (_abandoned.Step(abandoned, Time.deltaTime, settings.autoReviveSeconds)) ServerReviveAll();
        }

        private void Count()
        {
            _waiting.Clear();
            _living = _loading = 0;
            foreach (NetworkConnectionToClient connection in NetworkServer.connections.Values)
            {
                if (!connection.identity) _loading++;
                else if (connection.identity.TryGetComponent(out PlayerGhost player) && player.IsGhost) _waiting.Add(player);
                else _living++;
            }
        }

        [Server]
        private void ServerReviveAll()
        {
            Count();
            int spot = 0;
            foreach (PlayerGhost player in _waiting) player.ServerRevive(FreeSpot(ref spot));
            _waiting.Clear();
            _ghosts = 0;
        }

        // Each spot number is used once, so two revived players never get the same one.
        private Vector3 FreeSpot(ref int next)
        {
            Vector3 up = Vector3.up * BodySegment;
            Vector3 lift = Vector3.up * (BodyRadius + FloorGap);
            Vector3 above = transform.position + Vector3.up * 1.5f;
            while (next < SpotTries)
            {
                Vector3 pivot = transform.position + GhostRules.RingSpot(next++, settings.spotRadius) + lift;
                if (Physics.CheckCapsule(pivot, pivot + up, BodyRadius, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (Physics.Linecast(above, pivot + up, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)
                    && !hit.collider.attachedRigidbody && hit.collider.transform != transform) continue; // behind a wall
                return pivot;
            }

            return above; // crowded: drop in from above
        }

        private void Show()
        {
            if (_shown != _ghosts)
            {
                _shown = _ghosts;
                IsInteractable = _ghosts > 0;
                if (sign) sign.text = string.Format(settings.altarText, _ghosts);
                if (glow)
                {
                    _block ??= new MaterialPropertyBlock();
                    _block.SetColor(BaseColorId, _ghosts > 0 ? settings.glowOn : settings.glowOff);
                    glow.SetPropertyBlock(_block);
                }
            }

            Camera view = Camera.main; // turn the sign to the viewer
            if (sign && view) sign.transform.rotation = Quaternion.LookRotation(sign.transform.position - view.transform.position);
        }
    }
}
