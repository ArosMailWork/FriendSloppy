// Ritual feature: every tunable default in one asset (created by RitualBuilder; code falls back to these values without it).
// Add a field here when a new number or colour needs tweaking.
using UnityEngine;

namespace FriendSloppy.Features.Ritual
{
    [CreateAssetMenu(menuName = "FriendSloppy/Ritual Settings", fileName = "RitualSettings")]
    public class RitualSettings : ScriptableObject
    {
        [Tooltip("Length of a round in seconds.")]
        public float durationSeconds = 300f;
        [Tooltip("The timer turns red when this many seconds are left.")]
        public float warningSeconds = 30f;
        [Tooltip("Seconds the success / failure text stays on screen.")]
        public float resultSeconds = 8f;
        [Tooltip("Seconds of holding E to draw a side circle.")]
        public float drawSeconds = 3f;
        [Tooltip("Candles one side circle needs.")]
        public int candlesPerCircle = 3;
        [Tooltip("Server check: the player must be this close (m) to a side circle to draw or place a candle.")]
        public float interactDistance = 3.5f;
        [Tooltip("Chalk and candles return to their start when this far (m) below it.")]
        public float lostDepth = 10f;
        [Tooltip("Seconds the burn effect lasts.")]
        public float burnSeconds = 1.2f;
        [Tooltip("Colour of the burn effect.")]
        public Color burnColor = new Color(0.65f, 0.35f, 1f);
        [Tooltip("HUD timer colour.")]
        public Color timerColor = Color.white;
        [Tooltip("HUD timer colour in the last seconds.")]
        public Color warningColor = new Color(1f, 0.25f, 0.2f);
        [Tooltip("HUD result colour on success.")]
        public Color successColor = new Color(0.4f, 1f, 0.5f);
        [Tooltip("HUD result colour on failure.")]
        public Color failureColor = new Color(1f, 0.3f, 0.25f);

        private static RitualSettings _fallback;

        /// <summary>The given asset, or built-in defaults when none is assigned.</summary>
        public static RitualSettings Or(RitualSettings assigned)
        {
            if (assigned) return assigned;
            if (!_fallback) _fallback = CreateInstance<RitualSettings>();
            return _fallback;
        }
    }
}
