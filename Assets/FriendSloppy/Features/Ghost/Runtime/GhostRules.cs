// Ghost feature: pure rules (which living player to watch, automatic revival, revival spots). Tested in Tests/Editor.
using System.Collections.Generic;
using UnityEngine;

namespace FriendSloppy.Features.Ghost
{
    public static class GhostRules
    {
        private const int SpotsPerRing = 8;

        /// <summary>
        /// Whom to watch. living = netIds in ascending order; step +1 / -1 = next / previous, 0 = stay on current while it
        /// lives, else move on to the next one. 0 = nobody lives.
        /// </summary>
        public static uint Pick(IReadOnlyList<uint> living, uint current, int step)
        {
            int count = living.Count;
            if (count == 0) return 0;

            int at = 0;
            while (at < count && living[at] < current) at++;
            bool present = at < count && living[at] == current;
            if (step < 0) at--;
            else if (step > 0 && present) at++;
            return living[(at % count + count) % count];
        }

        /// <summary>Flat offset of revival spot number index: rings of 8 around the altar, each one metre wider.</summary>
        public static Vector3 RingSpot(int index, float radius)
        {
            float angle = index % SpotsPerRing * (360f / SpotsPerRing);
            float distance = radius + index / SpotsPerRing;
            return Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0f, distance);
        }
    }

    /// <summary>True on the one step where nobody has been there to revive the ghosts for long enough.</summary>
    public class ReviveTimer
    {
        private float _time;

        public bool Step(bool abandoned, float delta, float delay)
        {
            _time = abandoned ? _time + delta : 0f;
            if (_time < delay) return false;

            _time = 0f;
            return true;
        }
    }
}
