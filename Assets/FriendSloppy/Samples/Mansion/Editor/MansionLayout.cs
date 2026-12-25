// Mansion floor plan as plain data (metres, x east, z north). Add a room: one Room row plus at least one Door row to it.
// Every room is a closed box that builds its own walls; a door cuts the same hole into both rooms. No UnityEngine here.
namespace FriendSloppy.Samples.Mansion.Editor
{
    public sealed class Room
    {
        public readonly string Name, Wall, Floor;
        public readonly int Level, Levels;
        public readonly float X0, Z0, X1, Z1;

        public Room(string name, int level, int levels, float x0, float z0, float x1, float z1, string wall, string floor)
        {
            Name = name; Level = level; Levels = levels; X0 = x0; Z0 = z0; X1 = x1; Z1 = z1; Wall = wall; Floor = floor;
        }

        public float BaseY => Level * MansionLayout.LevelHeight;
        public float TopY => BaseY + (Levels - 1) * MansionLayout.LevelHeight + MansionLayout.ClearHeight;
    }

    public sealed class Door
    {
        public readonly string A, B;
        public readonly int Level;
        public readonly float At, Width; // At = world x (wall running east-west) or z (wall running north-south)

        public Door(string a, string b, int level, float at, float width)
        {
            A = a; B = b; Level = level; At = at; Width = width;
        }
    }

    /// <summary>A flight running along z from (ZFrom, YFrom) to (ZTo, YTo): visual steps on an invisible ramp.</summary>
    public sealed class Stair
    {
        public readonly string Room;
        public readonly float X, Width, ZFrom, YFrom, ZTo, YTo;

        public readonly bool Railed; // open sides: invisible walls stop players from leaving them

        public Stair(string room, float x, float width, float zFrom, float yFrom, float zTo, float yTo, bool railed = false)
        {
            Railed = railed;
            Room = room; X = x; Width = width; ZFrom = zFrom; YFrom = yFrom; ZTo = zTo; YTo = yTo;
        }
    }

    /// <summary>Extra walkable block inside a room (gallery, stair landing); TopY is world height.</summary>
    public sealed class Slab
    {
        public readonly string Room;
        public readonly float X0, Z0, X1, Z1, TopY, Thickness;

        public Slab(string room, float x0, float z0, float x1, float z1, float topY, float thickness)
        {
            Room = room; X0 = x0; Z0 = z0; X1 = x1; Z1 = z1; TopY = topY; Thickness = thickness;
        }
    }

    public static class MansionLayout
    {
        public const float LevelHeight = 3.5f;    // floor to floor
        public const float ClearHeight = 3.2f;    // floor to ceiling of a one-level room
        public const float SlabThickness = 0.15f; // floor / ceiling slab
        public const float WallHalf = 0.1f;       // each room's own wall thickness
        public const float DoorHeight = 2.5f;
        public const float RailHeight = 1.1f;
        public const float StairRailHeight = 2.5f; // above the slope; a jump reaches 2.15 m

        public const string Ceiling = "#3A332E";
        public const string Wood = "#5B3A26";     // stairs, gallery, railings

