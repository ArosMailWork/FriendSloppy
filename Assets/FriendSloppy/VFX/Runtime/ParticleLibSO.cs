using System;
using System.Collections.Generic;
using UnityEngine;

namespace FriendSloppy.VFX
{
    /// <summary>
    /// Name -> particle prefab table. The network only carries the 32-bit id (<see cref="GetId"/>), a
    /// deterministic hash of the name, so reordering entries is safe. Create via
    /// Assets > Create > FriendSloppy > VFX > Particle Library.
    /// </summary>
    [CreateAssetMenu(fileName = "ParticleLibSO", menuName = "FriendSloppy/VFX/Particle Library")]
    public class ParticleLibSO : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string name;
            public GameObject prefab;
            [Tooltip("Seconds before the pooled effect returns to the pool. 0 = never auto-despawn.")]
            public float lifetime;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        private Dictionary<int, Entry> _byId;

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

        public bool TryGet(string name, out Entry entry) => TryGet(GetId(name), out entry);

        public bool TryGet(int id, out Entry entry)
        {
            EnsureLookup();
            return _byId.TryGetValue(id, out entry) && entry.prefab != null;
        }

        /// <summary>Returns the prefab for <paramref name="key"/>, or null (with an error log).</summary>
        public GameObject GetParticle(string key)
        {
            if (TryGet(key, out Entry entry)) return entry.prefab;

            Debug.LogError($"ParticleLibSO '{name}': particle '{key}' not found.", this);
            return null;
        }

        public IReadOnlyList<string> GetParticleNames()
        {
            List<string> names = new List<string>(entries.Count);
            foreach (Entry entry in entries)
            {
                if (!string.IsNullOrEmpty(entry.name)) names.Add(entry.name);
            }

            return names;
        }

        private void EnsureLookup()
        {
            if (_byId != null) return;

            _byId = new Dictionary<int, Entry>(entries.Count);
            foreach (Entry entry in entries)
            {
                if (string.IsNullOrEmpty(entry.name)) continue;

                if (!_byId.TryAdd(GetId(entry.name), entry))
                {
                    Debug.LogError($"ParticleLibSO '{name}': duplicate name or hash collision for '{entry.name}'.", this);
                }
            }
        }

        private void OnEnable() => _byId = null;

        private void OnValidate() => _byId = null;
    }
}
