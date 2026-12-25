// Rope feature: every tunable number in one asset (created by RopeBuilder; code falls back to these values without it).
using UnityEngine;

namespace FriendSloppy.Features.Rope
{
    public class RopeSettings : ScriptableObject
    {
        [Tooltip("Team money for one rope at the stand.")]
        public int price = 100;
        [Tooltip("How far (m) from the eyes a body can be tied or untied.")]
        public float reach = 2.5f;
        [Tooltip("Seconds of holding E to tie a knocked-out body.")]
        public float tieHoldSeconds = 1.5f;
        [Tooltip("Seconds of holding E to untie a friend (or anybody).")]
        public float untieHoldSeconds = 3f;
        [Tooltip("Seconds a tied body stays down.")]
        public float tiedSeconds = 90f;
        [Tooltip("Colour of the rope around a tied body.")]
        public Color ropeColor = new Color(0.6f, 0.45f, 0.22f);

        private static RopeSettings _fallback;

        /// <summary>The given asset, or built-in defaults when none is assigned.</summary>
        public static RopeSettings Or(RopeSettings assigned)
        {
            if (assigned) return assigned;
            if (!_fallback) _fallback = CreateInstance<RopeSettings>();
            return _fallback;
        }
    }
}
