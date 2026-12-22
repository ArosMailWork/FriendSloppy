// Emotes feature: hold the emote key -> wheel opens, move the mouse to pick a slot, release -> the emote plays on the round hands
// (PlayerHands.PlayGesture) and on every other client. Only the owner reads input. The UI (EmoteWheelUI) is a separate component
// that listens to LocalWheelOpened/LocalWheelClosed/SelectionChanged. Extend: add EmoteSOs to the library; no code needed.
// Docs: .claude/features/emotes.md
using System;
using FriendSloppy.Features.Hands;
using FriendSloppy.Input;
using FriendSloppy.PlayerFeatures;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.Emotes
{
    public class PlayerEmotes : NetworkBehaviour, IPlayerFeature
    {
        [SerializeField] private EmoteLibrarySO library;        // wheel slots, in order
        [Tooltip("Mouse travel (accumulated delta, pixels) beyond which a slot is selected; below it = nothing selected (release = cancel).")]
        [SerializeField] private float deadzone = 40f;
        [Tooltip("Maximum length of the accumulated mouse vector, so the selection can change direction quickly.")]
        [SerializeField] private float maxRadius = 150f;
        [Tooltip("Server: minimum seconds between two emotes of the same player (anti spam).")]
        [SerializeField] private float serverCooldown = 0.5f;

        /// <summary>Raised on the local player's PlayerEmotes when the wheel opens / closes (the wheel UI listens).</summary>
        public static event Action<PlayerEmotes> LocalWheelOpened;
        public static event Action<PlayerEmotes> LocalWheelClosed;

        /// <summary>Selected slot index, -1 = none. Raised while the wheel is open.</summary>
        public event Action<int> SelectionChanged;

        private PlayerContext _ctx;
        private PlayerHands _hands;
        private Vector2 _pointer;
        private bool _subscribed;
        private float _nextServerTime;

        public EmoteLibrarySO Library => library;
        public bool IsWheelOpen { get; private set; }
        public int SelectedIndex { get; private set; } = -1;

        public void Init(PlayerContext context)
        {
            _ctx = context;
            _hands = _ctx.Get<PlayerHands>();
            if (!_ctx.IsLocal || _subscribed) return;

            _subscribed = true;
            InputEvents.OnEmoteWheelEvent += OnWheelKey;
            InputEvents.OnAimEvent += OnAim;
            if (_hands != null) _hands.GestureFinished += OnGestureFinished;
        }

        public void Shutdown()
        {
            if (_subscribed)
            {
                _subscribed = false;
                InputEvents.OnEmoteWheelEvent -= OnWheelKey;
                InputEvents.OnAimEvent -= OnAim;
                if (_hands != null) _hands.GestureFinished -= OnGestureFinished;
            }

            CloseWheel();
            if (_hands != null) _hands.StopGesture();
            _ctx?.ReleaseHands(this);
            _ctx = null;
        }

        private void OnDisable()
        {
            if (IsWheelOpen) CloseWheel();
        }

        private void Update()
        {
            // Ragdoll / lock / an item grabbed while the wheel is open: cancel it.
            if (IsWheelOpen && (_ctx == null || _ctx.IsActionBlocked || _ctx.HandsBusy)) CloseWheel();
        }

        // ------------------------------------------------------------------ local input

        private void OnWheelKey(bool pressed)
        {
            if (pressed) OpenWheel();
            else if (IsWheelOpen)
            {
                int index = SelectedIndex;
                CloseWheel();
                if (index >= 0) TryPlay(index);
            }
        }

        private void OpenWheel()
        {
            if (!enabled || IsWheelOpen || _hands == null || library == null || library.Count == 0) return;
            if (_ctx.IsActionBlocked || _ctx.HandsBusy || _ctx.IsLookBlocked) return; // look blocked = another wheel is open

            IsWheelOpen = true;
            _pointer = Vector2.zero;
            SelectedIndex = -1;
            _ctx.SetLookBlocked(this, true); // the mouse picks a slot instead of turning the camera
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
            int index = PickSlot(_pointer);
            if (index == SelectedIndex) return;

            SelectedIndex = index;
            SelectionChanged?.Invoke(index);
        }

        /// <summary>Slot 0 is at the top, then clockwise. Aim delta y is up on screen. -1 inside the deadzone.</summary>
        private int PickSlot(Vector2 pointer)
        {
            if (pointer.magnitude < deadzone) return -1;

            float angle = Mathf.Atan2(pointer.x, pointer.y) * Mathf.Rad2Deg; // 0 = up, clockwise positive
            if (angle < 0f) angle += 360f;
            float slice = 360f / library.Count;
            return Mathf.RoundToInt(angle / slice) % library.Count;
        }

        // ------------------------------------------------------------------ play

        private void TryPlay(int index)
        {
            EmoteSO emote = library != null ? library.Get(index) : null;
            if (emote == null || emote.clip == null || _hands == null) return;
            if (_ctx.IsActionBlocked || _ctx.HandsBusy || !_ctx.TryClaimHands(this)) return;

            if (!_hands.PlayGesture(emote.clip))
            {
                _ctx.ReleaseHands(this);
                return;
            }

            CmdPlayEmote(index);
        }

        private void OnGestureFinished() => _ctx?.ReleaseHands(this);

        [Command]
        private void CmdPlayEmote(int index)
        {
            if (library == null || library.Get(index) == null) return;
            if (Time.time < _nextServerTime) return;

            _nextServerTime = Time.time + serverCooldown;
            RpcPlayEmote(index);
        }

        [ClientRpc(includeOwner = false)]
        private void RpcPlayEmote(int index)
        {
            EmoteSO emote = library != null ? library.Get(index) : null;
            if (emote != null && _hands != null) _hands.PlayGesture(emote.clip);
        }
    }
}
