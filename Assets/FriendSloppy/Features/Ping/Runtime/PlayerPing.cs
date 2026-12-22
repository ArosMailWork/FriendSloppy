// Ping feature, player side (IPlayerFeature + NetworkBehaviour). Owner: tap = contextual ping, double tap = danger, hold = wheel.
// Server: validates and relays to everyone. Presentation is separate (PingHud, PingWheelUI) and only listens to the events here.
// Never claims the hands, so it works while holding or grabbing. Docs: .claude/features/ping.md
using System;
using System.Collections.Generic;
using FriendSloppy.Features.Interact;
using FriendSloppy.Input;
using FriendSloppy.PlayerFeatures;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.Ping
{
    /// <summary>One ping as received by this client.</summary>
    public struct PingData
    {
        public PingType Type;
        public Vector3 Point;              // world position when it was made
        public NetworkIdentity Target;     // null = fixed point; otherwise the marker follows it
        public uint OwnerId;               // netId of the player who pinged
        public string OwnerName;
    }

    public class PlayerPing : NetworkBehaviour, IPlayerFeature
    {
        private const float MaxRange = 100f;        // aim ray length (m)
        private const float ServerRangeSlack = 10f; // extra distance the server accepts (player moved since the press)
        private const float MaxTargetOffset = 5f;   // server: a point farther than this from the target does not follow it
        private const float HoldTime = 0.25f;       // press longer than this = wheel (s)
        private const float DoubleTapTime = 0.3f;   // second press this soon after a tap = danger (s)
        private const float Burst = 5f;             // rate limit: pings that can be sent in a row
        private const float RefillPerSecond = 2f;   // rate limit: pings regained per second

        [Tooltip("Mouse travel (accumulated delta, pixels) beyond which a wheel slot is selected; below it = cancel.")]
        [SerializeField] private float deadzone = 40f;
        [Tooltip("Maximum length of the accumulated mouse vector, so the selection can change direction quickly.")]
        [SerializeField] private float maxRadius = 150f;

        /// <summary>Every ping this client should show (own pings included). Also the hook for a sound.</summary>
        public static event Action<PingData> PingShown;
        public static event Action<PlayerPing> LocalWheelOpened;
        public static event Action<PlayerPing> LocalWheelClosed;

        /// <summary>Selected wheel slot, -1 = none (cancel).</summary>
        public event Action<int> SelectionChanged;

        /// <summary>The types offered by the wheel, in slot order.</summary>
        public IReadOnlyList<PingType> WheelTypes => _wheelTypes;
        public bool IsWheelOpen { get; private set; }
        public int SelectedIndex { get; private set; } = -1;

        private struct Aim
        {
            public bool Valid;
            public Vector3 Point;
            public NetworkIdentity Target;
            public byte TypeId; // what a tap would send
        }

        private struct RateLimit
        {
            private float _used;
            private float _lastTime;

            public bool TryTake(float now)
            {
                _used = Mathf.Max(0f, _used - (now - _lastTime) * RefillPerSecond);
                _lastTime = now;
                if (_used + 1f > Burst) return false;

                _used += 1f;
                return true;
            }
        }

        // Number used for "Player n" when no name is known.
        [SyncVar] private int _playerNumber;

        private readonly List<PingType> _wheelTypes = new List<PingType>();
        private readonly RaycastHit[] _hits = new RaycastHit[32];
        private PlayerContext _ctx;
        private bool _subscribed;
        private bool _pressed;
        private float _pressTime;
        private float _tapTime = float.NegativeInfinity; // release time of the last single tap
        private Aim _pressAim;
        private Aim _tapAim;
        private Vector2 _pointer;
        private RateLimit _localLimit;
        private RateLimit _serverLimit;

        // Domain reload is disabled in this project: static events survive Play sessions unless cleared.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            PingShown = null;
            LocalWheelOpened = null;
            LocalWheelClosed = null;
        }

        public void Init(PlayerContext context)
        {
            _ctx = context;
            if (!_ctx.IsLocal || _subscribed) return;

            _wheelTypes.Clear();
            foreach (PingType type in PingTypes.All)
            {
                if (type.InWheel) _wheelTypes.Add(type);
            }

            _subscribed = true;
            InputEvents.OnPingEvent += OnPingButton;
            InputEvents.OnAimEvent += OnAim;
        }

        public void Shutdown()
        {
            if (_subscribed)
            {
                _subscribed = false;
                InputEvents.OnPingEvent -= OnPingButton;
                InputEvents.OnAimEvent -= OnAim;
            }

            Cancel();
            _ctx = null;
        }

        public override void OnStartServer()
        {
            // Smallest number no other connected player uses.
            var used = new HashSet<int>();
            foreach (NetworkConnectionToClient connection in NetworkServer.connections.Values)
            {
                if (connection.identity != null && connection.identity.TryGetComponent(out PlayerPing other) && other != this)
                    used.Add(other._playerNumber);
            }

            int number = 1;
            while (used.Contains(number)) number++;
            _playerNumber = number;
        }

        /// <summary>Display name of a player object; null if it is not a player.</summary>
        public static string NameOf(NetworkIdentity player)
        {
            if (player == null) return null;

            var named = player.GetComponentInChildren<IPlayerName>(true);
            if (named != null && !string.IsNullOrEmpty(named.PlayerName)) return named.PlayerName;

            var ping = player.GetComponentInChildren<PlayerPing>(true);
            return ping != null ? "Player " + ping._playerNumber : null;
        }

        private void OnDisable() => Cancel();

        private void Update()
        {
            if (!_pressed) return;

            // Menu or another input layer took over while the button is down.
            if (InputEvents.ActiveLayer != InputLayer.Default)
            {
                Cancel();
                return;
            }

            if (!IsWheelOpen && Time.unscaledTime - _pressTime >= HoldTime) OpenWheel();
        }

        // ------------------------------------------------------------------ local input

        private void OnPingButton(bool isPressed)
        {
            if (isPressed) Press();
            else Release();
        }

        private void Press()
        {
            if (!enabled || _ctx == null || InputEvents.ActiveLayer != InputLayer.Default) return;

            _pressed = true;
            _pressTime = Time.unscaledTime;
            _pressAim = FindAim();
        }

        private void Release()
        {
            if (!_pressed) return; // cancelled, or pressed while another layer was active
            _pressed = false;

            if (InputEvents.ActiveLayer != InputLayer.Default)
            {
                CloseWheel();
                return;
            }

            if (IsWheelOpen)
            {
                int index = SelectedIndex;
                CloseWheel();
                if (index >= 0) Send(_wheelTypes[index].Id, _pressAim);
                return;
            }

            if (Time.unscaledTime - _pressTime >= HoldTime) return; // held, but the wheel could not open

            if (_pressTime - _tapTime <= DoubleTapTime)
            {
                // Same point as the first tap, so the danger marker replaces it (see PingHud).
                _tapTime = float.NegativeInfinity;
                Send(PingTypes.Danger, _tapAim.Valid ? _tapAim : _pressAim);
                return;
            }

            _tapTime = Time.unscaledTime;
            _tapAim = _pressAim;
            Send(_pressAim.TypeId, _pressAim);
        }

        private void Cancel()
        {
            _pressed = false;
            CloseWheel();
        }

        private void OpenWheel()
        {
            // Look already blocked = another wheel (emotes) is open. Nothing aimed at = nothing to ping.
            if (!_pressAim.Valid || _wheelTypes.Count == 0 || _ctx.IsLookBlocked) return;

            IsWheelOpen = true;
            _tapTime = float.NegativeInfinity;
            _pointer = Vector2.zero;
            SelectedIndex = -1;
            _ctx.SetLookBlocked(this, true);
            LocalWheelOpened?.Invoke(this);
        }

        private void CloseWheel()
        {
            if (!IsWheelOpen) return;

            IsWheelOpen = false;
            SelectedIndex = -1;
            _ctx?.SetLookBlocked(this, false);
            LocalWheelClosed?.Invoke(this);
        }

        private void OnAim(Vector2 delta)
        {
            if (!IsWheelOpen) return;

            _pointer = Vector2.ClampMagnitude(_pointer + delta, maxRadius);
            int index = -1;
            if (_pointer.magnitude >= deadzone)
            {
                float angle = Mathf.Atan2(_pointer.x, _pointer.y) * Mathf.Rad2Deg; // 0 = up, clockwise positive
                if (angle < 0f) angle += 360f;
                index = Mathf.RoundToInt(angle / (360f / _wheelTypes.Count)) % _wheelTypes.Count;
            }

            if (index == SelectedIndex) return;

            SelectedIndex = index;
            SelectionChanged?.Invoke(index);
        }

        // ------------------------------------------------------------------ targeting

        private Aim FindAim()
        {
            Transform view = _ctx.ViewPoint;
            int count = Physics.RaycastNonAlloc(view.position, view.forward, _hits, MaxRange,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            int best = -1;
            for (int i = 0; i < count; i++)
            {
                if (_hits[i].transform.IsChildOf(_ctx.Root.transform)) continue;
                if (best < 0 || _hits[i].distance < _hits[best].distance) best = i;
            }

            if (best < 0) return default;

            Collider hit = _hits[best].collider;
            var aim = new Aim
            {
                Valid = true,
                Point = _hits[best].point,
                Target = hit.GetComponentInParent<NetworkIdentity>(),
                TypeId = PingTypes.GoHere,
            };

            if (hit.GetComponentInParent<PlayerFeatureHost>() != null) aim.TypeId = PingTypes.Player;
            else
            {
                // PlaysPressAnimation is false for pick-up items (see InteractableBase).
                var interactable = hit.GetComponentInParent<InteractableBase>();
                if (interactable != null) aim.TypeId = interactable.PlaysPressAnimation ? PingTypes.Interact : PingTypes.Item;
            }

            return aim;
        }

        // ------------------------------------------------------------------ network

        private void Send(byte typeId, Aim aim)
        {
            if (!aim.Valid || !_localLimit.TryTake(Time.unscaledTime)) return;

            NetworkIdentity target = aim.Target != null && aim.Target.netId != 0 ? aim.Target : null;
            Show(typeId, aim.Point, target); // at once for the owner; the server relays to everyone else
            CmdPing(typeId, aim.Point, target);
        }

        [Command]
        private void CmdPing(byte typeId, Vector3 point, NetworkIdentity target)
        {
            if (PingTypes.Get(typeId) == null || !IsFinite(point)) return;

            float range = MaxRange + ServerRangeSlack;
            if ((point - transform.position).sqrMagnitude > range * range) return;
            if (!_serverLimit.TryTake(Time.unscaledTime)) return;

            if (target != null && (!NetworkServer.spawned.ContainsKey(target.netId)
                                   || (point - target.transform.position).sqrMagnitude > MaxTargetOffset * MaxTargetOffset))
                target = null;

            RpcPing(typeId, point, target);
        }

        [ClientRpc(includeOwner = false)]
        private void RpcPing(byte typeId, Vector3 point, NetworkIdentity target) => Show(typeId, point, target);

        private void Show(byte typeId, Vector3 point, NetworkIdentity target)
        {
            PingType type = PingTypes.Get(typeId);
            if (type == null) return;

            PingShown?.Invoke(new PingData
            {
                Type = type,
                Point = point,
                Target = target,
                OwnerId = netId,
                OwnerName = NameOf(netIdentity),
            });
        }

        private static bool IsFinite(Vector3 v) =>
            !float.IsNaN(v.x + v.y + v.z) && !float.IsInfinity(v.x + v.y + v.z);
    }
}