        public static readonly Room[] Rooms =
        {
            //        name              lv n     x0    z0    x1    z1  wall       floor
            new Room("Hall",             0, 2,  -7f,   0f,   7f,  12f, "#7A2F33", "#4A3528"), // wine red, two storeys
            new Room("Dining",           0, 1, -16f,   0f,  -7f,  12f, "#2F5D46", "#6B4A30"), // green
            new Room("Library",          0, 1,   7f,   0f,  15f,  12f, "#2C3E66", "#5A3D2B"), // navy
            new Room("Corridor",         0, 1, -16f,  12f,  15f,  15f, "#8A7A5C", "#5E2A2A"), // beige, red runner
            new Room("Kitchen",          0, 1, -16f,  15f,  -6f,  25f, "#D9C27A", "#A9A49A"), // butter yellow
            new Room("Laundry",          0, 1,   1f,  15f,   9f,  25f, "#7FB3C2", "#8C8C8C"), // pale blue
            new Room("StairsEast",      -1, 2,  -2f,  15f,   1f,  25f, "#4E4A52", "#35333A"),
            new Room("StairsWest",      -1, 2,  -6f,  15f,  -3f,  25f, "#4E4A52", "#35333A"),
            new Room("CellarCorridor",  -1, 1, -12f,  25f,  11f,  28f, "#56584F", "#3C3B36"), // mossy stone
            new Room("Cellar",          -1, 1,  -6f,  28f,   4f,  38f, "#6A4F3F", "#403A34"), // brick brown
            new Room("Bedroom1",         1, 1, -16f,   0f,  -7f,   6f, "#8E5A86", "#6B4A30"), // plum
            new Room("Bathroom",         1, 1, -16f,   6f,  -7f,  12f, "#9FD6CB", "#E3E3DD"), // mint
            new Room("Bedroom2",         1, 1,   7f,   0f,  15f,   6f, "#C7785A", "#6B4A30"), // terracotta
            new Room("Trophy",           1, 1,   7f,   6f,  15f,  12f, "#B08A2E", "#3E2A22"), // mustard gold
            // ground floor ring around the hall, ball room with a bridge, servant stairs
            new Room("WestGallery",      0, 1, -19f,   0f, -16f,  28f, "#6B5442", "#3B2A20"), // walnut
            new Room("EastGallery",      0, 1,  15f,   0f,  18f,  28f, "#3F5A5A", "#3B2A20"), // slate teal
            new Room("NorthCorridor",    0, 1, -16f,  25f,  15f,  28f, "#6A5A70", "#4A2A2A"), // dusty violet
            new Room("Ballroom",         0, 2,  -7f,  28f,   7f,  40f, "#6E2F4A", "#8A6A48"), // dark rose, two storeys
            new Room("ServantStair",     0, 2, -21.2f, 10f, -19f,  19f, "#8C7B66", "#35333A"),
            new Room("EastStair",        0, 2,  18f,  10f, 20.2f, 19f, "#66707A", "#35333A"),
            // cellar
            new Room("Crypt",           -1, 1, -13f,  28f,  -6f,  38f, "#4B5560", "#2F3033"), // cold blue grey
            new Room("WineCellar",      -1, 1,   4f,  28f,  11f,  38f, "#5B2F35", "#3C332C"), // wine dregs
            // upper floor: a ring of corridors with rooms between them
            new Room("UpperWest",        1, 1, -19f,   0f, -16f,  28f, "#7C6A52", "#5A3D2B"), // tan
            new Room("UpperEast",        1, 1,  15f,   0f,  18f,  28f, "#52675A", "#5A3D2B"), // sage
            new Room("UpperHall",        1, 1, -16f,  12f,  15f,  15f, "#8B5E4A", "#4A1F2A"), // rust
            new Room("UpperNorth",       1, 1, -16f,  25f,  15f,  28f, "#4C5478", "#2F2A3A"), // indigo
            new Room("Nursery",          1, 2, -16f,  15f,  -9f,  25f, "#E0B7B7", "#8F744B"), // faded pink
            new Room("Sewing",           1, 1,  -9f,  15f,  -1f,  25f, "#A8B86E", "#6B4A30"), // olive
            new Room("Landing",          1, 1,  -1f,  15f,   8f,  25f, "#A67C52", "#43291A"), // ochre
            new Room("GuestRoom",        1, 2,   8f,  15f,  15f,  25f, "#8FA9C9", "#6B4A30"), // powder blue
            new Room("Attic",            2, 1,  -9f,  17f,   8f,  25f, "#6E5A45", "#4F3B28"), // raw timber
        };

