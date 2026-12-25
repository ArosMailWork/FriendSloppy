// Pure maths shared by the builder and the layout checks: wall panels with door holes, resting heights.
using System;
using System.Collections.Generic;

namespace FriendSloppy.Samples.Mansion.Editor
{
    /// <summary>Axis aligned box given by its min and max corner.</summary>
    public struct Box3
    {
        public float X0, Y0, Z0, X1, Y1, Z1;

        public Box3(float x0, float y0, float z0, float x1, float y1, float z1)
        {
            X0 = x0; Y0 = y0; Z0 = z0; X1 = x1; Y1 = y1; Z1 = z1;
        }

        public static Box3 At(float x, float bottom, float z, float w, float h, float d) =>
            new Box3(x - w / 2, bottom, z - d / 2, x + w / 2, bottom + h, z + d / 2);

        public bool Overlaps(Box3 o, float slack = 0.001f) =>
            X0 < o.X1 - slack && o.X0 < X1 - slack && Y0 < o.Y1 - slack && o.Y0 < Y1 - slack && Z0 < o.Z1 - slack && o.Z0 < Z1 - slack;

        public bool ContainsXZ(float x, float z) => x >= X0 && x <= X1 && z >= Z0 && z <= Z1;
    }

    public static class MansionGeometry
    {
        private const float MaxRestHeight = 1.6f; // furniture higher than this above the floor is not a surface

        public static Box3 BoxOf(Piece p) => Box3.At(p.X, p.Bottom, p.Z, p.W, p.H, p.D);

        private const int ShadowmaskChannels = 4; // Unity stores at most 4 overlapping baked shadows
        private const float RailThickness = 0.1f, RailSegment = 0.5f;

        /// <summary>Lamp indices by shadow priority: the first lamp of every room, then the others in table order.</summary>
        public static List<int> ShadowPriority(Lamp[] lamps)
        {
            var order = new List<int>();
            var rooms = new HashSet<string>();
            for (int i = 0; i < lamps.Length; i++)
                if (rooms.Add(lamps[i].Room)) order.Add(i);
            for (int i = 0; i < lamps.Length; i++)
                if (!order.Contains(i)) order.Add(i);
            return order;
        }

        /// <summary>Planned shadowmask channel per lamp, -1 = no baked shadow. Lamps whose ranges overlap need different
        /// channels; without = lamps the bake had to give up.</summary>
        public static int[] ShadowChannels(Lamp[] lamps, ICollection<int> without = null)
        {
            var channels = new int[lamps.Length];
            for (int i = 0; i < channels.Length; i++) channels[i] = -1;
            foreach (int i in ShadowPriority(lamps))
                for (int channel = 0; channel < ShadowmaskChannels && channels[i] < 0; channel++)
                {
                    if (without != null && without.Contains(i)) break;
                    bool free = true;
                    for (int j = 0; j < lamps.Length; j++)
                        free &= channels[j] != channel || !LampsOverlap(lamps[i], lamps[j]);
                    if (free) channels[i] = channel;
                }

            return channels;
        }

        public static bool LampsOverlap(Lamp a, Lamp b)
        {
            float dx = a.X - b.X, dz = a.Z - b.Z, reach = a.Range + b.Range;
            float dy = MansionLayout.Find(a.Room).BaseY + a.Lift - MansionLayout.Find(b.Room).BaseY - b.Lift;
            return dx * dx + dy * dy + dz * dz < reach * reach;
        }

