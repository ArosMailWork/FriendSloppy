using UnityEngine;

namespace FriendSloppy.VFX
{
    /// <summary>
    /// Spawns pooled particle prefabs from a <see cref="ParticleLibSO"/>. Place one in the first scene and
    /// assign the library. Local only; <see cref="NetworkVfx"/> calls this on every client.
    /// </summary>
    public class ParticleManager : MonoBehaviour
    {
        public static ParticleManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        public ParticleLibSO particleLibSO;

        [Tooltip("Keep across scene loads. Must be on a root GameObject.")]
        [SerializeField] private bool persistAcrossScenes = true;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (persistAcrossScenes && transform.parent == null) DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Spawns a pooled effect by name, facing <paramref name="forwardDir"/>. It returns to the pool after the
        /// library entry's lifetime unless <paramref name="despawnDelay"/> overrides it
        /// (&gt;= 0 = that many seconds, 0 = manual via PoolManager.Despawn, &lt; 0 = use the entry lifetime).
        /// </summary>
        public GameObject SpawnParticle(string particleName, Vector3 position, Vector3 forwardDir, Transform parent = null, float despawnDelay = -1f)
        {
            if (!ResolveLibrary() || !particleLibSO.TryGet(particleName, out ParticleLibSO.Entry entry))
            {
                Debug.LogError($"ParticleManager: particle '{particleName}' not found.", this);
                return null;
            }

            return Spawn(entry, position, forwardDir, parent, despawnDelay);
        }

        /// <summary>Same as <see cref="SpawnParticle(string,Vector3,Vector3,Transform,float)"/> using the network id.</summary>
        public GameObject SpawnParticle(int particleId, Vector3 position, Vector3 forwardDir, Transform parent = null, float despawnDelay = -1f)
        {
            if (!ResolveLibrary() || !particleLibSO.TryGet(particleId, out ParticleLibSO.Entry entry))
            {
                Debug.LogWarning($"ParticleManager: particle id {particleId} not in library.", this);
                return null;
            }

            return Spawn(entry, position, forwardDir, parent, despawnDelay);
        }

        private GameObject Spawn(ParticleLibSO.Entry entry, Vector3 position, Vector3 forwardDir, Transform parent, float despawnDelay)
        {
            PoolManager pools = PoolManager.Instance;
            if (pools == null) return null; // application is quitting

            Quaternion rotation = forwardDir.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(forwardDir) : Quaternion.identity;
            float delay = despawnDelay >= 0f ? despawnDelay : entry.lifetime;
            return pools.Spawn(entry.prefab, position, rotation, delay, parent);
        }

        private bool ResolveLibrary()
        {
            if (particleLibSO != null) return true;

            Debug.LogError("ParticleManager: ParticleLibSO is not assigned.", this);
            return false;
        }
    }
}
