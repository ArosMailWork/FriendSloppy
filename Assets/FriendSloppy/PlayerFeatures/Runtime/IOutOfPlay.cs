// A player who is out of the game for now (dead, a ghost). Implemented on the player by Features/Ghost; anything that counts
// or targets players asks OutOfPlay.Is, so it does not depend on that feature.
using UnityEngine;

namespace FriendSloppy.PlayerFeatures
{
    public interface IOutOfPlay
    {
        /// <summary>Same answer on every copy.</summary>
        bool IsOutOfPlay { get; }
    }

    public static class OutOfPlay
    {
        /// <summary>False for null and for objects without an IOutOfPlay component.</summary>
        public static bool Is(Component player) => player && player.TryGetComponent(out IOutOfPlay state) && state.IsOutOfPlay;
    }
}
