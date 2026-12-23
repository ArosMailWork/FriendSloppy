// Optional component on a player that supplies the colour of its hands (implemented by Features/Cosmetics; one per player).
// Lives in the glue module so Player can implement it and HandItems can read it without referencing each other.
using System;
using UnityEngine;

namespace FriendSloppy.PlayerFeatures
{
    public interface IHandTint
    {
        bool TryGetHandColor(out Color color);

        /// <summary>Raised on every copy when the colour changes.</summary>
        event Action HandTintChanged;
    }
}
