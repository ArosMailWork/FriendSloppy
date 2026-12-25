// Optional: an Item that implements this shows an extra picture and a short text at its inventory box.
using UnityEngine;

namespace FriendSloppy.Features.InventoryHud
{
    public interface IItemHudExtra
    {
        /// <summary>Picture shown beside the box, null = none. Read every frame: cache it.</summary>
        Texture HudPicture { get; }
        /// <summary>Short text in the box's corner, null = none. Read every frame: cache it.</summary>
        string HudText { get; }
    }
}