        public static readonly Door[] Doors =
        {
            new Door("Hall", "Dining", 0, 6f, 2f),
            new Door("Hall", "Library", 0, 6f, 2f),
            new Door("Hall", "Corridor", 0, -5f, 1.8f),
            new Door("Hall", "Corridor", 0, 5f, 1.8f),
            new Door("Dining", "Corridor", 0, -11.5f, 1.8f),
            new Door("Library", "Corridor", 0, 11f, 1.8f),
            new Door("Corridor", "Kitchen", 0, -11f, 1.8f),
            new Door("Corridor", "StairsEast", 0, -0.5f, 2f),
            new Door("Corridor", "Laundry", 0, 5f, 1.8f),
            new Door("Kitchen", "StairsWest", 0, 16.1f, 1.8f),
            new Door("StairsEast", "CellarCorridor", -1, -0.5f, 2f),
            new Door("StairsWest", "CellarCorridor", -1, -4.5f, 2f),
            new Door("CellarCorridor", "Cellar", -1, -4f, 2f),
            new Door("CellarCorridor", "Cellar", -1, 2f, 2f),
            new Door("Hall", "Bedroom1", 1, 3f, 1.8f),
            new Door("Hall", "Bathroom", 1, 9f, 1.8f),
            new Door("Hall", "Bedroom2", 1, 3f, 1.8f),
            new Door("Hall", "Trophy", 1, 9f, 1.8f),
            new Door("Bedroom1", "Bathroom", 1, -10.5f, 1.8f),
            new Door("Bedroom2", "Trophy", 1, 10.5f, 1.8f),
            // ground ring
            new Door("Corridor", "WestGallery", 0, 13.5f, 1.8f),
            new Door("Corridor", "EastGallery", 0, 13.5f, 1.8f),
            new Door("WestGallery", "NorthCorridor", 0, 26.5f, 2f),
            new Door("EastGallery", "NorthCorridor", 0, 26.5f, 2f),
            new Door("Kitchen", "WestGallery", 0, 21f, 1.8f),
            new Door("Kitchen", "NorthCorridor", 0, -9.5f, 1.8f),
            new Door("Laundry", "NorthCorridor", 0, 5f, 1.8f),
            new Door("NorthCorridor", "Ballroom", 0, -3f, 2f),
            new Door("NorthCorridor", "Ballroom", 0, 3f, 2f),
            // servant stairs: one door below, one above
            new Door("WestGallery", "ServantStair", 0, 11.4f, 1.8f),
            new Door("UpperWest", "ServantStair", 1, 18f, 1.8f),
            new Door("EastGallery", "EastStair", 0, 17.6f, 1.8f),
            new Door("UpperEast", "EastStair", 1, 11f, 1.8f),
            // cellar loop
            new Door("CellarCorridor", "Crypt", -1, -10f, 1.8f),
            new Door("CellarCorridor", "WineCellar", -1, 9f, 1.8f),
            new Door("Crypt", "Cellar", -1, 29.5f, 1.8f),
            new Door("Cellar", "WineCellar", -1, 34f, 1.8f),
            // upper floor
            new Door("UpperWest", "Bathroom", 1, 7f, 1.8f),
            new Door("UpperWest", "UpperHall", 1, 13.5f, 1.8f),
            new Door("UpperEast", "UpperHall", 1, 13.5f, 1.8f),
            new Door("UpperWest", "UpperNorth", 1, 26.5f, 2f),
            new Door("UpperEast", "UpperNorth", 1, 26.5f, 2f),
            new Door("Bathroom", "UpperHall", 1, -13.2f, 1.8f),
            new Door("Trophy", "UpperHall", 1, 12.5f, 1.8f),
            new Door("UpperHall", "Nursery", 1, -13f, 1.8f),
            new Door("UpperHall", "Sewing", 1, -5f, 1.8f),
            new Door("UpperHall", "Landing", 1, 3.5f, 1.8f),
            new Door("UpperHall", "GuestRoom", 1, 13f, 1.8f),
            new Door("Nursery", "UpperNorth", 1, -13f, 1.8f),
            new Door("Landing", "UpperNorth", 1, 3.5f, 1.8f),
            new Door("GuestRoom", "UpperNorth", 1, 13f, 1.8f),
            new Door("UpperWest", "Nursery", 1, 20f, 1.8f),
            new Door("UpperEast", "GuestRoom", 1, 20f, 1.8f),
            new Door("Nursery", "Sewing", 1, 23.3f, 1.8f),
            new Door("Sewing", "Landing", 1, 19f, 1.8f),
            new Door("Landing", "GuestRoom", 1, 23.3f, 1.8f),
            new Door("UpperNorth", "Ballroom", 1, -3f, 2f),
            new Door("UpperNorth", "Ballroom", 1, 3f, 2f),
            // attic
            new Door("Nursery", "Attic", 2, 23.3f, 1.8f),
            new Door("GuestRoom", "Attic", 2, 23.3f, 1.8f),
        };

        public static readonly Stair[] Stairs =
        {
            new Stair("Hall", -4f, 2f, 4f, 0f, 10f, LevelHeight, true),             // grand staircase, west flight
            new Stair("Hall", 4f, 2f, 4f, 0f, 10f, LevelHeight, true),              // grand staircase, east flight
            new Stair("StairsEast", -0.5f, 2.8f, 17.2f, 0f, 23f, -LevelHeight),
            new Stair("StairsWest", -4.5f, 2.8f, 17.2f, 0f, 23f, -LevelHeight),
            new Stair("ServantStair", -20.1f, 2f, 12.6f, 0f, 17.1f, LevelHeight),
            new Stair("EastStair", 19.1f, 2f, 16.4f, 0f, 11.9f, LevelHeight),
            new Stair("Ballroom", -5.9f, 2f, 38.5f, 0f, 33.5f, LevelHeight, true),   // to the west balcony
            new Stair("Ballroom", 5.9f, 2f, 38.5f, 0f, 33.5f, LevelHeight, true),    // to the east balcony
            new Stair("Nursery", -10.1f, 2f, 16.5f, LevelHeight, 21.5f, 2f * LevelHeight, true), // attic, west
            new Stair("GuestRoom", 9.1f, 2f, 16.5f, LevelHeight, 21.5f, 2f * LevelHeight, true), // attic, east
        };

