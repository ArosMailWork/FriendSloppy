// Player-tweakable look values (set by the Settings module, read by the FPS controller). No dependencies; extend by adding a property.
using System;

namespace FriendSloppy.PlayerFeatures
{
    public static class LookSettings
    {
        private static float _sensitivity = 1f;
        private static bool _invertY;
        private static float _fov;

        /// <summary>Multiplier on the controller's own look sensitivity (1 = unchanged).</summary>
        public static float Sensitivity { get => _sensitivity; set { _sensitivity = value; Changed?.Invoke(); } }
        public static bool InvertY { get => _invertY; set { _invertY = value; Changed?.Invoke(); } }
        /// <summary>Vertical field of view in degrees; 0 = leave the camera as it is.</summary>
        public static float Fov { get => _fov; set { _fov = value; Changed?.Invoke(); } }

        public static event Action Changed;
    }
}
