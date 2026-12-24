using System;
using System.Collections.Generic;
using FMODUnity;
using UnityEngine;

namespace FriendSloppy.Audio
{
    /// <summary>
    /// Maps a friendly sound name to an FMOD <see cref="EventReference"/>. The network only carries the
    /// 32-bit id (<see cref="GetId"/>), never a string path. Ids are a deterministic hash of the name, so
    /// server and clients agree as long as they ship the same library asset; reordering entries is safe.
    /// Create via Assets > Create > FriendSloppy > Audio > Sound Library.
    /// The game's own asset is Audio/Resources/SoundLibrary: it also lists every <see cref="GameSfx"/> sound.
    /// </summary>
    [CreateAssetMenu(fileName = "SoundLibrary", menuName = "FriendSloppy/Audio/Sound Library")]
    public class SoundLibrary : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string name;
            [Range(0f, 1f)] public float volume;
            [Tooltip("Empty = GameSfx plays StreamingAssets/Sfx/<name>.wav instead.")]
            public EventReference eventRef;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        private Dictionary<int, EventReference> _byId;
        private static SoundLibrary _resourcesDefault;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _resourcesDefault = null;

        /// <summary>
        /// The one library for the whole game, found without scene wiring: the NetworkAudio instance's library,
        /// else the asset at <c>Resources/SoundLibrary</c>. Null if neither exists.
        /// </summary>
        public static SoundLibrary Default
        {
            get
            {
                if (NetworkAudio.Instance != null && NetworkAudio.Instance.Library != null) return NetworkAudio.Instance.Library;
                if (_resourcesDefault == null) _resourcesDefault = Resources.Load<SoundLibrary>("SoundLibrary");
                return _resourcesDefault;
            }
        }

        /// <summary>Entries in inspector order (used by the SoundId dropdown).</summary>
        public IReadOnlyList<Entry> Entries => entries;

        /// <summary>Stable FNV-1a hash (string.GetHashCode differs between machines/runs).</summary>
        public static int GetId(string name)
        {
            unchecked
            {
                uint hash = 2166136261;
                foreach (char c in name)
                {
                    hash = (hash ^ c) * 16777619;
                }

                return (int)hash;
            }
        }

        public bool TryGetEntry(string name, out Entry entry)
        {
            foreach (Entry candidate in entries)
            {
                if (candidate.name != name) continue;

                entry = candidate;
                return true;
            }

            entry = default;
            return false;
        }

        public bool TryGet(string name, out EventReference eventRef) => TryGet(GetId(name), out eventRef);

        public bool TryGet(int id, out EventReference eventRef)
        {
            EnsureLookup();
            return _byId.TryGetValue(id, out eventRef);
        }

        /// <summary>Reverse lookup by FMOD event guid. Linear scan; intended for occasional calls.</summary>
        public bool TryGetId(EventReference eventRef, out int id)
        {
            foreach (Entry entry in entries)
            {
                if (!string.IsNullOrEmpty(entry.name) && entry.eventRef.Guid == eventRef.Guid)
                {
                    id = GetId(entry.name);
                    return true;
                }
            }

            id = 0;
            return false;
        }

        private void EnsureLookup()
        {
            if (_byId != null) return;

            _byId = new Dictionary<int, EventReference>(entries.Count);
            foreach (Entry entry in entries)
            {
                if (string.IsNullOrEmpty(entry.name)) continue;

                if (!_byId.TryAdd(GetId(entry.name), entry.eventRef))
                {
                    Debug.LogError($"SoundLibrary '{name}': duplicate name or hash collision for '{entry.name}'.", this);
                }
            }
        }

        private void OnEnable() => _byId = null;

        private void OnValidate() => _byId = null;
    }
}
