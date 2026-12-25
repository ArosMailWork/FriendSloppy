// Loose props and game markers as plain data. Add a prop: one row in Props (look + name + room + x/z); its height
// comes from the furniture under it. Every prop is dragged (Grabbable); none is a hand item.
namespace FriendSloppy.Samples.Mansion.Editor
{
    public sealed class PropKind
    {
        public readonly string Color;
        public readonly float W, H, D, Mass;
        public bool Heavy => Mass >= 30f; // big piece: worth much more mana (data checks only)
        public readonly int Mana; // what burning it gives
        public readonly Part[] Parts;

        public PropKind(float mass, int mana, float w, float h, float d, string color, params Part[] parts)
        {
            Mass = mass; Mana = mana; W = w; H = h; D = d; Color = color; Parts = parts;
        }
    }

    /// <summary>One visual primitive of a prop: centre and size as fractions of the prop's box.</summary>
    public sealed class Part
    {
        public readonly bool Round;
        public readonly float X, Y, Z, W, H, D;
        public readonly string Color; // null = the prop's colour

        public Part(float x, float y, float z, float w, float h, float d, bool round = false, string color = null)
        {
            X = x; Y = y; Z = z; W = w; H = h; D = d; Round = round; Color = color;
        }
    }

    public sealed class Prop
    {
        public readonly PropKind Kind;
        public readonly string Name, Room;
        public readonly float X, Z;

        public Prop(PropKind kind, string name, string room, float x, float z)
        {
            Kind = kind; Name = name; Room = room; X = x; Z = z;
        }
    }

    public sealed class Marker
    {
        public readonly string Name, Room;
        public readonly float X, Z;

        public Marker(string name, string room, float x, float z)
        {
            Name = name; Room = room; X = x; Z = z;
        }
    }

    public static class MansionProps
    {
        public const float SideCircleRadius = 1.2f;  // free floor around a SideCircle_*
        public const float MagicCircleRadius = 2.6f; // free floor around the MagicCircle

        // ---- kinds: mass (kg), mana (small 1-3, heavy 8-15; base quota in MapCatalog = about 40 % of the total), size w/h/d (m), colour, parts ----
        private static readonly PropKind Book = new PropKind(0.6f, 1, 0.3f, 0.08f, 0.22f, "#7A2233",
            new Part(0, 0, 0, 1, 1, 1), new Part(0.04f, 0, 0, 0.96f, 0.7f, 1.02f, false, "#EDE3C8"));

        private static readonly PropKind Vase = new PropKind(1.2f, 2, 0.24f, 0.4f, 0.24f, "#2E7DA8",
            new Part(0, -0.17f, 0, 1, 0.66f, 1, true), new Part(0, 0.33f, 0, 0.5f, 0.34f, 0.5f, true));

        private static readonly PropKind Candlestick = new PropKind(0.8f, 3, 0.16f, 0.36f, 0.16f, "#C9A227",
            new Part(0, -0.45f, 0, 1, 0.1f, 1, true), new Part(0, -0.1f, 0, 0.3f, 0.6f, 0.3f, true),
            new Part(0, 0.35f, 0, 0.4f, 0.3f, 0.4f, true, "#F1E9D2"));

        private static readonly PropKind Plate = new PropKind(0.4f, 1, 0.32f, 0.05f, 0.32f, "#EEF0F2",
            new Part(0, 0, 0, 1, 1, 1, true));

        private static readonly PropKind Bottle = new PropKind(0.9f, 1, 0.12f, 0.36f, 0.12f, "#1F6B3A",
            new Part(0, -0.18f, 0, 1, 0.64f, 1, true), new Part(0, 0.32f, 0, 0.4f, 0.36f, 0.4f, true));

        private static readonly PropKind Clock = new PropKind(1.5f, 2, 0.34f, 0.34f, 0.14f, "#5B3A26",
            new Part(0, 0, 0, 1, 1, 1), new Part(0, 0, -0.5f, 0.7f, 0.7f, 0.1f, false, "#F4EFDD"));

        private static readonly PropKind Trophy = new PropKind(1.8f, 3, 0.24f, 0.4f, 0.24f, "#E8B923",
            new Part(0, -0.4f, 0, 0.8f, 0.2f, 0.8f, false, "#2A2A2A"), new Part(0, -0.1f, 0, 0.25f, 0.4f, 0.25f, true),
            new Part(0, 0.3f, 0, 1, 0.4f, 1, true));

        private static readonly PropKind Painting = new PropKind(2f, 3, 0.6f, 0.08f, 0.45f, "#B5872B",
            new Part(0, 0, 0, 1, 1, 1), new Part(0, 0.1f, 0, 0.82f, 0.9f, 0.76f, false, "#3D6B8C"));

