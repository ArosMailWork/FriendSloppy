// Ritual feature: a side circle spot. The server activates it for a round; players hold E with chalk to draw it, then press E
// with a candle for each slot. Extend: add a step between drawing and candles in ServerOnInteract / IsComplete.
using FriendSloppy.Features.HandItems;
using FriendSloppy.Features.Interact;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.Ritual
{
    public class SideCircle : InteractableBase
    {
        private const float HoldMargin = 0.4f; // the local hold bar runs a bit longer than the server draw, so the server finishes first

        [SerializeField] private RitualSettings settings;
        [Header("Visuals (built by RitualBuilder)")]
        [Tooltip("Faint floor mark of an active spot.")]
        [SerializeField] private GameObject mark;
        [Tooltip("Pieces of the chalk drawing, in drawing order.")]
        [SerializeField] private GameObject[] strokes;
        [Tooltip("Inactive candle that is copied into every slot.")]
        [SerializeField] private GameObject candleTemplate;
        [Tooltip("Radius (m) of the candle ring.")]
        [SerializeField] private float candleRadius = 0.6f;

        [SyncVar] private bool _active;
        [SyncVar] private float _progress;
        [SyncVar] private int _candles;
        [SyncVar] private int _slots = 3;

        private PlayerInventory _drawer; // server: who is drawing right now
        private PlayerInteract _drawerInteract;
        private GameObject[] _candleViews;
        private Collider _collider;
        private float _holdDuration;
        private (bool, int, int, int) _shown = (true, -1, -1, -1); // forces the first refresh

        public bool IsActive => _active;
        public float DrawProgress => _progress;
        public bool IsDrawn => _progress >= 1f;
        public int CandleCount => _candles;
        public bool IsComplete => _active && IsDrawn && _candles >= _slots;

        private RitualSettings Settings => RitualSettings.Or(settings);

        public override bool HoldInteract => _active && !IsDrawn;

        public override float HoldDuration => IsBeingHold ? _holdDuration : RemainingHold;

        private float RemainingHold => (1f - _progress) * Settings.drawSeconds + HoldMargin;

        protected override void OnAwake()
        {
            _collider = GetComponent<Collider>();
            _candleViews = new GameObject[Mathf.Max(0, Settings.candlesPerCircle)];
            for (int i = 0; i < _candleViews.Length; i++)
            {
                float angle = i * Mathf.PI * 2f / _candleViews.Length;
                _candleViews[i] = Instantiate(candleTemplate, transform);
                _candleViews[i].transform.localPosition = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * candleRadius;
            }
        }

        // Also restores the state when the manager never ran: an untouched spot is invisible.
        private void Start() => Refresh();

        /// <summary>Server: switch the spot on or off for a round; clears its drawing and candles.</summary>
        [Server]
        public void ServerSetActive(bool active)
        {
            _drawer = null;
            _progress = 0f;
            _candles = 0;
            _slots = Mathf.Max(0, Settings.candlesPerCircle);
            _active = active;
        }

        private void Update()
        {
            if (isServer) ServerDraw();
            Refresh();
        }

        private void ServerDraw()
        {
            if (!_drawer) return;
            if (!CanUse(_drawer, _drawerInteract) || IsDrawn || !(_drawer.holdingItem is Chalk))
            {
                _drawer = null;
                return;
            }

            _progress = RitualRules.StepDraw(_progress, Time.deltaTime, Settings.drawSeconds);
            if (!IsDrawn) return;

            ConsumeHeldItem(_drawer); // one chalk draws one circle
            _drawer = null;
        }

        [Server]
        private static void ConsumeHeldItem(PlayerInventory inventory) =>
            NetworkServer.Destroy(inventory.ServerDropHoldingItem().gameObject);

        private bool CanUse(PlayerInventory inventory, PlayerInteract player)
        {
            RitualManager manager = RitualManager.Instance;
            return _active && manager && manager.Running && !inventory.IsBlockedOnServer
                && IsPlayerInRange(player, transform.position, Settings.interactDistance);
        }

        [Server]
        public override void ServerOnHold(PlayerInteract playerInteract)
        {
            if (_drawer || !playerInteract.TryGetComponent(out PlayerInventory inventory)) return;
            if (!CanUse(inventory, playerInteract) || IsDrawn || !(inventory.holdingItem is Chalk)) return;

            _drawer = inventory;
            _drawerInteract = playerInteract;
        }

        [Server]
        public override void ServerOnHoldExit(PlayerInteract playerInteract) => ServerStopDrawing(playerInteract);

        // Looking away sends a hover exit, not a hold exit.
        [Server]
        public override void ServerOnHoverExit(PlayerInteract playerInteract) => ServerStopDrawing(playerInteract);

        private void ServerStopDrawing(PlayerInteract playerInteract)
        {
            if (_drawerInteract == playerInteract) _drawer = null;
        }

        [Server]
        public override void ServerOnInteract(PlayerInteract playerInteract)
        {
            if (!playerInteract.TryGetComponent(out PlayerInventory inventory)) return;
            if (!CanUse(inventory, playerInteract) || !IsDrawn || _candles >= _slots) return;
            if (!(inventory.holdingItem is Candle)) return;

            ConsumeHeldItem(inventory);
            _candles++;
        }

        public override void OnHold(PlayerInteract playerInteract)
        {
            if (!IsBeingHold) _holdDuration = RemainingHold;
            // Without chalk the hold does nothing (the server checks again).
            if (playerInteract.TryGetComponent(out PlayerInventory inventory) && inventory.holdingItem is Chalk) base.OnHold(playerInteract);
        }

        private void Refresh()
        {
            int strokeCount = _active ? Mathf.FloorToInt(_progress * strokes.Length) : 0;
            int candles = _active ? _candles : 0;
            var state = (_active, strokeCount, candles, _slots);
            if (state.Equals(_shown)) return;
            _shown = state;

            _collider.enabled = _active;
            mark.SetActive(_active);
            for (int i = 0; i < strokes.Length; i++) strokes[i].SetActive(i < strokeCount);
            for (int i = 0; i < _candleViews.Length; i++) _candleViews[i].SetActive(i < candles);

            // The setters raise OnInteractableChanged, so the crosshair label follows.
            IsInteractable = _active && !IsComplete;
            if (!IsDrawn) TooltipMessage = "Hold [E] with chalk to draw";
            else TooltipMessage = $"[E] Place candle ({_candles}/{_slots})";
        }
    }
}
