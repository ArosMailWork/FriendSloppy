// Player feature "drunk": the server sets how long; the local player sees a wavy, swirling screen and everybody hears
// the voice through the Drunk preset. Put it on the player prefab; disable the component to switch the effect off.
using FriendSloppy.PlayerFeatures;
using Mirror;
using ProximityVoice;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FriendSloppy.Features.Drunk
{
    public class DrunkEffect : NetworkBehaviour, IPlayerFeature
    {
        [Header("Time (s)")]
        [Tooltip("How long one bottle keeps a player drunk. Another bottle restarts it, no stacking.")]
        public float duration = 30f;
        [Tooltip("Screen and voice rise from nothing to full in this time.")]
        public float fadeIn = 2f;
        [Tooltip("The screen calms down over the last seconds.")]
        public float screenFadeOut = 2.5f;
        [Tooltip("The voice glides back over the last seconds.")]
        public float voiceFadeOut = 2f;

        [Header("Screen strength (share of the screen; 0 = off)")]
        [Tooltip("Size of the wavy warp.")]
        public float wave = 0.012f;
        [Tooltip("Slow swirl around the centre (radians).")]
        public float swirl = 0.25f;
        [Tooltip("Gentle drifting of the whole view. Only the picture moves, the aim does not.")]
        public float sway = 0.01f;

        [Header("Voice")]
        [Tooltip("Name of the voice preset to use.")]
        public string voicePreset = "Drunk";
        private const int BuiltInDrunkIndex = 6; // used when no preset has that name

        [SyncVar] private double _start;
        [SyncVar] private double _end;

        private PlayerContext _context;
        private DrunkScreenPass _screen;
        private VoicePlayer _voice;
        private bool _voiceOn;       // server
        private int _voiceBefore;    // server: effect to restore
        private float _restoreUntil; // server: Time.time at which that effect would have ended, 0 = never

        /// <summary>0 = sober, 1 = fully drunk. Valid on every copy.</summary>
        public float Strength => DrunkMaths.Strength(NetworkTime.time, _start, _end, fadeIn, screenFadeOut);

        public void Init(PlayerContext context)
        {
            _context = context;
            if (context.IsLocal) RenderPipelineManager.beginCameraRendering += AddScreenPass;
        }

        public void Shutdown()
        {
            RenderPipelineManager.beginCameraRendering -= AddScreenPass;
            _screen?.Dispose();
            _screen = null;
            _context = null;
        }

        private void OnDestroy() => Shutdown();

        /// <summary>Server: is the player's body within <paramref name="radius"/> of <paramref name="point"/>?</summary>
        public bool IsNear(Vector3 point, float radius)
        {
            Vector3 feet = transform.position;
            Vector3 head = _context != null && _context.ViewPoint ? _context.ViewPoint.position : feet;
            return DrunkMaths.InRadius(point, feet, head, radius);
        }

        [Server]
        public void ServerGetDrunk()
        {
            double start = _start, end = _end;
            DrunkMaths.Restart(NetworkTime.time, ref start, ref end, duration, fadeIn, screenFadeOut);
            _start = start;
            _end = end;
        }

        private void Update()
        {
            if (!NetworkServer.active) return;

            bool wanted = NetworkTime.time < _end - voiceFadeOut;
            if (wanted != _voiceOn) ServerSetVoice(wanted);
        }

        private void OnDisable()
        {
            if (NetworkServer.active && _voiceOn) ServerSetVoice(false);
        }

        private void ServerSetVoice(bool drunk)
        {
            _voiceOn = drunk;
            VoiceChatManager voiceChat = VoiceChatManager.Instance;
            if (!_voice) _voice = _context?.Get<VoicePlayer>();
            if (!voiceChat || !_voice || !_voice.isActiveAndEnabled) return; // no voice (or despawning): screen only

            int index = BuiltInDrunkIndex;
            for (int i = 0; i < voiceChat.PresetCount; i++)
            {
                if (voiceChat.GetPresetName(i) == voicePreset) { index = i; break; }
            }

            if (drunk)
            {
                if (_voice.FxPresetIndex != index)
                {
                    _voiceBefore = _voice.FxPresetIndex;
                    float left = _voice.FxTimeLeft;
                    _restoreUntil = left > 0f ? Time.time + left : 0f;
                }

                _voice.SetFx(index, 0f, fadeIn);
                return;
            }

            if (_voice.FxPresetIndex != index) return; // someone else changed it meanwhile: leave it

            float remaining = _restoreUntil > 0f ? _restoreUntil - Time.time : 0f;
            bool expired = _restoreUntil > 0f && remaining <= 0f;
            _voice.SetFx(expired ? 0 : _voiceBefore, Mathf.Max(0f, remaining), voiceFadeOut);
        }

        private void AddScreenPass(ScriptableRenderContext renderContext, Camera camera)
        {
            if (!isActiveAndEnabled || _context == null || camera != _context.ViewCamera) return;

            float strength = Strength;
            if (strength <= 0f) return;

            _screen ??= new DrunkScreenPass();
            if (!_screen.Setup(strength, wave, swirl, sway)) return;
            camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(_screen);
        }
    }
}
