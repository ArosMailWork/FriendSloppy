using System;
using UnityEngine;

// Token: 0x020000DC RID: 220

namespace FriendSloppy.Features.HandItems
{
    [Serializable]
    public class ItemAction
    {
        [Tooltip("Display name for the action (e.g., 'Use', 'Throw', 'Consume')")]
        public string actionName;

        [Tooltip("Key to display for this action (e.g., 'E', 'F', 'G', 'Left Click')")]
        public string key;

        [Tooltip("If true, shows 'Hold' text. If false, no hold text is shown.")]
        public bool isHold;
    }
}
