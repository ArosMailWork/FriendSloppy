// Optional component on a player that supplies the colour used to tint held-item hand rigs (implemented by PlayerProfile).
// Lives in the glue module so Player can implement it and HandItems can read it without referencing each other.
using UnityEngine;

namespace FriendSloppy.PlayerFeatures
{
    public interface IHandTint
    {
        bool TryGetHandColor(out Color color);
    }
}
