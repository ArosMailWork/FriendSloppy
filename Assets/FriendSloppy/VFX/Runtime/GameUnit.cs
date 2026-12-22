using UnityEngine;

namespace FriendSloppy.VFX
{
    /// <summary>
    /// Marker added by <see cref="Pool"/> to every pooled INSTANCE (never to the prefab asset).
    /// Links the object back to its pool and invalidates stale delayed despawns.
    /// </summary>
    public sealed class GameUnit : MonoBehaviour
    {
        /// <summary>Pool this object returns to on despawn.</summary>
        public Pool Pool { get; internal set; }

        /// <summary>Incremented on every spawn/despawn so an old delayed despawn can tell it is outdated.</summary>
        internal int Version;
    }
}
