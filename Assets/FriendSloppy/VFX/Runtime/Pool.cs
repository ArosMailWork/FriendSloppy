using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace FriendSloppy.VFX
{
    /// <summary>
    /// Object pool for ONE prefab. Plain class owned by <see cref="PoolManager"/>; do not use directly.
    /// Pooled objects live inactive under <c>root</c>.
    /// </summary>
    public sealed class Pool
    {
        private readonly Stack<GameObject> _pooled;
        private readonly GameObject _prefab;
        private readonly Transform _root;

        public Pool(GameObject prefab, int initialCapacity, Transform root)
        {
            _prefab = prefab;
            _root = root;
            _pooled = new Stack<GameObject>(initialCapacity);
        }

        public int Count => _pooled.Count;

        /// <summary>Creates <paramref name="qty"/> inactive instances ahead of time.</summary>
        public void Prewarm(int qty)
        {
            for (int i = 0; i < qty; i++)
            {
                GameObject obj = Create();
                obj.SetActive(false);
                _pooled.Push(obj);
            }
        }

        /// <summary>Takes an inactive object (reused or new) without placing it in the world.</summary>
        public GameObject TakeFromPool()
        {
            while (_pooled.Count > 0)
            {
                GameObject obj = _pooled.Pop();
                if (obj != null) return obj; // skip instances destroyed externally (e.g. scene unload)
            }

            GameObject created = Create();
            created.SetActive(false);
            return created;
        }

        /// <summary>
        /// Spawns an object. <paramref name="despawnTime"/> &gt; 0 returns it to the pool automatically after
        /// that many seconds (scaled time); &lt;= 0 means the caller must call <see cref="Despawn"/>.
        /// </summary>
        public GameObject Spawn(Vector3 pos, Quaternion rot, float despawnTime = 0f, Transform parent = null)
        {
            GameObject obj = TakeFromPool();
            obj.transform.SetParent(parent != null ? parent : _root, false);
            obj.transform.SetPositionAndRotation(pos, rot);

            GameUnit unit = obj.GetComponent<GameUnit>();
            int version = ++unit.Version;
            obj.SetActive(true);

            if (despawnTime > 0f) DespawnAfter(unit, version, despawnTime).Forget();
            return obj;
        }

        /// <summary>Returns the object to the pool immediately. Ignored if it is already pooled.</summary>
        public void Despawn(GameObject obj)
        {
            if (obj == null || !obj.activeSelf) return;

            obj.GetComponent<GameUnit>().Version++; // cancels any pending delayed despawn
            obj.SetActive(false);
            obj.transform.SetParent(_root, false);
            _pooled.Push(obj);
        }

        private GameObject Create()
        {
            GameObject obj = UnityEngine.Object.Instantiate(_prefab, _root);
            GameUnit unit = obj.GetComponent<GameUnit>();
            if (unit == null) unit = obj.AddComponent<GameUnit>(); // marker goes on the instance, never the prefab
            unit.Pool = this;
            return obj;
        }

        private async UniTaskVoid DespawnAfter(GameUnit unit, int version, float delay)
        {
            bool canceled = await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: unit.GetCancellationTokenOnDestroy())
                .SuppressCancellationThrow();

            // Version changed => it was despawned manually (and maybe respawned) in the meantime.
            if (canceled || unit == null || unit.Version != version) return;
            Despawn(unit.gameObject);
        }
    }
}
