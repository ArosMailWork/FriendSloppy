// Ritual feature: pure round rules (no Unity types), covered by the EditMode tests.
// Change balance constants here; change distances, timings and colours in RitualSettings.
using System;

namespace FriendSloppy.Features.Ritual
{
    public enum RitualOutcome { Running, Success, Failure }

    public static class RitualRules
    {
        public const int MinSideCircles = 1;  // fewest side circles a round asks for
        public const int MaxSideCircles = 3;  // most side circles a round asks for
        public const float ManaPerKg = 2f;    // fallback mana of a prop without ManaValue: mass x this
        public const int MinFallbackMana = 1; // fallback floor (very light things)
        public const int MaxFallbackMana = 100; // fallback cap (very heavy things)

        public static int ManaForMass(float kg) =>
            Math.Max(MinFallbackMana, Math.Min(MaxFallbackMana, (int)Math.Round(kg * ManaPerKg, MidpointRounding.AwayFromZero)));

        /// <summary>Requested count clamped to 1..3 and to the spots the map has (0 spots = 0).</summary>
        public static int ClampSideCount(int requested, int availableSpots) =>
            Math.Min(Math.Max(MinSideCircles, Math.Min(MaxSideCircles, requested)), Math.Max(0, availableSpots));

        /// <summary>`count` different indices out of 0..total-1, in random order.</summary>
        public static int[] PickIndices(int count, int total, Random random)
        {
            var pool = new int[total];
            for (int i = 0; i < total; i++) pool[i] = i;

            var picked = new int[Math.Max(0, Math.Min(count, total))];
            for (int i = 0; i < picked.Length; i++)
            {
                int j = random.Next(i, total);
                picked[i] = pool[j];
                pool[j] = pool[i];
            }

            return picked;
        }

        /// <summary>Time out wins over a goal met on the same tick.</summary>
        public static RitualOutcome Evaluate(int mana, int quota, int sidesDone, int sidesTotal, double timeLeft)
        {
            if (timeLeft <= 0d) return RitualOutcome.Failure;
            return mana >= quota && sidesDone >= sidesTotal ? RitualOutcome.Success : RitualOutcome.Running;
        }

        /// <summary>Draw progress 0..1 after `deltaTime` more seconds of holding.</summary>
        public static float StepDraw(float progress, float deltaTime, float drawSeconds) =>
            drawSeconds <= 0f ? 1f : Math.Min(1f, progress + deltaTime / drawSeconds);

        /// <summary>mm:ss, rounded up so 00:00 only shows when the time is really over.</summary>
        public static string FormatTime(double seconds)
        {
            int total = (int)Math.Ceiling(Math.Max(0d, seconds));
            return $"{total / 60:00}:{total % 60:00}";
        }
    }
}
