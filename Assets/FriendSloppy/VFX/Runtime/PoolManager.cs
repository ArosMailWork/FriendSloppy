using System.Collections.Generic;
using UnityEngine;

namespace FriendSloppy.VFX
{
    /// <summary>
    /// Pools GameObjects by prefab. Self-installing singleton (created on first access if absent).
    /// Local only - spawn pooled objects on each machine; use <see cref="NetworkVfx"/> to trigger them over the network.
    /// </summary>
    public class PoolManager : MonoBehaviour
    {
        private const int DefaultPoolSize = 30;

        private static PoolManager _instance;
        private static bool _quitting;

        public static PoolManager Instance
        {
            get
            {
                if (_instance == null && !_quitting)
                {
                    _instance = FindAnyObjectByType<PoolManager>();
                    if (_instance == null) _instance = new GameObject("PoolManager").AddComponent<PoolManager>();
                }

                return _instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
            _quitting = false;
        }

        [Tooltip("Keep the pools alive across scene loads. Must be on a root GameObject.")]
        [SerializeField] private bool persistAcrossScenes = true;

        private readonly Dictionary<GameObject, Pool> _pools = new Dictionary<GameObject, Pool>();
        private Transform _root;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            EnsureRoot();

            if (persistAcrossScenes && transform.parent == null) DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void OnApplicationQuit() => _quitting = true;

        public int GetPoolCount(GameObject prefab) => _pools.TryGetValue(prefab, out Pool pool) ? pool.Count : 0;

        /// <summary>
        /// Spawns a pooled copy of <paramref name="prefab"/>. <paramref name="despawnTime"/> &gt; 0 auto-despawns
        /// after that many seconds; &lt;= 0 means call <see cref="Despawn"/> yourself.
        /// </summary>
        public GameObject Spawn(GameObject prefab, Vector3 pos, Quaternion rot, float despawnTime = 0f, Transform parent = null)
        {
            return GetOrCreatePool(prefab, DefaultPoolSize).Spawn(pos, rot, despawnTime, parent);
        }

        /// <summary>Takes an inactive pooled object without placing it in the world.</summary>
        public GameObject TakeFromPool(GameObject prefab) => GetOrCreatePool(prefab, DefaultPoolSize).TakeFromPool();

        /// <summary>Returns an object to its pool; objects not created by a pool are destroyed instead.</summary>
        public void Despawn(GameObject obj)
        {
            if (obj == null) return;

            GameUnit unit = obj.GetComponent<GameUnit>();
            if (unit == null || unit.Pool == null)
            {
                Debug.LogWarning($"PoolManager: '{obj.name}' was not spawned from a pool; destroying it.", obj);
                Destroy(obj);
                return;
            }

            unit.Pool.Despawn(obj);
        }

        /// <summary>Creates <paramref name="qty"/> inactive instances ahead of time to avoid spikes later.</summary>
        public void Preload(GameObject prefab, int qty = 3)
        {
            GetOrCreatePool(prefab, Mathf.Max(qty, DefaultPoolSize)).Prewarm(qty);
        }

        private void EnsureRoot()
        {
            if (_root != null) return;

            _root = new GameObject("Pooled").transform;
            _root.SetParent(transform, false);
        }

        private Pool GetOrCreatePool(GameObject prefab, int capacity)
        {
            EnsureRoot(); // Instance may be used before this component's own Awake ran
            if (!_pools.TryGetValue(prefab, out Pool pool))
            {
                pool = new Pool(prefab, capacity, _root);
                _pools.Add(prefab, pool);
            }

            return pool;
        }
    }
}
