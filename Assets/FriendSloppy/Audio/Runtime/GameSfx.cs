// Placeholder game sounds: WAV files in StreamingAssets/Sfx played 3D through FMOD core, local only (callers already run on every client).
// Replace a sound: overwrite its file. Add one: a field + a row in Table.
using System.Collections.Generic;
using System.Linq;
using FMOD;
using FMODUnity;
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
        public const string ShopRoll = "shop_roll";

        private struct Def
        {
            public string File;
            public float Volume; // 0..1, files peak at -6 dBFS
        }

        // Sound -> file (in StreamingAssets/Sfx) and volume.
        private static readonly Dictionary<string, Def> Table = new Dictionary<string, Def>
        {
            { BatSwing,     new Def { File = "bat_swing.wav",      Volume = 0.6f } },
            { BatHitPlayer, new Def { File = "bat_hit_player.wav", Volume = 0.9f } },
            { BatHitObject, new Def { File = "bat_hit_object.wav", Volume = 0.7f } },
            { Stagger,      new Def { File = "stagger.wav",        Volume = 0.7f } },
            { ItemImpact,   new Def { File = "item_impact.wav",    Volume = 0.8f } },
            { WdTab,       new Def { File = "wd_tab.wav",           Volume = 0.7f } },
            { WdClose,     new Def { File = "wd_close.wav",         Volume = 0.7f } },
            { WdOpen,      new Def { File = "wd_open.wav",          Volume = 0.7f } },
            { WdWear,      new Def { File = "wd_wear.wav",          Volume = 0.7f } },
            { WdOff,       new Def { File = "wd_off.wav",           Volume = 0.7f } },
            { ShopBuy,     new Def { File = "shop_buy.wav",         Volume = 0.7f } },
            { ShopDeny,    new Def { File = "shop_deny.wav",        Volume = 0.7f } },
            { ShopRoll,    new Def { File = "shop_roll.wav",        Volume = 0.7f } },
        };

        private const float MinDistance = 2f;   // full volume up to here (m)
        private const float MaxDistance = 30f;  // silent from here (m)
        private const int BurstLimit = 4;       // same sound: at most this many starts...
        private const float BurstWindow = 0.2f; // ...per this many seconds (a collapsing pile must not roar)

        private static readonly Dictionary<string, Sound> Loaded = new Dictionary<string, Sound>();
        private static readonly Dictionary<string, Queue<float>> Recent = new Dictionary<string, Queue<float>>();

        /// <summary>Number of sounds started since play began (for tests / diagnostics).</summary>
        public static int PlayCount { get; private set; }
        /// <summary>Raised for every started sound: name, position, volume.</summary>
        public static event System.Action<string, Vector3, float> Played;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Loaded.Clear(); // handles died with the previous FMOD system
            Recent.Clear();
            PlayCount = 0;
            Played = null;
        }

        /// <summary>Volume (0..1) and pitch of an impact at <paramref name="speed"/> m/s; volume 0 = too soft to hear.</summary>
        public static void Impact(float speed, float minSpeed, float maxSpeed, out float volume, out float pitch)
        {
            float t = Mathf.InverseLerp(minSpeed, maxSpeed, speed);
            volume = speed < minSpeed ? 0f : Mathf.Lerp(0.15f, 1f, t);
            pitch = Mathf.Lerp(0.9f, 1.1f, t);
        }

        public static void Play(string name, Vector3 position, float volume = 1f, float pitch = 1f)
        {
            if (!Application.isPlaying || volume <= 0f || !Table.TryGetValue(name, out Def def) || !Allow(name)) return;
            if (!TryLoad(name, def, out Sound sound)) return;

            var core = RuntimeManager.CoreSystem;
            core.getMasterChannelGroup(out ChannelGroup master); // the Master volume slider applies here
            if (core.playSound(sound, master, true, out Channel channel) != RESULT.OK) return;

            // An "SFX" volume slider exists once the FMOD banks have such a bus.
            DynamicAudioManager audio = DynamicAudioManager.Instance; // asking for a missing bus logs an error
            float sfx = audio != null && audio.BusNames.Contains("SFX") ? audio.GetBusVolume("SFX") : -1f;
            float total = def.Volume * Mathf.Clamp01(volume) * (sfx >= 0f ? sfx : 1f);

            VECTOR pos = position.ToFMODVector();
            VECTOR still = default;
            channel.set3DAttributes(ref pos, ref still);
            channel.setVolume(total);
            channel.setPitch(pitch);
            channel.setPaused(false);

            PlayCount++;
            Played?.Invoke(name, position, total);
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

        private static bool TryLoad(string name, Def def, out Sound sound)
        {
            if (Loaded.TryGetValue(name, out sound)) return sound.hasHandle();

            string path = Application.streamingAssetsPath + "/Sfx/" + def.File;
            RESULT result = RuntimeManager.CoreSystem.createSound(path, MODE._3D | MODE._3D_LINEARSQUAREROLLOFF | MODE.CREATESAMPLE, out sound);
            if (result == RESULT.OK) sound.set3DMinMaxDistance(MinDistance, MaxDistance);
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
