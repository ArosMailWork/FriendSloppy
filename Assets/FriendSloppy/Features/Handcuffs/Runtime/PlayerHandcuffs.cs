// Handcuffs feature, on the player prefab (added by HandcuffsBuilder). Cuffed = every action feature is blocked (PlayerContext.SetBlocked,
// walking / looking / jumping / talking stay), the held item drops, everybody sees cuffs on the hands, and a friend frees the player by
// holding E on them. Server authoritative, no time limit. Use: ICuffable.ServerCuff(); subscribe ServerAllCuffed for "everybody caught".
using System;
using System.Collections.Generic;
using System.Linq;
using FriendSloppy.Features.Interact;
using FriendSloppy.PlayerFeatures;
using Mirror;
using TMPro;
using UnityEngine;

namespace FriendSloppy.Features.Handcuffs
{
    public class PlayerHandcuffs : InteractableBase, IPlayerFeature, ICuffable
    {
        private const float AllCuffedCheckInterval = 0.5f; // also catches "the last free player left"

        [SerializeField] private HandcuffsSettings settings;
        [Tooltip("Trigger collider a friend aims at; on only while cuffed.")]
        [SerializeField] private Collider aimTarget;
        [Tooltip("Parent of the cuff visuals; on only while cuffed.")]
        [SerializeField] private GameObject cuffs;
        [SerializeField] private Transform leftHand, rightHand;
        [SerializeField] private Transform leftRing, rightRing, rope;
        [SerializeField] private TMP_Text hudText;

        [SyncVar(hook = nameof(OnCuffedChanged))] private bool _cuffed;

        /// <summary>Server: every connected player is handcuffed. Raised once each time that becomes true.</summary>
        public static event Action ServerAllCuffed;
        private static bool _allCuffedRaised;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() // domain reload is off in Play mode
        {
            ServerAllCuffed = null;
            _allCuffedRaised = false;
        }

        private PlayerContext _context;
        private float _nextCheck;
        private readonly Dictionary<PlayerInteract, double> _holds = new Dictionary<PlayerInteract, double>(); // server
        private readonly List<PlayerInteract> _gone = new List<PlayerInteract>();

        public bool IsCuffed => _cuffed;
        public override bool HoldInteract { get => true; set { } }
        public override float HoldDuration { get => settings.freeSeconds; set { } }
        public override bool PlaysPressAnimation => false;

        protected override void OnAwake()
        {
            InteractableName = "Handcuffed friend";
            TooltipMessage = "[E] Hold to free";
            IsInteractable = false;
            Show(false);
        }

        public void Init(PlayerContext context)
        {
            _context = context;
            _context.SetBlocked(this, _cuffed); // late joiners: already cuffed
        }

        public void Shutdown() => _context = null;

        public override void OnStartServer() => _allCuffedRaised = false;

        public override void OnStartClient()
        {
            base.OnStartClient();
            Apply(_cuffed);
        }

        [Server]
        public void ServerCuff()
        {
            if (_cuffed || OutOfPlay.Is(this)) return;
            _cuffed = true;
            Apply(true);
            _holds.Clear();
            _context?.RaiseServerKnockedBack(Vector3.zero); // whoever holds something for this player lets go (HandItems)
            ServerCheckAllCuffed();
        }

        [Server]
        public void ServerFree()
        {
            _cuffed = false;
            Apply(false);
            _holds.Clear();
            _allCuffedRaised = false;
        }

        // ---- rescue (server) ----

        [Server]
        public override void ServerOnHold(PlayerInteract rescuer)
        {
            if (_cuffed && CanFree(rescuer)) _holds[rescuer] = NetworkTime.time;
        }

        // Releasing E also ends a finished hold (hold exit arrives just before interact), so the time is checked here.
        [Server]
        public override void ServerOnInteract(PlayerInteract rescuer)
        {
            if (!_cuffed || !CanFree(rescuer) || !_holds.TryGetValue(rescuer, out double start)) return;
            if (CuffRules.HoldDone(start, NetworkTime.time, settings.freeSeconds, settings.holdTolerance)) ServerFree();
        }

        private bool CanFree(PlayerInteract rescuer) =>
            rescuer && rescuer.netIdentity != netIdentity && !rescuer.IsBlockedOnServer
            && IsPlayerInRange(rescuer, transform.position, settings.freeRange);

        [Server]
        private void ServerCheckAllCuffed()
        {
            bool all = CuffRules.AllCuffed(NetworkServer.connections.Values.Where(c => !OutOfPlay.Is(c.identity)).Select(c =>
                c.identity && c.identity.TryGetComponent(out ICuffable player) && player.IsCuffed));
            if (all && !_allCuffedRaised) ServerAllCuffed?.Invoke();
            _allCuffedRaised = all;
        }

        // ---- every copy ----

        private void Update()
        {
            if (isServer && _cuffed)
            {
                // Moving away breaks the rescue off.
                _gone.Clear();
                foreach (PlayerInteract rescuer in _holds.Keys)
                    if (!CanFree(rescuer)) _gone.Add(rescuer);
                foreach (PlayerInteract rescuer in _gone) _holds.Remove(rescuer);

                if (Time.time >= _nextCheck)
                {
                    _nextCheck = Time.time + AllCuffedCheckInterval;
                    ServerCheckAllCuffed();
                }
            }

            UpdateHud();
        }

        private void UpdateHud()
        {
            if (!hudText) return;
            bool victim = _cuffed && isLocalPlayer;
            bool rescuing = _cuffed && !isLocalPlayer && IsBeingHold;
            hudText.enabled = victim || rescuing;
            if (victim) hudText.text = settings.victimText;
            else if (rescuing) hudText.text = string.Format(settings.freeingText, Mathf.RoundToInt(HoldProgress * 100f));
        }

        // Cuffs follow the hands (which move), the rope stretches between them.
        private void LateUpdate()
        {
            if (!_cuffed || !leftHand || !rightHand) return;
            leftRing.SetPositionAndRotation(leftHand.position, leftHand.rotation);
            rightRing.SetPositionAndRotation(rightHand.position, rightHand.rotation);

            Vector3 line = rightHand.position - leftHand.position;
            rope.position = leftHand.position + line * 0.5f;
            if (line.sqrMagnitude > 1e-6f) rope.rotation = Quaternion.LookRotation(line);
            Vector3 scale = rope.localScale;
            rope.localScale = new Vector3(scale.x, scale.y, line.magnitude);
        }

        private void OnCuffedChanged(bool oldValue, bool newValue) => Apply(newValue);

        // Idempotent: called by the server setter and by the SyncVar hook.
        private void Apply(bool cuffed)
        {
            _context?.SetBlocked(this, cuffed);
            IsInteractable = cuffed && !isLocalPlayer;
            Show(cuffed);
        }

        private void Show(bool cuffed)
        {
            if (aimTarget) aimTarget.enabled = cuffed && !isLocalPlayer; // never in the way of your own probes
            if (cuffs) cuffs.SetActive(cuffed);
        }
    }
}