        /// <summary>Invisible walls along both sides of a flight: short boxes that follow the slope.</summary>
        public static List<Box3> StairRails(Stair s)
        {
            var boxes = new List<Box3>();
            float zMin = Math.Min(s.ZFrom, s.ZTo), zMax = Math.Max(s.ZFrom, s.ZTo);
            int count = (int)Math.Ceiling((zMax - zMin) / RailSegment);
            for (int i = 0; i < count; i++)
            {
                float z0 = zMin + (zMax - zMin) * i / count, z1 = zMin + (zMax - zMin) * (i + 1) / count;
                float y0 = s.YFrom + (s.YTo - s.YFrom) * (z0 - s.ZFrom) / (s.ZTo - s.ZFrom);
                float y1 = s.YFrom + (s.YTo - s.YFrom) * (z1 - s.ZFrom) / (s.ZTo - s.ZFrom);
                float bottom = Math.Min(y0, y1), top = Math.Max(y0, y1) + MansionLayout.StairRailHeight;
                float left = s.X - s.Width / 2, right = s.X + s.Width / 2;
                boxes.Add(new Box3(left, bottom, z0, left + RailThickness, top, z1));
                boxes.Add(new Box3(right - RailThickness, bottom, z0, right, top, z1));
            }

            return boxes;
        }

        /// <summary>Height an item rests at: top of the highest furniture under (x, z), else the floor.</summary>
        public static float SurfaceY(string room, float x, float z)
        {
            float floor = MansionLayout.Find(room).BaseY, y = floor;
            foreach (Piece p in MansionFurniture.Pieces)
                if (p.Room == room && p.Top - floor <= MaxRestHeight && BoxOf(p).ContainsXZ(x, z))
                    y = Math.Max(y, p.Top);
            return y;
        }

        public static Box3 BoxOf(Prop p) => Box3.At(p.X, SurfaceY(p.Room, p.X, p.Z), p.Z, p.Kind.W, p.Kind.H, p.Kind.D);

        /// <summary>The wall boxes of one room, with a hole for every door that touches it.</summary>
        public static List<Box3> Walls(Room room)
        {
            var walls = new List<Box3>();
            const float t = MansionLayout.WallHalf;
            // South and north span the full width; west and east fit between them, so nothing overlaps.
            AddWall(walls, room, true, room.Z0, room.Z0, room.Z0 + t, room.X0, room.X1);
            AddWall(walls, room, true, room.Z1, room.Z1 - t, room.Z1, room.X0, room.X1);
            AddWall(walls, room, false, room.X0, room.X0, room.X0 + t, room.Z0 + t, room.Z1 - t);
            AddWall(walls, room, false, room.X1, room.X1 - t, room.X1, room.Z0 + t, room.Z1 - t);
            return walls;
        }

        private static void AddWall(List<Box3> walls, Room room, bool alongX, float line, float near, float far, float from, float to)
        {
            var holes = new List<Door>();
            foreach (Door door in MansionLayout.Doors)
            {
                if (door.A != room.Name && door.B != room.Name) continue;
                if (MansionLayout.SharedEdge(MansionLayout.Find(door.A), MansionLayout.Find(door.B), out bool x, out float l, out _, out _)
                    && x == alongX && l == line)
                    holes.Add(door);
            }

            var cuts = new List<float> { from, to };
            foreach (Door door in holes)
            {
                cuts.Add(door.At - door.Width / 2);
                cuts.Add(door.At + door.Width / 2);
            }

            cuts.Sort();
            for (int i = 0; i + 1 < cuts.Count; i++)
            {
                float u0 = cuts[i], u1 = cuts[i + 1], mid = (u0 + u1) / 2;
                if (u1 - u0 < 0.001f) continue;

                var inside = holes.FindAll(d => Math.Abs(mid - d.At) < d.Width / 2);
                inside.Sort((a, b) => a.Level.CompareTo(b.Level));
                float y = room.BaseY;
                foreach (Door door in inside)
                {
                    float sill = door.Level * MansionLayout.LevelHeight;
                    Add(walls, alongX, u0, u1, near, far, y, sill - MansionLayout.SlabThickness);
                    y = sill + MansionLayout.DoorHeight;
                }

                Add(walls, alongX, u0, u1, near, far, y, room.TopY);
            }
        }

        private static void Add(List<Box3> walls, bool alongX, float u0, float u1, float near, float far, float y0, float y1)
        {
            if (y1 - y0 < 0.001f) return;
            walls.Add(alongX ? new Box3(u0, y0, near, u1, y1, far) : new Box3(near, y0, u0, far, y1, u1));
        }
    }
}