        public static readonly Slab[] Slabs =
        {
            new Slab("Hall", -7f, 0.1f, -5f, 11.9f, LevelHeight, 0.3f), // gallery west (reaches the door sill)
            new Slab("Hall", 5f, 0.1f, 7f, 11.9f, LevelHeight, 0.3f),   // gallery east
            new Slab("Hall", -5f, 0.1f, 5f, 2f, LevelHeight, 0.3f),     // gallery south
            new Slab("Hall", -5f, 10f, 5f, 11.9f, LevelHeight, 0.3f),   // gallery north (stairs arrive here)
            new Slab("StairsEast", -1.9f, 15f, 0.9f, 17.2f, 0f, LevelHeight),  // solid top landing
            new Slab("StairsWest", -6f, 15f, -3.1f, 17.2f, 0f, LevelHeight),
            new Slab("ServantStair", -21.1f, 17.1f, -19.1f, 18.9f, LevelHeight, LevelHeight),  // solid top landings
            new Slab("EastStair", 18.1f, 10.1f, 20.1f, 11.9f, LevelHeight, LevelHeight),
            new Slab("Ballroom", -6.9f, 28.1f, 6.9f, 30f, LevelHeight, 0.3f),      // south balcony
            new Slab("Ballroom", -6.9f, 30f, -4.9f, 33.5f, LevelHeight, 0.3f),     // west balcony
            new Slab("Ballroom", 4.9f, 30f, 6.9f, 33.5f, LevelHeight, 0.3f),       // east balcony
            new Slab("Ballroom", -4.9f, 31.5f, 4.9f, 33.5f, LevelHeight, 0.3f),    // bridge
            new Slab("Nursery", -11.1f, 21.5f, -9.1f, 24.9f, 2f * LevelHeight, 0.3f), // attic landings
            new Slab("GuestRoom", 8.1f, 21.5f, 10.1f, 24.9f, 2f * LevelHeight, 0.3f),
        };

        // Railings on the gallery edges: x0, z0, x1, z1 (axis aligned). The gaps in the north edge are the stairs.
        public static readonly float[][] Rails =
        {
            new[] { -5f, 2f, -5f, 10f },
            new[] { 5f, 2f, 5f, 10f },
            new[] { -5f, 2f, 5f, 2f },
            new[] { -3f, 10f, 3f, 10f },
        };

        // Railings away from the hall gallery (plain posts, no decor): x0, z0, x1, z1, level.
        public static readonly float[][] LandingRails =
        {
            new[] { -4.9f, 30f, 4.9f, 30f, 1f },        // ball room: south balcony
            new[] { -4.9f, 30f, -4.9f, 31.5f, 1f },
            new[] { 4.9f, 30f, 4.9f, 31.5f, 1f },
            new[] { -4.9f, 31.5f, 4.9f, 31.5f, 1f },    // bridge, both sides
            new[] { -4.9f, 33.5f, 4.9f, 33.5f, 1f },
            new[] { -11.1f, 21.5f, -11.1f, 24.9f, 2f }, // attic landings
            new[] { 10.1f, 21.5f, 10.1f, 24.9f, 2f },
        };

        // Player spawn points in the hall (x, z).
        public static readonly float[][] Spawns =
        {
            new[] { -1.8f, 3f }, new[] { -0.6f, 3f }, new[] { 0.6f, 3f }, new[] { 1.8f, 3f },
            new[] { -1.8f, 4.4f }, new[] { -0.6f, 4.4f }, new[] { 0.6f, 4.4f }, new[] { 1.8f, 4.4f },
        };

        public static Room Find(string name)
        {
            foreach (Room room in Rooms)
                if (room.Name == name) return room;
            throw new System.ArgumentException("Unknown room: " + name);
        }

        /// <summary>The wall two rooms share: alongX = it runs east-west; line = its z (or x); from..to = shared span.</summary>
        public static bool SharedEdge(Room a, Room b, out bool alongX, out float line, out float from, out float to)
        {
            alongX = a.Z1 == b.Z0 || a.Z0 == b.Z1;
            if (alongX)
            {
                line = a.Z1 == b.Z0 ? a.Z1 : a.Z0;
                from = System.Math.Max(a.X0, b.X0);
                to = System.Math.Min(a.X1, b.X1);
            }
            else
            {
                line = a.X1 == b.X0 ? a.X1 : a.X0;
                from = System.Math.Max(a.Z0, b.Z0);
                to = System.Math.Min(a.Z1, b.Z1);
                if (a.X1 != b.X0 && a.X0 != b.X1) return false;
            }

            return to > from;
        }
    }
}
