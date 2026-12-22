using FMODUnity;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Audio
{
    /// <summary>
    /// Server-driven sound broadcast. Put ONE instance on a scene object that also has a NetworkIdentity
    /// (a scene object, not a spawned prefab) and assign a <see cref="SoundLibrary"/>.
    /// Server code calls <see cref="PlayAt(int,Vector3)"/> / <see cref="PlayOn(NetworkIdentity,int)"/>; every
    /// client (including the host) plays the sound locally. Only a 4-byte id travels over the wire.
    /// Messages use the unreliable channel: a dropped sound is acceptable, ordering is irrelevant.
    /// </summary>
    [RequireComponent(typeof(NetworkIdentity))]
    public class NetworkAudio : NetworkBehaviour
    {
        public static NetworkAudio Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        [SerializeField] private SoundLibrary library;

        public SoundLibrary Library => library;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("NetworkAudio: duplicate instance ignored.", this);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ---- Server API ----

        /// <summary>Server: play a library sound at a world position on all clients.</summary>
        [Server]
        public void PlayAt(int soundId, Vector3 position) => RpcPlayAt(soundId, position);

        [Server]
        public void PlayAt(string soundName, Vector3 position) => RpcPlayAt(SoundLibrary.GetId(soundName), position);

        /// <summary>Server: same as above for an EventReference that exists in the library.</summary>
        [Server]
        public void PlayAt(EventReference eventRef, Vector3 position)
        {
            if (TryResolveId(eventRef, out int id)) RpcPlayAt(id, position);
        }

        /// <summary>Server: play a library sound attached to a networked object (follows it) on all clients.</summary>
        [Server]
        public void PlayOn(NetworkIdentity target, int soundId)
        {
            if (target == null) return;
            RpcPlayOn(target, soundId);
        }

        [Server]
        public void PlayOn(NetworkIdentity target, string soundName) => PlayOn(target, SoundLibrary.GetId(soundName));

        [Server]
        public void PlayOn(NetworkIdentity target, EventReference eventRef)
        {
            if (TryResolveId(eventRef, out int id)) PlayOn(target, id);
        }

        // ---- Client-local API (nothing is sent) ----

        public void PlayLocal(int soundId, Vector3 position)
        {
            if (TryResolve(soundId, out EventReference eventRef)) SFXManager.SFXOneShot(eventRef, position);
        }

        public void PlayLocal(string soundName, Vector3 position) => PlayLocal(SoundLibrary.GetId(soundName), position);

        public void PlayLocal(int soundId, GameObject attachTo)
        {
            if (TryResolve(soundId, out EventReference eventRef)) SFXManager.SFXOneShot3DAttached(eventRef, attachTo);
        }

        // ---- RPCs ----

        [ClientRpc(channel = Channels.Unreliable)]
        private void RpcPlayAt(int soundId, Vector3 position) => PlayLocal(soundId, position);

        [ClientRpc(channel = Channels.Unreliable)]
        private void RpcPlayOn(NetworkIdentity target, int soundId)
        {
            // target is null if it is not spawned on this client (yet/anymore): skip silently.
            if (target != null) PlayLocal(soundId, target.gameObject);
        }

        // ---- Helpers ----

        private bool TryResolve(int soundId, out EventReference eventRef)
        {
            eventRef = default;
            if (library == null)
            {
                Debug.LogError("NetworkAudio: no SoundLibrary assigned.", this);
                return false;
            }

            if (library.TryGet(soundId, out eventRef)) return true;

            Debug.LogWarning($"NetworkAudio: sound id {soundId} not in library '{library.name}'.", this);
            return false;
        }

        private bool TryResolveId(EventReference eventRef, out int id)
        {
            id = 0;
            if (library != null && library.TryGetId(eventRef, out id)) return true;

            Debug.LogWarning("NetworkAudio: EventReference is not in the SoundLibrary; add it there first.", this);
            return false;
        }
    }
}
