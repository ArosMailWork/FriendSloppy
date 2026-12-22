using UnityEngine;

namespace FriendSloppy.Interaction
{
    /// <summary>
    /// Optional component on an item holder (next to <see cref="PlayerInventory"/>) that supplies the colour
    /// used to tint an item's hand rig. Without it the hand keeps its own material colour.
    /// </summary>
    public interface IHandTint
    {
        bool TryGetHandColor(out Color color);
    }
}
