using Mirror;
using UnityEngine;

namespace FriendSloppy.VFX
{
    /// <summary>
    /// Server-driven particle broadcast. Put ONE instance on a scene object that also has a NetworkIdentity
    /// (a scene object, not a spawned prefab). Server code calls <see cref="Play(int,Vector3,Vector3)"/>; every
    /// client (including the host) spawns the pooled particle from its local <see cref="ParticleManager"/>
    /// library. Only an id + position + normal travel over the unreliable channel.
    /// </summary>
    [RequireComponent(typeof(NetworkIdentity))]
    public class NetworkVfx : NetworkBehaviour
    {
        public static NetworkVfx Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("NetworkVfx: duplicate instance ignored.", this);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Server: spawn library particle <paramref name="particleId"/> on all clients, facing <paramref name="normal"/>.</summary>
        [Server]
        public void Play(int particleId, Vector3 position, Vector3 normal) => RpcPlay(particleId, position, normal);

        [Server]
        public void Play(string particleName, Vector3 position, Vector3 normal) =>
            RpcPlay(ParticleLibSO.GetId(particleName), position, normal);

        /// <summary>Client-local only (nothing is sent).</summary>
        public void PlayLocal(string particleName, Vector3 position, Vector3 normal)
        {
            if (ParticleManager.Instance != null) ParticleManager.Instance.SpawnParticle(particleName, position, normal);
        }

        [ClientRpc(channel = Channels.Unreliable)]
        private void RpcPlay(int particleId, Vector3 position, Vector3 normal)
        {
            if (ParticleManager.Instance != null) ParticleManager.Instance.SpawnParticle(particleId, position, normal);
        }
    }
}
