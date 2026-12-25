// Ritual feature, on the player prefab (RitualBuilder.AddToPlayer): a player as a living sacrifice. Knocked out or tied they are
// taken by the mana circle; a free player standing in it can hold E to give themselves. Nothing else happens to the player here:
// subscribe ServerPlayerSacrificed to decide what a sacrificed player is, call ServerRestore to bring them back.
using System;
using FriendSloppy.Features.Grab;
using FriendSloppy.Features.Interact;
using FriendSloppy.Input;
using FriendSloppy.PlayerFeatures;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.Ritual
{
    public class SacrificablePlayer : NetworkBehaviour, IPlayerFeature, ISacrificable, IOutOfAction
    {
        private const float HoldTolerance = 0.25f; // network jitter between "start" and "done"
        private const float BodyAimRange = 3f;     // looking at a body this close: E is meant for it

        [SerializeField] private RitualSettings settings;

        [SyncVar] private bool _sacrificed;

        /// <summary>Server: a player was given to the ritual.</summary>
        public static event Action<NetworkIdentity> ServerPlayerSacrificed;

        /// <summary>Local player, for the HUD: self-sacrifice is possible right now, and its hold progress 0..1.</summary>
        public static bool LocalCanOffer { get; private set; }
        public static float LocalProgress { get; private set; }

        private PlayerContext _context;
        private float _held;
        private bool _armed;              // E was up while eligible: a key already held does not count
        private double _startedAt = -1d;  // server

        private RitualSettings Settings => RitualSettings.Or(settings);

        public bool IsSacrificed => _sacrificed;
        public bool IsOutOfAction => _sacrificed;
        public int SacrificeMana => Settings.playerSacrificeMana;

        public bool CanBeSacrificed =>
            !_sacrificed && TryGetComponent(out IGrabGate gate) && gate.CanBeGrabbed
            && !(TryGetComponent(out Grabbable body) && body.IsHeld);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() // domain reload is off in Play mode
        {
            ServerPlayerSacrificed = null;
            LocalCanOffer = false;
            LocalProgress = 0f;
        }

        public void Init(PlayerContext context) => _context = context;

        public void Shutdown()
        {
            if (_context != null && _context.IsLocal) Show(false, 0f);
            _context = null;
        }

        [Server]
        public void ServerSacrifice()
        {
            if (_sacrificed) return;
            _sacrificed = true;
            if (TryGetComponent(out ITieable tie)) tie.ServerUntie();
            ServerPlayerSacrificed?.Invoke(netIdentity);
        }

        [Server]
        public void ServerRestore() => _sacrificed = false;

        private void Update()
        {
            if (!isLocalPlayer || _context == null) return;

            bool eligible = Eligible();
            if (!eligible) _armed = false;
            else if (!InputEvents.IsInteractPressed) _armed = true;

            if (!eligible || !_armed || !InputEvents.IsInteractPressed)
            {
                _held = 0f;
                Show(eligible, 0f);
                return;
            }

            if (_held <= 0f) CmdStart();
            _held += Time.deltaTime;
            if (_held >= Settings.selfSacrificeSeconds)
            {
                CmdFinish();
                _armed = false;
                _held = 0f;
            }

            Show(true, Mathf.Clamp01(_held / Settings.selfSacrificeSeconds));
        }

        private static void Show(bool canOffer, float progress)
        {
            LocalCanOffer = canOffer;
            LocalProgress = progress;
        }

        // Standing free in the circle, carrying nothing, E meaning nothing else.
        private bool Eligible()
        {
            RitualManager manager = RitualManager.Instance;
            if (!manager || !manager.Running || manager.Stage != RitualStage.Sacrifice) return false;
            if (_sacrificed || _context.IsActionBlocked || !ManaCircle.Instance) return false;
            if (!ManaCircle.Instance.Contains(transform.position)) return false;

            PlayerGrabber grabber = PlayerGrabber.Local;
            if (grabber && grabber.IsHolding) return false;
            if (grabber && grabber.TryAim(BodyAimRange, out RaycastHit hit)
                && hit.collider.GetComponentInParent<IGrabGate>() is { CanBeGrabbed: true }) return false;

            PlayerInteract interact = _context.Get<PlayerInteract>();
            IInteractable target = interact ? interact.TargetInteractable : null;
            return target == null || !target.IsInteractable;
        }

        [Command]
        private void CmdStart() => _startedAt = NetworkTime.time;

        [Command]
        private void CmdFinish()
        {
            double started = _startedAt;
            _startedAt = -1d;
            if (started < 0d || NetworkTime.time - started < Settings.selfSacrificeSeconds - HoldTolerance) return;
            if (_sacrificed || (_context != null && _context.IsActionBlocked)) return;
            if (!ManaCircle.Instance || !ManaCircle.Instance.Contains(transform.position)) return;

            if (RitualManager.Instance) RitualManager.Instance.ServerTrySacrifice(this);
        }
    }
}
