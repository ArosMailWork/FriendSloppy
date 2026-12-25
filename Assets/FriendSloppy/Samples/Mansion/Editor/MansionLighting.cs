// Mansion lights as plain data: room, position (lift = above the room floor), range, intensity, colour, shadows.
// Keep at most 4 shadow casters. No sun: the house is closed.
namespace FriendSloppy.Samples.Mansion.Editor
{
    public sealed class Lamp
    {
        public readonly string Room, Color;
        public readonly float X, Lift, Z, Range, Intensity;
        public readonly bool Shadows;

        public Lamp(string room, float x, float lift, float z, float range, float intensity, string color, bool shadows = false)
        {
            Room = room; X = x; Lift = lift; Z = z; Range = range; Intensity = intensity; Color = color; Shadows = shadows;
        }
    }

    public static class MansionLighting
    {
        public const float Brightness = 2.5f; // multiplies every lamp: the one knob when the house is too dark
        public const string Ambient = "#6E667E"; // dim violet, so unlit corners stay readable

        private const string Warm = "#FFC68A", Candle = "#FF9A4D", Moon = "#9FB4FF", Damp = "#B9C9A0";

        public static readonly Lamp[] Lamps =
        {
            new Lamp("Hall", 0f, 4.6f, 6f, 16f, 6f, Warm, true),
            new Lamp("Hall", 0f, 0.8f, 10.6f, 6f, 2.5f, Candle),
            new Lamp("Hall", -6.5f, 2.35f, 4.4f, 6f, 1.5f, Warm), // wall sconces (MansionDecor)
            new Lamp("Hall", 6.5f, 2.35f, 4.4f, 6f, 1.5f, Warm),
            new Lamp("Hall", -6.5f, 5.45f, 7.6f, 5f, 1.2f, Warm),
            new Lamp("Hall", 6.5f, 5.45f, 7.6f, 5f, 1.2f, Warm),
            new Lamp("Dining", -11.5f, 2.5f, 6f, 10f, 4f, Warm, true),
            new Lamp("Library", 11f, 2.5f, 6f, 10f, 3.5f, Warm, true),
            new Lamp("Corridor", -10f, 2.5f, 13.5f, 9f, 2.5f, Candle),
            new Lamp("Corridor", 0f, 2.5f, 13.5f, 9f, 2.5f, Candle),
            new Lamp("Corridor", 10f, 2.5f, 13.5f, 9f, 2.5f, Candle),
            new Lamp("Kitchen", -11f, 2.5f, 19f, 9f, 4f, Warm),
            new Lamp("Laundry", 5f, 2.5f, 18.5f, 8f, 3f, Moon),
            new Lamp("StairsEast", -0.5f, 5.8f, 20f, 10f, 3f, Candle),
            new Lamp("StairsWest", -4.5f, 5.8f, 20f, 10f, 3f, Candle),
            new Lamp("CellarCorridor", -4f, 2.6f, 26.5f, 8f, 2f, Damp),
            new Lamp("CellarCorridor", 4f, 2.6f, 26.5f, 8f, 2f, Damp),
            new Lamp("Cellar", -1f, 2.8f, 33f, 11f, 3f, Candle, true),
            new Lamp("Cellar", 2.5f, 2f, 36f, 6f, 1.2f, Damp),
            new Lamp("Bedroom1", -10.5f, 2.5f, 3f, 8f, 3f, Warm),
            new Lamp("Bathroom", -10.5f, 2.5f, 9f, 8f, 3f, Moon),
            new Lamp("Bedroom2", 10.5f, 2.5f, 3f, 8f, 3f, Warm),
            new Lamp("Trophy", 10.5f, 2.5f, 9f, 8f, 3f, Warm),
        };
    }
}