        private static readonly PropKind Armchair = new PropKind(35f, 9, 0.9f, 1f, 0.9f, "#3F6B52",
            new Part(0, -0.25f, 0, 1, 0.5f, 1), new Part(0, 0.15f, 0.38f, 1, 0.7f, 0.24f),
            new Part(-0.42f, 0.05f, -0.1f, 0.16f, 0.3f, 0.76f), new Part(0.42f, 0.05f, -0.1f, 0.16f, 0.3f, 0.76f));

        private static readonly PropKind Chest = new PropKind(45f, 11, 1.1f, 0.65f, 0.65f, "#6E4527",
            new Part(0, 0, 0, 1, 1, 1), new Part(0, 0.1f, 0, 1.02f, 0.15f, 1.02f, false, "#2A2A2A"));

        private static readonly PropKind GrandfatherClock = new PropKind(70f, 13, 0.6f, 1.9f, 0.45f, "#43291A",
            new Part(0, 0, 0, 1, 1, 1), new Part(0, 0.3f, -0.5f, 0.7f, 0.22f, 0.06f, true, "#F4EFDD"),
            new Part(0, -0.1f, -0.5f, 0.35f, 0.35f, 0.05f, false, "#C9A227"));

        private static readonly PropKind Statue = new PropKind(90f, 14, 0.7f, 1.7f, 0.7f, "#C9C5BC",
            new Part(0, -0.4f, 0, 1, 0.2f, 1), new Part(0, -0.02f, 0, 0.6f, 0.56f, 0.45f, true),
            new Part(0, 0.38f, 0, 0.45f, 0.2f, 0.45f, true));

        private static readonly PropKind Barrel = new PropKind(40f, 9, 0.8f, 1f, 0.8f, "#8A5A2E",
            new Part(0, 0, 0, 1, 1, 1, true), new Part(0, 0.3f, 0, 1.03f, 0.08f, 1.03f, true, "#2A2A2A"),
            new Part(0, -0.3f, 0, 1.03f, 0.08f, 1.03f, true, "#2A2A2A"));

        private static readonly PropKind Safe = new PropKind(110f, 15, 0.8f, 0.9f, 0.7f, "#3C4148",
            new Part(0, 0, 0, 1, 1, 1), new Part(0.1f, 0, -0.5f, 0.2f, 0.18f, 0.08f, false, "#C9CCD1"));

