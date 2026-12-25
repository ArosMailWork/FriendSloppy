// Pure rules of the drunk effect (strength curve, restart, who is close enough), tested in EditMode.
using UnityEngine;

namespace FriendSloppy.Features.Drunk
{
    public static class DrunkMaths
    {
        /// <summary>Strength 0..1 at <paramref name="now"/>: ramps in after start and out before end.</summary>
        public static float Strength(double now, double start, double end, float fadeIn, float fadeOut)
        {
            if (now < start || now >= end) return 0f;
            float rise = fadeIn > 0f ? (float)(now - start) / fadeIn : 1f;
            float fall = fadeOut > 0f ? (float)(end - now) / fadeOut : 1f;
            return Mathf.Clamp01(Mathf.Min(rise, fall));
        }

        /// <summary>A new break: the time runs again from the full duration (no stacking). The start is placed so the
        /// strength continues from where it is now instead of jumping.</summary>
        public static void Restart(double now, ref double start, ref double end, float duration, float fadeIn, float fadeOut)
        {
            float current = Strength(now, start, end, fadeIn, fadeOut);
            start = now - current * fadeIn;
            end = now + duration;
        }

        /// <summary>Is any point of the body (the line feet..head) within <paramref name="radius"/> of the break?</summary>
        public static bool InRadius(Vector3 point, Vector3 feet, Vector3 head, float radius)
        {
            Vector3 body = head - feet;
            float t = body.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(point - feet, body) / body.sqrMagnitude) : 0f;
            return (feet + body * t - point).sqrMagnitude <= radius * radius;
        }
    }
}
