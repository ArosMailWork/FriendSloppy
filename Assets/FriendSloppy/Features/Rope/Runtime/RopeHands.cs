// Rope feature, on the player prefab (RopeBuilder.AddToPlayer): hold E on a knocked-out body with a rope selected to tie it,
// hold E on a tied body to untie it. The client aims and times the hold, the server checks everything again. Its small
// screen text (prompt, progress, refusal, own countdown) is made in code.
using FriendSloppy.Features.Grab;
using FriendSloppy.Features.HandItems;
using FriendSloppy.Features.Interact;
using FriendSloppy.Input;
using FriendSloppy.PlayerFeatures;
using Mirror;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FriendSloppy.Features.Rope
{
    public class RopeHands : NetworkBehaviour, IPlayerFeature, ICarryVeto
    {
        private const float HoldTolerance = 0.25f; // network jitter between "start" and "done"
        private const float RangeSlack = 1.2f;     // server: the body's pivot may be farther than the point aimed at

        [SerializeField] private RopeSettings settings;

        private PlayerContext _context;
        private NetworkIdentity _target; // local: body of the running hold
        private float _held;
        private bool _armed;             // E was up: a key already held does not count
        private TMP_Text _text;

        private NetworkIdentity _serverTarget;
        private double _serverStart;

        private RopeSettings Settings => RopeSettings.Or(settings);

        public void Init(PlayerContext context) => _context = context;

        public void Shutdown()
        {
            if (_text) Destroy(_text.canvas.gameObject);
            _context = null;
        }

        private bool HasRope
        {
            get
            {
                PlayerInventory inventory = _context?.Get<PlayerInventory>();
                return inventory && inventory.holdingItem is RopeItem;
            }
        }

        public bool BlocksCarry(GameObject target) =>
            target.TryGetComponent(out Tieable body) && (body.IsTied || HasRope);

        private void Update()
        {
            if (!isLocalPlayer || _context == null) return;

            if (!InputEvents.IsInteractPressed) _armed = true;

            string message = "";
            RopeAction action = RopeAction.None;
            NetworkIdentity target = Aim();
            if (target)
            {
                if (target.TryGetComponent(out Tieable body))
                    action = RopeRules.Decide(HasRope, body.Down, body.IsTied);
                else if (HasRope && target.TryGetComponent(out ITieRefuser refuser))
                    message = refuser.TieRefusal;
            }

            if (action == RopeAction.None || !_armed || !InputEvents.IsInteractPressed || target != _target)
            {
                _held = 0f;
                _target = target;
                if (action == RopeAction.Tie) message = "Hold [E] to tie";
                else if (action == RopeAction.Untie) message = "Hold [E] to untie";
            }

            if (action != RopeAction.None && _armed && InputEvents.IsInteractPressed)
            {
                float seconds = action == RopeAction.Tie ? Settings.tieHoldSeconds : Settings.untieHoldSeconds;
                if (_held <= 0f) CmdStart(target);
                _held += Time.deltaTime;
                message = $"{(action == RopeAction.Tie ? "Tying" : "Untying")}... {Mathf.RoundToInt(Mathf.Clamp01(_held / seconds) * 100f)}%";
                if (_held >= seconds)
                {
                    CmdFinish(target);
                    _held = 0f;
                    _armed = false;
                }
            }

            if (TryGetComponent(out Tieable self) && self.IsTied) message = $"You are tied: {self.SecondsLeft}s";
            Say(message);
        }

        // The body under the crosshair, or null while E means something else.
        private NetworkIdentity Aim()
        {
            PlayerGrabber grabber = PlayerGrabber.Local;
            if (_context.IsActionBlocked || !grabber || grabber.IsHolding) return null;
            PlayerInteract interact = _context.Get<PlayerInteract>();
            if (interact && interact.TargetInteractable is { IsInteractable: true }) return null; // e.g. cuffs come first
            if (!grabber.TryAim(Settings.reach, out RaycastHit hit)) return null;

            NetworkIdentity target = hit.collider.GetComponentInParent<NetworkIdentity>();
            return target != netIdentity ? target : null;
        }

        private bool CanReach(NetworkIdentity target) =>
            target && target != netIdentity && _context != null && !_context.IsActionBlocked
            && Vector3.Distance(_context.ViewPoint.position, target.transform.position) <= Settings.reach + RangeSlack;

        [Command]
        private void CmdStart(NetworkIdentity target)
        {
            _serverTarget = target;
            _serverStart = NetworkTime.time;
        }

        [Command]
        private void CmdFinish(NetworkIdentity target)
        {
            NetworkIdentity started = _serverTarget;
            _serverTarget = null;
            if (target != started || !CanReach(target) || !target.TryGetComponent(out Tieable body)) return;

            PlayerInventory inventory = _context.Get<PlayerInventory>();
            bool rope = inventory && inventory.holdingItem is RopeItem;
            RopeAction action = RopeRules.Decide(rope, body.Down, body.IsTied);
            float seconds = action == RopeAction.Tie ? Settings.tieHoldSeconds : Settings.untieHoldSeconds;
            if (action == RopeAction.None || !RopeRules.HoldDone(_serverStart, NetworkTime.time, seconds, HoldTolerance)) return;

            if (action == RopeAction.Untie) body.ServerUntie();
            else if (body.ServerTie()) NetworkServer.Destroy(inventory.ServerDropHoldingItem().gameObject);
        }

        private void Say(string message)
        {
            if (!_text)
            {
                if (message.Length == 0) return;

                var canvas = new GameObject("RopeText").AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                _text = new GameObject("Text").AddComponent<TextMeshProUGUI>();
                _text.transform.SetParent(canvas.transform, false);
                _text.fontSize = 30f;
                _text.alignment = TextAlignmentOptions.Center;
                _text.raycastTarget = false;
                _text.rectTransform.sizeDelta = new Vector2(900f, 60f);
                _text.rectTransform.anchoredPosition = new Vector2(0f, -150f);
            }

            if (_text.text != message) _text.text = message;
        }
    }
}
