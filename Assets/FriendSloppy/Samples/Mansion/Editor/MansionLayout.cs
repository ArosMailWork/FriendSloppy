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
            new Room("Kitchen",          0, 1, -16f,  15f,  -6f,  23f, "#D9C27A", "#A9A49A"), // butter yellow
            new Room("Laundry",          0, 1,   1f,  15f,   9f,  22f, "#7FB3C2", "#8C8C8C"), // pale blue
            new Room("StairsEast",      -1, 2,  -2f,  15f,   1f,  25f, "#4E4A52", "#35333A"),
            new Room("StairsWest",      -1, 2,  -6f,  15f,  -3f,  25f, "#4E4A52", "#35333A"),
            new Room("CellarCorridor",  -1, 1,  -8f,  25f,   8f,  28f, "#56584F", "#3C3B36"), // mossy stone
            new Room("Cellar",          -1, 1,  -6f,  28f,   4f,  38f, "#6A4F3F", "#403A34"), // brick brown
            new Room("Bedroom1",         1, 1, -14f,   0f,  -7f,   6f, "#8E5A86", "#6B4A30"), // plum
            new Room("Bathroom",         1, 1, -14f,   6f,  -7f,  12f, "#9FD6CB", "#E3E3DD"), // mint
            new Room("Bedroom2",         1, 1,   7f,   0f,  14f,   6f, "#C7785A", "#6B4A30"), // terracotta
            new Room("Trophy",           1, 1,   7f,   6f,  14f,  12f, "#B08A2E", "#3E2A22"), // mustard gold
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
        };

        public static readonly Stair[] Stairs =
        {
            new Stair("Hall", -4f, 2f, 4f, 0f, 10f, LevelHeight, true),             // grand staircase, west flight
            new Stair("Hall", 4f, 2f, 4f, 0f, 10f, LevelHeight, true),              // grand staircase, east flight
            new Stair("StairsEast", -0.5f, 2.8f, 17.2f, 0f, 23f, -LevelHeight),
            new Stair("StairsWest", -4.5f, 2.8f, 17.2f, 0f, 23f, -LevelHeight),
        };

        public static readonly Slab[] Slabs =
        {
            new Slab("Hall", -7f, 0.1f, -5f, 11.9f, LevelHeight, 0.3f), // gallery west (reaches the door sill)
            new Slab("Hall", 5f, 0.1f, 7f, 11.9f, LevelHeight, 0.3f),   // gallery east
            new Slab("Hall", -5f, 0.1f, 5f, 2f, LevelHeight, 0.3f),     // gallery south
            new Slab("Hall", -5f, 10f, 5f, 11.9f, LevelHeight, 0.3f),   // gallery north (stairs arrive here)
            new Slab("StairsEast", -1.9f, 15f, 0.9f, 17.2f, 0f, LevelHeight),  // solid top landing
            new Slab("StairsWest", -6f, 15f, -3.1f, 17.2f, 0f, LevelHeight),
        };

        // Railings on the gallery edges: x0, z0, x1, z1 (axis aligned). The gaps in the north edge are the stairs.
        public static readonly float[][] Rails =
        {
            new[] { -5f, 2f, -5f, 10f },
            new[] { 5f, 2f, 5f, 10f },
            new[] { -5f, 2f, 5f, 2f },
            new[] { -3f, 10f, 3f, 10f },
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
