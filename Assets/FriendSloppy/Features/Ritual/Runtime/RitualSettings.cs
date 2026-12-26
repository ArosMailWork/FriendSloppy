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
        [Tooltip("Seconds of holding E at the main circle to finish a ready round.")]
        public float finishHoldSeconds = 2f;
        [Tooltip("Server check: the player must be this close (m) to the centre of the main circle to finish.")]
        public float finishDistance = 5f;
        [Tooltip("Team money per mana above the quota, paid on success.")]
        public int moneyPerSurplusMana = 5;
        [Tooltip("Hits slower than this (m/s) cost a prop nothing (gentle put-downs, sliding).")]
        public float impactMinSpeed = 3.5f;
        [Tooltip("Share of the start value lost per m/s above the minimum speed.")]
        public float impactLossPerSpeed = 0.06f;
        [Tooltip("Seconds after a counted hit in which further hits are ignored (one bounce = one loss).")]
        public float impactCooldown = 0.5f;
        [Tooltip("Seconds after spawn in which hits are ignored (props settling after the scene loads).")]
        public float impactQuietSeconds = 3f;
        [Tooltip("A prop never drops below this percent of its start value.")]
        public int manaFloorPercent = 20;
        [Tooltip("How far (meters) from the camera looking at a prop shows its mana.")]
        public float manaLookRange = 6f;
        [Tooltip("Seconds the red loss number stays on screen.")]
        public float lossFlashSeconds = 1.5f;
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

        [Tooltip("HUD colour of the small caption above the timer.")]
        public Color captionColor = new Color(0.72f, 0.74f, 0.78f);
        [Tooltip("HUD checklist: steps that come later.")]
        public Color laterColor = new Color(0.55f, 0.57f, 0.62f);
        [Tooltip("HUD checklist: label of a finished step (dimmed success colour).")]
        public Color doneLabelColor = new Color(0.4f, 1f, 0.5f, 0.55f);
        [Tooltip("HUD checklist: bar behind the step to do now.")]
        public Color highlightColor = new Color(1f, 1f, 1f, 0.14f);
        [Tooltip("HUD checklist: fill of its box.")]
        public Color boxColor = new Color(0.07f, 0.08f, 0.11f, 0.5f);
        [Tooltip("HUD checklist: thin outline of its box and tick boxes.")]
        public Color outlineColor = new Color(1f, 1f, 1f, 0.45f);
        [Tooltip("Seconds the checklist takes to slide open when a round starts.")]
        public float checklistOpenSeconds = 0.3f;

        [Tooltip("Fewest living sacrifices a round asks for.")]
        public int sacrificesMin = 1;
        [Tooltip("Most living sacrifices a round asks for.")]
        public int sacrificesMax = 3;
        [Tooltip("Seconds a knocked-out or tied body has to lie in the circle to be taken.")]
        public float sacrificeLieSeconds = 1f;
        [Tooltip("Seconds of holding E to sacrifice yourself.")]
        public float selfSacrificeSeconds = 3f;
        [Tooltip("Mana a sacrificed player gives (NPC values are in NpcSettings).")]
        public int playerSacrificeMana = 25;
        [Tooltip("Colour of the mana circle and HUD hint in the sacrifice stage.")]
        public Color sacrificeColor = new Color(1f, 0.15f, 0.1f);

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
