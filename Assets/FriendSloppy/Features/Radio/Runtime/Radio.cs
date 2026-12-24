// Radio feature: a hand Item (HandItems) that plays a music loop; left mouse switches it on / off. The server only syncs
// "on since which network time", so everyone (late joiners too) hears the same part of the loop, locally through FMOD.
// Own music: overwrite StreamingAssets/Music/radio_loop.wav.
using FMOD;
using FMODUnity;
using FriendSloppy.Audio;
using FriendSloppy.Features.HandItems;
using ProximityVoice;
using Mirror;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace FriendSloppy.Features.Radio
{
    public class Radio : Item
    {
        /// <summary>The music file, relative to StreamingAssets.</summary>
        public const string MusicFile = "Music/radio_loop.wav";

        private const double MaxDrift = 0.25; // s; further than this from the shared position = jump there, closer = adjust speed
        private const float GlideTime = 0.1f; // s; a full level change takes this long, so pick up / throw / teleport do not click

        [Header("Sound")]
        [Tooltip("Loudness of the radio close by (within the reference distance), before the player's volume settings.")]
        [Range(0f, 1f)] public float volume = 0.3f;
        [Tooltip("Metres up to which the radio is at full loudness; -6 dB per doubling of distance after that.")]
        public float referenceDistance = 1.5f;
        [Tooltip("Metres from which the radio is silent.")]
        public float silentDistance = 15f;
        [Tooltip("Your own radio: how far to the right you hear it (0 = both ears equal, 1 = as far as a sound can be).")]
        [Range(0f, 1f)] public float carriedSide = 0.8f;
        [Tooltip("Your own radio: its loudness next to the same radio right beside you.")]
        [Range(0f, 1f)] public float carriedVolume = 0.6f;

        [SyncVar] private double _onSince = -1; // network time the music was switched on; negative = off

        public bool IsOn => _onSince >= 0;

        private Sound _sound;
        private Channel _channel;
        private uint _lengthMs;
        private bool _loadFailed;
        private float _left, _right, _gain; // levels the channel has now; they glide towards the wanted ones
        private static bool _warned;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _warned = false;

        // Runs on every client for one press; only the holder asks the server.
        protected override void OnUseItem(bool isPressed)
        {
            if (!isPressed || !Holder || !Holder.isLocalPlayer) return;
            CmdToggle();
        }

        [Command(requiresAuthority = false)]
        private void CmdToggle(NetworkConnectionToClient sender = null)
        {
            // Only the connection that owns the holder may switch it, and only while it is in the hand.
            if (!Holder || sender == null || Holder.connectionToClient != sender || isInPocket) return;

            _onSince = IsOn ? -1 : NetworkTime.time;
        }

        private void Update()
        {
            if (!isClient) return;

            if (!IsOn)
            {
                StopMusic();
                return;
            }

            if (!LoadSound()) return;

            double length = _lengthMs / 1000.0;
            double expected = RadioMaths.LoopPosition(NetworkTime.time, _onSince, length);

            if (_channel.hasHandle() && _channel.getPosition(out uint ms, TIMEUNIT.MS) == RESULT.OK)
            {
                if (RadioMaths.Drift(ms / 1000.0, expected, length) > MaxDrift) Seek(expected);
                else _channel.setPitch(RadioMaths.CatchUpPitch(ms / 1000.0, expected, length));
                if (!Place(Time.unscaledDeltaTime / GlideTime)) StopMusic();
                return;
            }

            // Not playing yet (or FMOD dropped the channel): start at the shared position.
            StopMusic(); // never leave an older channel playing
            var core = RuntimeManager.CoreSystem;
            core.getMasterChannelGroup(out ChannelGroup master); // the Master volume slider applies here
            if (core.playSound(_sound, master, true, out _channel) != RESULT.OK) return;

            // Silent and paused until it is placed: a channel must never be heard at FMOD's default levels.
            _channel.setVolume(0f);
            Seek(expected);
            if (Place(float.MaxValue)) _channel.setPaused(false); // no glide: start at the right levels
            else StopMusic();
        }

        private void Seek(double seconds) => _channel.setPosition((uint)(seconds * 1000.0) % _lengthMs, TIMEUNIT.MS);

        // 2D sound with distance and direction applied here, the same way as a voice (see FmodVoicePlayback.Place).
        // step: how far the levels may move towards the new ones now (1 = all the way from silent to full).
        private bool Place(float step)
        {
            if (RuntimeManager.CoreSystem.get3DListenerAttributes(0, out VECTOR p, out _, out VECTOR f, out VECTOR u) != RESULT.OK)
                return false;

            Vector3 to = SourcePosition() - new Vector3(p.x, p.y, p.z);
            float distance = to.magnitude;
            Vector3 earRight = Vector3.Cross(new Vector3(u.x, u.y, u.z), new Vector3(f.x, f.y, f.z)).normalized;
            float gain = RadioMaths.Hear(Holder && Holder.isLocalPlayer, distance > 0f ? Vector3.Dot(to / distance, earRight) : 0f,
                distance, VoiceSpatial.Rolloff(distance, referenceDistance, silentDistance), carriedSide, carriedVolume, out float left, out float right);

            DynamicAudioManager audio = DynamicAudioManager.Instance;
            float setting = audio != null ? RadioMaths.SettingVolume(audio.busConfigurations) : 1f;

            _left = Mathf.MoveTowards(_left, left, step);
            _right = Mathf.MoveTowards(_right, right, step);
            _gain = Mathf.MoveTowards(_gain, gain * volume * setting, step);

            return _channel.setMixLevelsOutput(_left, _right, 0f, 0f, 0f, 0f, 0f, 0f) == RESULT.OK
                && _channel.setVolume(_gain) == RESULT.OK;
        }

        // A pocketed item's own transform is not reliable: a late joiner has it far from the holder.
        private Vector3 SourcePosition() => Holder && isInPocket ? Holder.pocketTransform.position : transform.position;

        private bool LoadSound()
        {
            if (_sound.hasHandle()) return true;
            if (_loadFailed) return false;

            string path = Application.streamingAssetsPath + "/" + MusicFile;
            RESULT result = RuntimeManager.CoreSystem.createSound(path, MODE._2D | MODE.LOOP_NORMAL | MODE.CREATESAMPLE, out _sound);
            if (result == RESULT.OK && _sound.getLength(out _lengthMs, TIMEUNIT.MS) == RESULT.OK && _lengthMs > 0) return true;

            if (_sound.hasHandle()) _sound.release();
            _sound = default;
            _loadFailed = true;
            if (!_warned) Debug.LogWarning($"Radio: cannot load the music '{path}' ({result}). Put a WAV file there; the radio stays silent.");
            _warned = true;
            return false;
        }

        private void StopMusic()
        {
            if (!_channel.hasHandle()) return;
            _channel.stop();
            _channel = default;
        }

        // Also runs on destroy and scene change.
        protected override void OnDisable()
        {
            base.OnDisable();
            StopMusic();
            if (_sound.hasHandle() && RuntimeManager.IsInitialized) _sound.release();
            _sound = default;
        }
    }
}