        public static readonly Prop[] Props =
        {
            new Prop(Candlestick, "Mantel candlestick", "Hall", -1f, 11.35f),
            new Prop(Clock, "Mantel clock", "Hall", 1f, 11.35f),
            new Prop(Vase, "Blue vase", "Hall", -6.4f, 1.6f),
            new Prop(Book, "Hall guest book", "Hall", 0.3f, 7.6f),
            new Prop(Plate, "Silver plate", "Dining", -11.5f, 4f),
            new Prop(Plate, "China plate", "Dining", -11.5f, 6.8f),
            new Prop(Plate, "Cake plate", "Dining", -11.5f, 8f),
            new Prop(Candlestick, "Dining candlestick", "Dining", -11.5f, 5.2f),
            new Prop(Bottle, "Wine bottle", "Dining", -11.2f, 6f),
            new Prop(Vase, "Sideboard vase", "Dining", -15.5f, 7f),
            new Prop(Book, "Red book", "Library", 9.8f, 2.8f),
            new Prop(Book, "Old ledger", "Library", 12f, 8.5f),
            new Prop(Candlestick, "Desk candlestick", "Library", 13f, 8.5f),
            new Prop(Painting, "Harbour painting", "Library", 9f, 10.5f),
            new Prop(Vase, "Console vase", "Corridor", -8.8f, 14.65f),
            new Prop(Clock, "Corridor clock", "Corridor", 8.3f, 14.65f),
            new Prop(Plate, "Kitchen plate", "Kitchen", -11.9f, 18.8f),
            new Prop(Bottle, "Oil bottle", "Kitchen", -15.45f, 18f),
            new Prop(Bottle, "Vinegar bottle", "Kitchen", -15.45f, 18.8f),
            new Prop(Vase, "Clay jug", "Kitchen", -9.5f, 22.45f),
            new Prop(Bottle, "Soap bottle", "Laundry", 4f, 21.55f),
            new Prop(Clock, "Broken clock", "Laundry", 2f, 19.5f),
            new Prop(Painting, "Dusty painting", "CellarCorridor", -6.5f, 26f),
            new Prop(Bottle, "Cellar bottle", "Cellar", -5.55f, 32f),
            new Prop(Candlestick, "Iron candlestick", "Cellar", -2f, 37.55f),
            new Prop(Book, "Black grimoire", "Cellar", 0f, 37.55f),
            new Prop(Book, "Diary", "Bedroom1", -15.5f, 3.5f),
            new Prop(Painting, "Portrait", "Bedroom1", -11f, 4.5f),
            new Prop(Bottle, "Perfume bottle", "Bathroom", -11.4f, 11.55f),
            new Prop(Candlestick, "Bedside candlestick", "Bedroom2", 14.5f, 3.6f),
            new Prop(Vase, "Dresser vase", "Bedroom2", 10.4f, 0.45f),
            new Prop(Trophy, "Gold cup", "Trophy", 9.5f, 11.55f),
            new Prop(Trophy, "Silver cup", "Trophy", 10.5f, 11.55f),
            new Prop(Trophy, "Piano trophy", "Trophy", 13.9f, 9.4f),

            new Prop(Armchair, "Hall armchair", "Hall", -5.6f, 8.4f),
            new Prop(GrandfatherClock, "Grandfather clock", "Hall", 6.4f, 1f),
            new Prop(Armchair, "Reading armchair", "Library", 9.8f, 5f),
            new Prop(Safe, "Safe", "Library", 13.4f, 11.4f),
            new Prop(Chest, "Linen chest", "Bedroom1", -13.5f, 4.4f),
            new Prop(Statue, "Marble statue", "Trophy", 9f, 7f),
            new Prop(Barrel, "Heavy barrel", "Cellar", -2.5f, 29.4f),
            new Prop(Chest, "Cellar chest", "Cellar", 1.8f, 37f),
            // Outer rooms: the further from the hall, the more they are worth
            new Prop(Vase, "Gallery urn", "WestGallery", -18.65f, 4.4f),
            new Prop(Painting, "Gallery landscape", "EastGallery", 17.5f, 8f),
            new Prop(Plate, "Corridor tray", "NorthCorridor", 11f, 27.65f),
            new Prop(Trophy, "Dance cup", "Ballroom", -0.6f, 39.3f),
            new Prop(Candlestick, "Piano candelabrum", "Ballroom", 0.6f, 39.3f),
            new Prop(Candlestick, "Tomb candlestick", "Crypt", -11.5f, 35f),
            new Prop(Book, "Burial register", "Crypt", -8f, 35f),
            new Prop(Trophy, "Golden reliquary", "Crypt", -10f, 37.4f),
            new Prop(Bottle, "Old vintage", "WineCellar", 6f, 37.55f),
            new Prop(Bottle, "Rare vintage", "WineCellar", 8f, 37.55f),
            new Prop(Candlestick, "Tasting candlestick", "WineCellar", 6.2f, 30.5f),
            new Prop(Book, "Upper almanac", "UpperWest", -18.65f, 23f),
            new Prop(Clock, "Drawer clock", "UpperEast", 17.65f, 4f),
            new Prop(Vase, "Landing vase", "UpperHall", 0f, 12.35f),
            new Prop(Painting, "Faded painting", "UpperNorth", 9f, 27.65f),
            new Prop(Clock, "Music box", "Nursery", -13f, 19f),
            new Prop(Vase, "Thread jar", "Sewing", -5f, 20f),
            new Prop(Candlestick, "Map candlestick", "Landing", 7f, 16.2f),
            new Prop(Clock, "Travel clock", "GuestRoom", 13.8f, 17.2f),
            new Prop(Trophy, "Attic idol", "Attic", -0.4f, 21f),
            new Prop(Painting, "Forbidden portrait", "Attic", 4f, 24.4f),

            new Prop(Safe, "Attic strongbox", "Attic", 6.8f, 18f),
            new Prop(GrandfatherClock, "Attic clock", "Attic", -7f, 17.6f),
            new Prop(Statue, "Crypt angel", "Crypt", -12.2f, 29f),
            new Prop(Chest, "Vintner chest", "WineCellar", 10f, 36.6f),
            new Prop(Statue, "Ballroom statue", "Ballroom", -3.4f, 39.2f),
        };

