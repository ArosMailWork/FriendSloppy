// A non-player thing the thrown swap stone can trade places with. Positions are the FLOOR point under the thing (bottom centre
// of its bounds), so different pivots and sizes never end up inside the floor. Grabbable props get an adapter in MagicStones;
// an NPC implements this on a component of its NetworkIdentity object. Server only.
using UnityEngine;

namespace FriendSloppy.PlayerFeatures
{
    public interface ISwapTarget
    {
        /// <summary>False = refuse the swap for now.</summary>
        bool CanSwap { get; }

        /// <summary>Bottom centre of the thing as it is now.</summary>
        Vector3 SwapPosition { get; }

        /// <summary>Move the thing so that its bottom centre is at position (let go of it first, stop its motion, tell clients).</summary>
        void ServerSwapTo(Vector3 position);
    }
}
