// Client: wakes every scene NetworkIdentity once, before the server spawns them, so its NetworkBehaviours exist.
// Why: Mirror lists a scene object as spawned while it is still disabled (never awake) until the whole spawn batch has
// arrived; an unreliable Rpc landing in that window throws in HandleRemoteCall and disconnects the client.
using System.Collections.Generic;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Networking
{
    public static class SceneObjectWaker
    {
        public static void WakeLoaded() => Wake(Resources.FindObjectsOfTypeAll<NetworkIdentity>());

        /// <summary>Switches each sleeping scene object on and off again: Awake runs, nothing else changes.</summary>
        public static void Wake(IEnumerable<NetworkIdentity> identities)
        {
            foreach (NetworkIdentity identity in identities)
            {
                if (!IsSleepingSceneObject(identity)) continue;

                identity.gameObject.SetActive(true);
                identity.gameObject.SetActive(false);
            }
        }

        /// <summary>A disabled object of a loaded scene that the server has not spawned here yet.</summary>
        public static bool IsSleepingSceneObject(NetworkIdentity identity) =>
            identity != null && identity.sceneId != 0 && identity.netId == 0
            && !identity.gameObject.activeSelf && identity.gameObject.scene.isLoaded;
    }
}
