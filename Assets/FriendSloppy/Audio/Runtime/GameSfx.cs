// Game sounds, played through FMOD, local only (callers already run on every client). Volume and an optional FMOD event per
// sound live in the SoundLibrary asset (Audio/Resources/SoundLibrary); without an event StreamingAssets/Sfx/<name>.wav plays.
// Add one: a constant + its name in Names, a library entry and a wav.
using System.Collections.Generic;
using System.Linq;
using FMOD;
using FMODUnity;
using ProximityVoice;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace FriendSloppy.Audio
{
    public static class GameSfx
    {
        public const string BatSwing = "bat_swing";
        public const string BatHitPlayer = "bat_hit_player";
        public const string BatHitObject = "bat_hit_object";
        public const string Stagger = "stagger";
        public const string ItemImpact = "item_impact";
        public const string WdTab = "wd_tab";
        public const string WdClose = "wd_close";
        public const string WdOpen = "wd_open";
        public const string WdWear = "wd_wear";
        public const string WdOff = "wd_off";
        public const string ShopBuy = "shop_buy";
        public const string ShopDeny = "shop_deny";
        public const string ShopRefresh = "shop_refresh";
        public const string ButtonPress = "button_press";
        public const string DoorOpen = "door_open";
        public const string UiHover = "ui_hover";
        public const string UiClick = "ui_click";
        public const string BottleBreak = "bottle_break";
        public const string BottlePickup = "bottle_pickup";
        public const string RitualBurn = "ritual_burn";

        /// <summary>Every sound of the game: each has a SoundLibrary entry and a wav of the same name.</summary>
        public static readonly string[] Names =
        {
            BatSwing, BatHitPlayer, BatHitObject, Stagger, ItemImpact, WdTab, WdClose, WdOpen, WdWear, WdOff,
            ShopBuy, ShopDeny, ShopRefresh, ButtonPress, DoorOpen, UiHover, UiClick,
            BottleBreak, BottlePickup, RitualBurn
        };

        private const float FallbackVolume = 0.7f; // used when the library has no entry for a sound

        private const float WorldVolume = 0.5f;       // all sounds in the world (not menu sounds): keeps them under a voice
        private const float ReferenceDistance = 1.5f; // full volume up to here (m), then -6 dB per doubling of distance
        private const float DefaultRange = 15f;       // silent from here (m), for sounds not listed in Ranges
        private const float NoFmodRolloff = 10000f;   // FMOD only pans; the distance volume is VoiceSpatial.Rolloff

        // Metres from which a world sound is silent: louder things carry farther.
        private static readonly Dictionary<string, float> Ranges = new Dictionary<string, float>
        {
            { ItemImpact, 20f }, { BatHitPlayer, 20f }, { BatHitObject, 20f }, { DoorOpen, 16f }, { Stagger, 16f },
            { BatSwing, 12f }, { ButtonPress, 12f }, { RitualBurn, 18f }
        };
        private const int BurstLimit = 4;       // same sound: at most this many starts...
        private const float BurstWindow = 0.2f; // ...per this many seconds (a collapsing pile must not roar)

        private static readonly Dictionary<string, Sound> Loaded = new Dictionary<string, Sound>();
        private static readonly Dictionary<string, Queue<float>> Recent = new Dictionary<string, Queue<float>>();
        private static readonly HashSet<string> Warned = new HashSet<string>();

        /// <summary>Number of sounds started since play began (for tests / diagnostics).</summary>
        public static int PlayCount { get; private set; }
        /// <summary>Raised for every started sound: name, position, volume.</summary>
        public static event System.Action<string, Vector3, float> Played;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Loaded.Clear(); // handles died with the previous FMOD system
            Recent.Clear();
            Warned.Clear();
            PlayCount = 0;
            Played = null;
        }

        /// <summary>Share (0..1) of its volume a world sound keeps at this distance from the listener.</summary>
        public static float DistanceGain(string name, float distance) =>
            VoiceSpatial.Rolloff(distance, ReferenceDistance, Ranges.TryGetValue(name, out float range) ? range : DefaultRange);

        /// <summary>Volume (0..1) and pitch of an impact at <paramref name="speed"/> m/s; volume 0 = too soft to hear.</summary>
        public static void Impact(float speed, float minSpeed, float maxSpeed, out float volume, out float pitch)
        {
            float t = Mathf.InverseLerp(minSpeed, maxSpeed, speed);
            volume = speed < minSpeed ? 0f : Mathf.Lerp(0.15f, 1f, t);
            pitch = Mathf.Lerp(0.9f, 1.1f, t);
        }

        /// <summary>A sound in the world, heard by distance.</summary>
        public static void Play(string name, Vector3 position, float volume = 1f, float pitch = 1f) =>
            Start(name, position, volume, pitch, false);

        /// <summary>A menu sound: not positioned. Works while the game is paused.</summary>
        public static void PlayUi(string name) => Start(name, default, 1f, 1f, true);

        private static void Start(string name, Vector3 position, float volume, float pitch, bool ui)
        {
            if (!Application.isPlaying || volume <= 0f || System.Array.IndexOf(Names, name) < 0 || !Allow(name)) return;

            SoundLibrary library = SoundLibrary.Default;
            SoundLibrary.Entry entry = default;
            float level = FallbackVolume;
            if (library != null && library.TryGetEntry(name, out entry)) level = entry.volume;
            else Warn(name, $"GameSfx: no '{name}' entry in the SoundLibrary (Audio/Resources/SoundLibrary); playing the wav.");
            level *= Mathf.Clamp01(volume);
            if (!ui) level *= WorldVolume;

            if ((!entry.eventRef.IsNull && TryPlayEvent(name, entry.eventRef, position, level, pitch, ui))
                || TryPlayWav(name, position, ref level, pitch, ui))
            {
                PlayCount++;
                Played?.Invoke(name, position, level);
            }
        }

        // A missing event or bank falls back to the wav, with one warning per sound.
        private static bool TryPlayEvent(string name, EventReference eventRef, Vector3 position, float volume, float pitch, bool ui)
        {
            try
            {
                FMOD.Studio.EventInstance instance = RuntimeManager.CreateInstance(eventRef);
                if (ui)
                {
                    RuntimeManager.CoreSystem.get3DListenerAttributes(0, out VECTOR ear, out _, out _, out _);
                    position = new Vector3(ear.x, ear.y, ear.z);
                }

                instance.set3DAttributes(position.To3DAttributes());
                instance.setVolume(volume); // the event's own routing applies the bus volumes
                instance.setPitch(pitch);
                RESULT result = instance.start();
                instance.release(); // frees itself when it ends: use one-shot events
                if (result == RESULT.OK) return true;

                Warn(name, $"GameSfx: FMOD event of '{name}' did not start ({result}); playing the wav.");
            }
            catch (System.Exception e)
            {
                Warn(name, $"GameSfx: FMOD event of '{name}' is not available ({e.Message}); playing the wav. Check the FMOD banks.");
            }

            return false;
        }

        private static bool TryPlayWav(string name, Vector3 position, ref float volume, float pitch, bool ui)
        {
            if (!TryLoad(name, out Sound sound)) return false;

            var core = RuntimeManager.CoreSystem;
            core.getMasterChannelGroup(out ChannelGroup master); // the Master volume slider applies here
            if (core.playSound(sound, master, true, out Channel channel) != RESULT.OK) return false;

            // An "SFX" volume slider exists once the FMOD banks have such a bus.
            DynamicAudioManager audio = DynamicAudioManager.Instance; // asking for a missing bus logs an error
            if (audio != null && audio.BusNames.Contains("SFX")) volume *= Mathf.Max(0f, audio.GetBusVolume("SFX"));

            float distanceGain = 1f;
            if (ui) channel.set3DLevel(0f); // no distance, no direction
            else
            {
                VECTOR pos = position.ToFMODVector();
                VECTOR still = default;
                channel.set3DAttributes(ref pos, ref still);
                // Set once at the start: these sounds are too short for the listener to move far.
                core.get3DListenerAttributes(0, out VECTOR ear, out _, out _, out _);
                distanceGain = DistanceGain(name, Vector3.Distance(position, new Vector3(ear.x, ear.y, ear.z)));
            }

            channel.setVolume(volume * distanceGain);
            channel.setPitch(pitch);
            channel.setPaused(false);
            return true;
        }

        private static void Warn(string name, string message)
        {
            if (Warned.Add(name)) Debug.LogWarning(message);
        }

        private static bool Allow(string name)
        {
            if (!Recent.TryGetValue(name, out Queue<float> times)) Recent[name] = times = new Queue<float>();
            float now = Time.unscaledTime;
            while (times.Count > 0 && now - times.Peek() > BurstWindow) times.Dequeue();
            if (times.Count >= BurstLimit) return false;

            times.Enqueue(now);
            return true;
        }

        private static bool TryLoad(string name, out Sound sound)
        {
            if (Loaded.TryGetValue(name, out sound)) return sound.hasHandle();

            string path = Application.streamingAssetsPath + "/Sfx/" + name + ".wav";
            RESULT result = RuntimeManager.CoreSystem.createSound(path, MODE._3D | MODE.CREATESAMPLE, out sound);
            if (result == RESULT.OK) sound.set3DMinMaxDistance(NoFmodRolloff, NoFmodRolloff + 1f);
            else
            {
                Debug.LogWarning($"GameSfx: cannot load '{path}' ({result}).");
                sound = default;
            }

            Loaded[name] = sound; // a failed load is cached too: one warning only
            return sound.hasHandle();
        }
    }
}
