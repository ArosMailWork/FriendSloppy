using System;
using UnityEngine;

namespace FriendSloppy.UI
{
    public enum CursorType
    {
        Default, Play, Hit, Interact,
        Quit, Call, Settings, Link, Invite
    }

    [Serializable]
    public class CursorData
    {
        public BaseCursorManager.CursorType type = BaseCursorManager.CursorType.Custom;
        public Texture2D texture;
        public Sprite sprite;

        [Tooltip("Leave at 0,0 for top-left alignment. Set to texture dimensions/2 for center alignment")]
        public Vector2 hotspot = Vector2.zero;

        [Tooltip("If true, hotspot will be set to center of texture")]
        public bool useCenterAlignment;
    }
}
