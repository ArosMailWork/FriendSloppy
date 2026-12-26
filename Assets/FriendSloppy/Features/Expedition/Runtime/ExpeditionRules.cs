// Pure expedition rules (quota, map cycling, all ready, countdown, one result per round). No Unity objects: see Tests.
using System;
using System.Collections.Generic;

namespace FriendSloppy.Features.Expedition
{
    public static class ExpeditionRules
    {
        public static int Quota(int baseQuota, int level, float growth) => (int)Math.Round(baseQuota * Math.Pow(growth, level));

        /// <summary>Day shown on the HUD: 1 in a new session, +1 per won round (the quota level).</summary>
        public static int Day(int quotaLevel) => quotaLevel + 1;

        public static int NextMap(int index, int count) => count > 0 ? (index + 1) % count : 0;

        public static bool AllReady(int ready, int players) => players > 0 && ready >= players;

        /// <summary>Countdown number to show at server time <paramref name="now"/>; 0 = not counting (departAt 0).</summary>
        public static int SecondsLeft(double departAt, double now) =>
            departAt > 0d ? Math.Max(1, (int)Math.Ceiling(departAt - now)) : 0;

        /// <summary>What the truck signs say (TMP rich text).</summary>
        public static string SignText(int ready, int players, int secondsLeft, bool mapMissing) =>
            mapMissing ? "Map not available.\nPick another one on the board."
            : secondsLeft > 0 ? $"<color=#FF2020><size=350%><b>{secondsLeft}</b></size></color>"
            : $"Players {ready}/{players}";

        /// <summary>Ready and total players, leaving out the excluded ones.</summary>
        public static (int ready, int players) Count<T>(IEnumerable<T> all, Func<T, bool> excluded, Func<T, bool> isReady)
        {
            int ready = 0, players = 0;
            foreach (T player in all)
            {
                if (excluded(player)) continue;
                players++;
                if (isReady(player)) ready++;
            }

            return (ready, players);
        }
    }

    /// <summary>What a session remembers between scenes.</summary>
    public class ExpeditionState
    {
        public int MapIndex;
        public int QuotaLevel { get; private set; }
        public bool OnExpedition { get; private set; }

        public void Depart() => OnExpedition = true;

        /// <summary>False (nothing changes) outside a map or when this round already has its result.</summary>
        public bool TryReport(bool success)
        {
            if (!OnExpedition) return false;

            OnExpedition = false;
            if (success) QuotaLevel++;
            return true;
        }
    }

    /// <summary>Runs while everybody is ready; anything else cancels it.</summary>
    public class Countdown
    {
        public bool Running { get; private set; }
        public float Remaining { get; private set; }

        /// <summary>True on the one tick where it reaches zero.</summary>
        public bool Tick(bool allReady, float delta, float seconds)
        {
            if (!allReady)
            {
                Running = false;
                return false;
            }

            if (!Running)
            {
                Running = true;
                Remaining = seconds;
            }

            Remaining -= delta;
            if (Remaining > 0f) return false;

            Running = false;
            return true;
        }
    }
}
