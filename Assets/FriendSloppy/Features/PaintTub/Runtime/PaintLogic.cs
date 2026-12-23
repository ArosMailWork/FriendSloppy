// Pure rules of the paint tub (no scene objects, unit tested): is a point in the paint, and what a colour is called.
using UnityEngine;

namespace FriendSloppy.Features.PaintTub
{
    public static class PaintLogic
    {
        /// <summary>True when the feet (tub local space, floor at y 0) are inside the basin and not above the paint.</summary>
        public static bool IsInPaint(Vector3 localFeet, Vector2 innerSize, float paintHeight) =>
            Mathf.Abs(localFeet.x) <= innerSize.x * 0.5f && Mathf.Abs(localFeet.z) <= innerSize.y * 0.5f &&
            localFeet.y <= paintHeight && localFeet.y >= -0.5f;

        /// <summary>Readable name for a button label.</summary>
        public static string ColorName(Color color)
        {
            Color.RGBToHSV(color, out float h, out float s, out float v);
            if (v < 0.2f) return "Black";
            if (s < 0.2f) return v > 0.75f ? "White" : "Grey";

            float degrees = h * 360f;
            if (degrees < 15f || degrees >= 345f) return "Red";
            if (degrees < 40f) return v < 0.65f ? "Brown" : "Orange";
            if (degrees < 70f) return "Yellow";
            if (degrees < 165f) return "Green";
            if (degrees < 195f) return "Cyan";
            if (degrees < 250f) return "Blue";
            if (degrees < 290f) return "Purple";
            return "Pink";
        }
    }
}
