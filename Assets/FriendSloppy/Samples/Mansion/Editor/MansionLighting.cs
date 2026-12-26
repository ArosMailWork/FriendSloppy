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
        // Least light any toon surface in the mansion gets (LightFloor): raise it when spots are still too dark.
        public const string LightFloor = "#867E95";

        private const string Warm = "#FFC68A", Candle = "#FF9A4D", Moon = "#9FB4FF", Damp = "#B9C9A0";

        public static readonly Lamp[] Lamps =
        {
            new Lamp("Hall", 0f, 4.6f, 6f, 16f, 6f, Warm, true),
            new Lamp("Hall", 0f, 0.8f, 10.6f, 6f, 2.5f, Candle),
            new Lamp("Hall", -6.5f, 2.35f, 4.4f, 6f, 1.5f, Warm), // wall sconces (MansionDecor)
            new Lamp("Hall", 6.5f, 2.35f, 4.4f, 6f, 1.5f, Warm),
            new Lamp("Hall", -6.5f, 5.45f, 7.6f, 5f, 1.2f, Warm),
            new Lamp("Hall", 6.5f, 5.45f, 7.6f, 5f, 1.2f, Warm),
            new Lamp("Dining", -11.5f, 2.5f, 6f, 11f, 4f, Warm, true),
            new Lamp("Library", 11f, 2.5f, 6f, 11f, 3.5f, Warm, true),
            new Lamp("Corridor", -10f, 2.5f, 13.5f, 9f, 2.5f, Candle),
            new Lamp("Corridor", 0f, 2.5f, 13.5f, 9f, 2.5f, Candle),
            new Lamp("Corridor", 10f, 2.5f, 13.5f, 9f, 2.5f, Candle),
            new Lamp("Kitchen", -11f, 2.5f, 19f, 9f, 4f, Warm),
            new Lamp("Laundry", 5f, 2.5f, 18.5f, 8f, 3f, Moon),
            new Lamp("StairsEast", -0.5f, 5.8f, 20f, 11f, 4f, Candle),
            new Lamp("StairsWest", -4.5f, 5.8f, 20f, 11f, 4.5f, Candle),
            new Lamp("CellarCorridor", -6.5f, 2.6f, 26.5f, 11f, 3.5f, Damp),
            new Lamp("CellarCorridor", 5.5f, 2.6f, 26.5f, 11f, 3.5f, Damp),
            new Lamp("Cellar", -1f, 2.8f, 33f, 11f, 3f, Candle, true),
            new Lamp("Cellar", 2.5f, 2f, 36f, 6f, 1.2f, Damp),
            new Lamp("Bedroom1", -12.5f, 2.5f, 3f, 8f, 3f, Warm),
            new Lamp("Bathroom", -12.5f, 2.5f, 9f, 8f, 3f, Moon),
            new Lamp("Bedroom2", 11.5f, 2.5f, 3f, 8f, 3f, Warm),
            new Lamp("Trophy", 11.5f, 2.5f, 9f, 8f, 3f, Warm),
            // One lamp per new room, no extra shadow casters.
            new Lamp("WestGallery", -17.5f, 2.6f, 14f, 11f, 2.5f, Candle),
            new Lamp("EastGallery", 16.5f, 2.6f, 14f, 11f, 2.5f, Candle),
            new Lamp("NorthCorridor", 0f, 2.6f, 26.5f, 11f, 2.5f, Candle),
            new Lamp("Ballroom", 0f, 5.6f, 34f, 15f, 8f, Warm),
            new Lamp("ServantStair", -20.1f, 5.8f, 14.5f, 8f, 2.5f, Candle),
            new Lamp("EastStair", 19.1f, 5.8f, 14.5f, 8f, 2.5f, Candle),
            new Lamp("Crypt", -9.5f, 2.6f, 33f, 10f, 4f, Damp),
            new Lamp("WineCellar", 7.5f, 2.6f, 33f, 10f, 4f, Candle),
            new Lamp("UpperWest", -17.5f, 2.6f, 14f, 11f, 2.5f, Moon),
            new Lamp("UpperEast", 16.5f, 2.6f, 14f, 11f, 2.5f, Moon),
            new Lamp("UpperHall", 0f, 2.6f, 13.5f, 11f, 2.5f, Candle),
            new Lamp("UpperNorth", 0f, 2.6f, 26.5f, 11f, 2.5f, Candle),
            new Lamp("Nursery", -12.8f, 2.8f, 20f, 8f, 2.5f, Moon),
            new Lamp("Sewing", -5f, 2.6f, 20f, 10f, 3f, Warm),
            new Lamp("Landing", 3.5f, 2.8f, 20f, 8f, 2.5f, Warm),
            new Lamp("GuestRoom", 12f, 2.8f, 20f, 8f, 2.5f, Warm),
            new Lamp("Attic", -4.5f, 2.6f, 21f, 10f, 2.5f, Damp),
            new Lamp("Attic", 3.5f, 2.6f, 21f, 10f, 2.5f, Damp),
            // Ends of the long corridors: the single middle lamp leaves them black.
            new Lamp("NorthCorridor", -11f, 2.6f, 26.5f, 8f, 2f, Candle),
            new Lamp("NorthCorridor", 10f, 2.6f, 26.5f, 8f, 2f, Candle),
            new Lamp("UpperNorth", -11f, 2.6f, 26.5f, 8f, 2f, Candle),
            new Lamp("UpperNorth", 10f, 2.6f, 26.5f, 8f, 2f, Candle),
            new Lamp("UpperHall", -11f, 2.6f, 13.5f, 8f, 2f, Candle),
            new Lamp("UpperHall", 10f, 2.6f, 13.5f, 8f, 2f, Candle),
            new Lamp("WestGallery", -17.5f, 2.6f, 4f, 8f, 2f, Candle),
            new Lamp("WestGallery", -17.5f, 2.6f, 24f, 8f, 2f, Candle),
            new Lamp("EastGallery", 16.5f, 2.6f, 4f, 8f, 2f, Candle),
            new Lamp("EastGallery", 16.5f, 2.6f, 24f, 8f, 2f, Candle),
            new Lamp("UpperWest", -17.5f, 2.6f, 4f, 8f, 2f, Moon),
            new Lamp("UpperWest", -17.5f, 2.6f, 24f, 8f, 2f, Moon),
            new Lamp("UpperEast", 16.5f, 2.6f, 4f, 8f, 2f, Moon),
            new Lamp("UpperEast", 16.5f, 2.6f, 24f, 8f, 2f, Moon),
        };
    }
}
