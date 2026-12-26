// Ritual feature: pure round rules (no Unity types), covered by the EditMode tests.
// Change balance constants here; change distances, timings and colours in RitualSettings.
using System;
using System.Collections.Generic;

namespace FriendSloppy.Features.Ritual
{
    public enum RitualOutcome { Running, Success, Failure }

    /// <summary>Order of a round: mana + side circles, then living sacrifices, then finishing.</summary>
    public enum RitualStage { Gathering, Sacrifice, Ready }

    public enum ChecklistState { Hidden, Done, Current, Later }

    /// <summary>One step of the HUD checklist.</summary>
    public readonly struct ChecklistRow
    {
        public readonly string Label;
        public readonly string Progress; // "1/2", empty for a step without a number
        public readonly ChecklistState State;

        public ChecklistRow(string label, int done, int total, RitualStage stage, RitualStage now, bool counted = true)
        {
            Label = label;
            Progress = counted ? $"{done}/{total}" : "";
            State = total <= 0 ? ChecklistState.Hidden
                : done >= total ? ChecklistState.Done
                : stage == now ? ChecklistState.Current
                : ChecklistState.Later;
        }
    }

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

        /// <summary>Ready to finish: quota reached and all chosen circles complete.</summary>
        public static bool IsReady(int mana, int quota, int sidesDone, int sidesTotal) => mana >= quota && sidesDone >= sidesTotal;

        /// <summary>Falls back to Gathering while the mana is below the quota; sacrifices already given stay counted.</summary>
        public static RitualStage Stage(int mana, int quota, int sidesDone, int sidesTotal, int given, int needed)
        {
            if (!IsReady(mana, quota, sidesDone, sidesTotal)) return RitualStage.Gathering;
            return given < needed ? RitualStage.Sacrifice : RitualStage.Ready;
        }

        /// <summary>The steps in the order of the round (see RitualStage). A new step = a new line here.</summary>
        public static ChecklistRow[] Checklist(int mana, int quota, int sidesDone, int sidesTotal, int given, int needed)
        {
            RitualStage now = Stage(mana, quota, sidesDone, sidesTotal, given, needed);
            return new[]
            {
                new ChecklistRow("Fill the mana circle", mana, quota, RitualStage.Gathering, now),
                new ChecklistRow("Complete the side circles", sidesDone, sidesTotal, RitualStage.Gathering, now),
                new ChecklistRow("Sacrifice living beings", given, needed, RitualStage.Sacrifice, now),
                new ChecklistRow("Finish the ritual", 0, 1, RitualStage.Ready, now, counted: false),
            };
        }

        /// <summary>Living sacrifices of a round: random in min..max (both included).</summary>
        public static int PickSacrifices(int min, int max, Random random) =>
            random.Next(Math.Max(0, min), Math.Max(Math.Max(0, min), max) + 1);

        /// <summary>One entry per connected player (true while still loading). Nobody connected = the round is not lost.</summary>
        public static bool AnyCanAct(IEnumerable<bool> players)
        {
            bool nobody = true;
            foreach (bool canAct in players)
            {
                if (canAct) return true;
                nobody = false;
            }

            return nobody;
        }

        /// <summary>Success needs a ready round AND somebody finishing it; time out always fails, ready or not.</summary>
        public static RitualOutcome Evaluate(bool ready, bool finishRequested, double timeLeft)
        {
            if (timeLeft <= 0d) return RitualOutcome.Failure;
            return ready && finishRequested ? RitualOutcome.Success : RitualOutcome.Running;
        }

        /// <summary>Mana can only be spent when there is enough of it.</summary>
        public static bool CanSpend(int mana, int amount) => amount >= 0 && mana >= amount;

        /// <summary>Team money for the mana above the quota.</summary>
        public static int Reward(int mana, int quota, int moneyPerSurplusMana) =>
            Math.Max(0, mana - quota) * Math.Max(0, moneyPerSurplusMana);

        /// <summary>
        /// Value left after a hit at `speed` (m/s): above `minSpeed` each extra m/s takes `lossPerSpeed` of the start value
        /// (at least 1). Never below `floorPercent` of the start value, nor below 1 when the start value is 1 or more.
        /// </summary>
        public static int ManaAfterImpact(int current, int start, float speed, float minSpeed, float lossPerSpeed, int floorPercent)
        {
            if (speed <= minSpeed) return current;

            int floor = Math.Max(Math.Min(1, start), (start * floorPercent + 99) / 100); // rounded up
            int loss = Math.Max(1, (int)Math.Round(start * lossPerSpeed * (speed - minSpeed)));
            return Math.Max(Math.Min(floor, current), current - loss);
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
