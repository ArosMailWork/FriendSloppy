// A playable instrument (giant piano, big harp): a list of notes on one play surface. E plays the note under the crosshair;
// with "steppable" on, walking onto a key plays it too. The player hears it at once, the server relays it to the others.
// New instrument = new layout in InstrumentMaths + these settings in a builder. Disable the component to switch it off.
using System;
using System.Collections.Generic;
using FriendSloppy.Features.Interact;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.Instruments
{
    public class Instrument : NetworkBehaviour, IInteractable
    {
        [Header("Notes")]
        [SerializeField] private InstrumentSound sound;
        [Tooltip("Keys/strings: pitch and rectangle on the surface (local metres).")]
        [SerializeField] private NoteArea[] notes = Array.Empty<NoteArea>();
        [Tooltip("The moving part of each note, same order.")]
        [SerializeField] private Renderer[] visuals = Array.Empty<Renderer>();

        [Header("Play surface")]
        [Tooltip("On: notes lie in the local x/y plane (harp). Off: x/z, on the floor (piano).")]
        [SerializeField] private bool upright;
        [Tooltip("Local height of the floor keys' top.")]
        [SerializeField] private float surfaceHeight;
        [Tooltip("How much higher the black keys are.")]
        [SerializeField] private float raisedHeight;
        [Tooltip("Walking onto a key plays it.")]
        [SerializeField] private bool steppable;
        [Tooltip("How far past its edge the current key is kept (m).")]
        [SerializeField] private float stepMargin = 0.04f;

        [Header("Sound and network")]
        [SerializeField, Range(0f, 1f)] private float volume = 0.35f;
        [Tooltip("Metres from which a note is silent.")]
        [SerializeField] private float range = 20f;
        [Tooltip("Server rejects a note played by a player farther than this from it (m).")]
        [SerializeField] private float maxUseDistance = 6f;
        [Tooltip("Notes per second the server relays for one player...")]
        [SerializeField] private float notesPerSecond = 12f;
        [Tooltip("...after this many at once.")]
        [SerializeField] private int noteBurst = 8;

        [Header("Feedback")]
        [Tooltip("How far a played key sinks (m).")]
        [SerializeField] private float dip;
        [Tooltip("How far a played string swings sideways (m).")]
        [SerializeField] private float shake;
        [Tooltip("Seconds the movement and glow last.")]
        [SerializeField] private float feedbackTime = 0.35f;
        [SerializeField] private Color glow = new Color(1f, 0.85f, 0.2f);
        [Tooltip("How much the aimed note is tinted (0..1).")]
        [SerializeField, Range(0f, 1f)] private float hoverTint = 0.35f;

        [Header("Prompt")]
        [SerializeField] private string displayName = "Instrument";
        [SerializeField] private string prompt = "[E] Play";

        private const float StepHeightTolerance = 0.15f; // feet this close to the key tops = standing on them

        private readonly NoteRateLimiter _limiter = new NoteRateLimiter(); // server
        private readonly Dictionary<int, float> _playing = new Dictionary<int, float>(); // note -> time it was played
        private readonly List<int> _finished = new List<int>();
        private Vector3[] _rest;
        private Color[] _colors;
        private MaterialPropertyBlock _block;
        private Collider _playerCollider;
        private int _steppedKey = -1;
        private int _hovered = -1;

        /// <summary>Raised on this copy for every note heard or shown: note index.</summary>
        public event Action<int> NotePlayed;

        /// <summary>Editor builders: sets what makes this instrument a piano or a harp.</summary>
        public void Configure(InstrumentSound noteSound, NoteArea[] layout, Renderer[] noteVisuals, bool isUpright, float height,
            float raised, bool canStep, float keyDip, float stringShake, string title)
        {
            sound = noteSound;
            notes = layout;
            visuals = noteVisuals;
            upright = isUpright;
            surfaceHeight = height;
            raisedHeight = raised;
            steppable = canStep;
            dip = keyDip;
            shake = stringShake;
            displayName = title;
        }

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            _rest = new Vector3[visuals.Length];
            _colors = new Color[visuals.Length];
            for (int i = 0; i < visuals.Length; i++)
            {
                _rest[i] = visuals[i].transform.localPosition;
                _colors[i] = visuals[i].sharedMaterial != null ? visuals[i].sharedMaterial.color : Color.white;
            }
        }

        private void OnDisable()
        {
            _playing.Clear();
            _steppedKey = _hovered = -1;
            for (int i = 0; _rest != null && i < visuals.Length; i++) Show(i, 0f, 0f);
        }

        private void Update()
        {
            if (steppable) Step();
            Hover();
            Animate();
        }

        // ---- playing ----

        // Decided by the walker's own copy only.
        private void Step()
        {
            NetworkIdentity player = NetworkClient.active ? NetworkClient.localPlayer : null;
            if (player == null) return;
            if (_playerCollider == null || _playerCollider.gameObject != player.gameObject) _playerCollider = player.GetComponent<Collider>();
            if (_playerCollider == null) return;

            Bounds body = _playerCollider.bounds;
            Vector3 feet = transform.InverseTransformPoint(new Vector3(body.center.x, body.min.y, body.center.z));
            bool standing = feet.y > surfaceHeight - StepHeightTolerance && feet.y < surfaceHeight + raisedHeight + StepHeightTolerance;
            int key = standing ? InstrumentMaths.SteppedKey(notes, _steppedKey, new Vector2(feet.x, feet.z), stepMargin) : -1;
            if (key != _steppedKey && key >= 0) PlayLocal(key);
            _steppedKey = key;
        }

        private void PlayLocal(int note)
        {
            Sound(note);
            if (NetworkClient.active) CmdPlay((byte)note);
        }

        [Command(requiresAuthority = false)]
        private void CmdPlay(byte note, NetworkConnectionToClient sender = null)
        {
            if (!enabled || note >= notes.Length || sender == null || sender.identity == null) return;
            if (Vector3.Distance(sender.identity.transform.position, NotePosition(note)) > maxUseDistance) return;
            if (!_limiter.Allow(sender.connectionId, Time.unscaledTime, notesPerSecond, noteBurst)) return;

            foreach (NetworkConnectionToClient other in NetworkServer.connections.Values)
                if (other != sender && other.isReady) TargetPlay(other, note);
        }

        [TargetRpc]
        private void TargetPlay(NetworkConnectionToClient target, byte note)
        {
            if (enabled && note < notes.Length) Sound(note);
        }

        private void Sound(int note)
        {
            _playing[note] = Time.time;
            InstrumentAudio.Play(sound, notes[note].midi, NotePosition(note), volume, range);
            NotePlayed?.Invoke(note);
        }

        private Vector3 NotePosition(int note)
        {
            Vector2 c = notes[note].area.center;
            return transform.TransformPoint(upright ? new Vector3(c.x, c.y, 0f)
                : new Vector3(c.x, surfaceHeight + (notes[note].raised ? raisedHeight : 0f), c.y));
        }

        // ---- aiming ----

        // The note under the crosshair of the local view, -1 = none.
        private int AimedNote()
        {
            Camera view = Camera.main;
            if (view == null) return -1;

            Vector3 from = transform.InverseTransformPoint(view.transform.position);
            Vector3 along = transform.InverseTransformDirection(view.transform.forward);
            if (upright) return NoteOnPlane(from, along, 2, 0f);

            int top = raisedHeight > 0f ? NoteOnPlane(from, along, 1, surfaceHeight + raisedHeight) : -1;
            return top >= 0 && notes[top].raised ? top : NoteOnPlane(from, along, 1, surfaceHeight);
        }

        private int NoteOnPlane(Vector3 from, Vector3 along, int axis, float level)
        {
            if (Mathf.Abs(along[axis]) < 0.0001f) return -1;
            float t = (level - from[axis]) / along[axis];
            if (t < 0f) return -1;
            Vector3 p = from + along * t;
            return InstrumentMaths.NoteAt(notes, new Vector2(p.x, upright ? p.y : p.z));
        }

        // ---- visuals ----

        private void Hover()
        {
            int hovered = IsBeingHovered ? AimedNote() : -1;
            if (hovered == _hovered) return;

            if (_hovered >= 0 && !_playing.ContainsKey(_hovered)) Show(_hovered, 0f, 0f);
            _hovered = hovered;
            if (hovered >= 0 && !_playing.ContainsKey(hovered)) Show(hovered, 0f, hoverTint);
        }

        private void Animate()
        {
            if (_playing.Count == 0) return;

            foreach (KeyValuePair<int, float> note in _playing)
            {
                float left = 1f - (Time.time - note.Value) / feedbackTime;
                if (left > 0f) Show(note.Key, left, left);
                else _finished.Add(note.Key);
            }

            foreach (int note in _finished)
            {
                _playing.Remove(note);
                Show(note, 0f, note == _hovered ? hoverTint : 0f);
            }

            _finished.Clear();
        }

        private void Show(int note, float motion, float light)
        {
            if (note >= visuals.Length || visuals[note] == null) return;

            visuals[note].transform.localPosition = _rest[note]
                + Vector3.down * (dip * motion)
                + Vector3.right * (shake * motion * Mathf.Sin(Time.time * 120f));
            Color color = Color.Lerp(_colors[note], glow, light);
            _block.SetColor("_Color", color);
            _block.SetColor("_BaseColor", color);
            visuals[note].SetPropertyBlock(_block);
        }

        // ---- IInteractable (PlayerInteract finds it on the play surface's collider) ----

        public event Action<IInteractable> OnInteractableChanged { add { } remove { } } // the prompt never changes
        public float HoldDuration { get; set; }
        public bool HoldInteract { get; set; }
        public bool IsInteractable { get => enabled; set => enabled = value; }
        public bool MeetRequirements { get; set; } = true;
        public bool IsBeingHovered { get; set; }
        public bool IsBeingHold { get; set; }
        public float HoldProgress { get; set; }
        public string TooltipMessage { get => prompt; set => prompt = value; }
        public string InteractableName { get => displayName; set => displayName = value; }
        public InteractionCursorType CursorType { get; set; } = InteractionCursorType.Interact;

        public void OnHover(PlayerInteract playerInteract) => IsBeingHovered = enabled;
        public void OnHoverExit(PlayerInteract playerInteract) => IsBeingHovered = false;
        public void OnHold(PlayerInteract playerInteract) { }
        public void OnHoldExit(PlayerInteract playerInteract) { }

        public void OnInteract(PlayerInteract playerInteract)
        {
            int note = AimedNote();
            if (enabled && note >= 0) PlayLocal(note);
        }

        public void ServerOnHover(PlayerInteract playerInteract) { }
        public void ServerOnHoverExit(PlayerInteract playerInteract) { }
        public void ServerOnHold(PlayerInteract playerInteract) { }
        public void ServerOnHoldExit(PlayerInteract playerInteract) { }
        public void ServerOnInteract(PlayerInteract playerInteract) { }
        public void RpcOnInteract(PlayerInteract playerInteract) { }
    }
}