        public static readonly Marker[] Markers =
        {
            new Marker("MagicCircle", "Cellar", -1f, 33f),
            new Marker("SideCircle_1", "Dining", -8.5f, 2f),
            new Marker("SideCircle_2", "Library", 12f, 5.5f),
            new Marker("SideCircle_3", "Kitchen", -8.6f, 17.4f),
            new Marker("SideCircle_4", "Bedroom1", -10.6f, 3f),
            new Marker("SideCircle_5", "Bedroom2", 9.8f, 3f),
            new Marker("SideCircle_6", "Trophy", 11.3f, 8.6f),
            new Marker("Chalk_1", "Library", 9.8f, 3.3f),
            new Marker("Chalk_2", "Laundry", 2f, 18.4f),
            new Marker("Chalk_3", "Bedroom2", 10f, 0.45f),
            new Marker("Candle_1", "Hall", 0f, 11.35f),
            new Marker("Candle_2", "Hall", -6.4f, 2.4f),
            new Marker("Candle_3", "Dining", -15.5f, 5f),
            new Marker("Candle_4", "Library", 9.5f, 2.8f),
            new Marker("Candle_5", "Corridor", -8.2f, 14.65f),
            new Marker("Candle_6", "Kitchen", -13f, 22.45f),
            new Marker("Candle_7", "Laundry", 6f, 21.55f),
            new Marker("Candle_8", "CellarCorridor", 7.3f, 26f),
            new Marker("Candle_9", "Cellar", 3.2f, 37.2f),
            new Marker("Candle_10", "Bedroom1", -15.5f, 3.8f),
            new Marker("Candle_11", "Bathroom", -14f, 7f),
            new Marker("Candle_12", "Trophy", 10f, 11.55f),
            new Marker("SideCircle_7", "Crypt", -9.5f, 32f),
            new Marker("SideCircle_8", "Attic", 4.5f, 20.5f),
            new Marker("SideCircle_9", "Ballroom", 0f, 36.5f),
            new Marker("Chalk_4", "Attic", 0.5f, 21f),
            new Marker("Chalk_5", "WineCellar", 6.8f, 30.5f),
            new Marker("Candle_13", "Crypt", -11.5f, 36f),
            new Marker("Candle_14", "WineCellar", 7f, 37.55f),
            new Marker("Candle_15", "Attic", -5f, 24.3f),
            new Marker("Candle_16", "Nursery", -15.6f, 23f),
            new Marker("Candle_17", "Landing", 6.2f, 16.2f),
            new Marker("Candle_18", "Ballroom", 2.8f, 36f),

            // NPC data for a later task: the builder only creates empty objects with these names.
            new Marker("NpcSpawn_1", "Dining", -9f, 10.5f),
            new Marker("NpcSpawn_2", "Laundry", 4f, 17f),
            new Marker("NpcSpawn_3", "WestGallery", -17.5f, 8f),
            new Marker("NpcSpawn_4", "WineCellar", 7f, 33f),
            new Marker("NpcSpawn_5", "Nursery", -13.5f, 21f),
            new Marker("NpcSpawn_6", "GuestRoom", 12f, 21f),
            new Marker("NpcSpawn_7", "Ballroom", 0f, 29.5f),
            new Marker("NpcSpawn_8", "Attic", -5f, 20f),
            new Marker("HunterSpawn_1", "Crypt", -9.5f, 34f),
            new Marker("Bat_1", "Hall", 3.5f, 4.4f), // beside the player start
            new Marker("Bat_2", "EastGallery", 16.5f, 12.4f),
            new Marker("Bat_3", "Ballroom", 0.6f, 34.4f),
            new Marker("Patrol_1", "Corridor", -3f, 13.5f),
            new Marker("Patrol_2", "Library", 11f, 8f),
            new Marker("Patrol_3", "WestGallery", -17.5f, 19f),
            new Marker("Patrol_4", "EastGallery", 16.5f, 12f),
            new Marker("Patrol_5", "NorthCorridor", -11f, 26.5f),
            new Marker("Patrol_6", "NorthCorridor", 9f, 26.5f),
            new Marker("Patrol_7", "Kitchen", -8.5f, 20.5f),
            new Marker("Patrol_8", "Ballroom", 0f, 34f),
            new Marker("Patrol_9", "CellarCorridor", -8f, 26.5f),
            new Marker("Patrol_10", "CellarCorridor", 5f, 26.5f),
            new Marker("Patrol_11", "Cellar", -3f, 30.8f),
            new Marker("Patrol_12", "WineCellar", 6f, 34.5f),
            new Marker("Patrol_13", "UpperWest", -17.5f, 10f),
            new Marker("Patrol_14", "UpperEast", 16.5f, 16f),
            new Marker("Patrol_15", "UpperHall", -3f, 13.5f),
            new Marker("Patrol_16", "UpperNorth", -6f, 26.5f),
            new Marker("Patrol_17", "UpperNorth", 7f, 26.5f),
            new Marker("Patrol_18", "Sewing", -4f, 22f),
            new Marker("Patrol_19", "Landing", 5f, 22f),
            new Marker("Patrol_20", "Attic", -2f, 22f),
        };
    }
}
