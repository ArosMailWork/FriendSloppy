// Pure maths shared by the builder and the layout checks: wall panels with door holes, resting heights, which lamp
// lights which room and the light layers that keep lamps from shining through walls.
using System;
using System.Collections.Generic;
using System.Linq;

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

        /// <summary>Rendering layers 1..31 are for lamps. Layer 0 is on every mansion renderer, so lights with the
        /// default mask (candles, effects) keep lighting everything.</summary>
        public const int LampLayerBits = 31;
        public const uint DefaultLayer = 1u;

        public static float LampY(Lamp l) => MansionLayout.Find(l.Room).BaseY + l.Lift;

        /// <summary>The room including its floor and ceiling slabs.</summary>
        public static Box3 ShellOf(Room r) => new Box3(r.X0, r.BaseY - MansionLayout.SlabThickness, r.Z0,
            r.X1, r.TopY + MansionLayout.SlabThickness, r.Z1);

        /// <summary>The flat opening of a door.</summary>
        public static Box3 DoorBox(Door d)
        {
            MansionLayout.SharedEdge(MansionLayout.Find(d.A), MansionLayout.Find(d.B), out bool alongX, out float line, out _, out _);
            float sill = d.Level * MansionLayout.LevelHeight, top = sill + MansionLayout.DoorHeight;
            return alongX ? new Box3(d.At - d.Width / 2, sill, line, d.At + d.Width / 2, top, line)
                : new Box3(line, sill, d.At - d.Width / 2, line, top, d.At + d.Width / 2);
        }

        public static float Distance(float x, float y, float z, Box3 b)
        {
            float dx = Math.Max(0f, Math.Max(b.X0 - x, x - b.X1));
            float dy = Math.Max(0f, Math.Max(b.Y0 - y, y - b.Y1));
            float dz = Math.Max(0f, Math.Max(b.Z0 - z, z - b.Z1));
            return (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        /// <summary>The lamp's own room plus the rooms behind a door that its range reaches. A floor or a wall without
        /// a door always stops it.</summary>
        public static HashSet<string> LitRooms(Lamp lamp)
        {
            var rooms = new HashSet<string> { lamp.Room };
            foreach (Door d in MansionLayout.Doors)
                if ((d.A == lamp.Room || d.B == lamp.Room) && Distance(lamp.X, LampY(lamp), lamp.Z, DoorBox(d)) < lamp.Range)
                    rooms.Add(d.A == lamp.Room ? d.B : d.A);
            return rooms;
        }

        /// <summary>A colour (0, 1, 2...) per lamp by graph colouring. Two lamps get different colours when one of them
        /// lights a room that the other one reaches but must not light.</summary>
        public static int[] LampColours(Lamp[] lamps)
        {
            var lit = new HashSet<string>[lamps.Length];
            var conflicts = new HashSet<int>[lamps.Length];
            for (int i = 0; i < lamps.Length; i++)
            {
                lit[i] = LitRooms(lamps[i]);
                conflicts[i] = new HashSet<int>();
            }

            foreach (Room room in MansionLayout.Rooms)
                for (int blocked = 0; blocked < lamps.Length; blocked++)
                {
                    Lamp lamp = lamps[blocked];
                    if (lit[blocked].Contains(room.Name) || Distance(lamp.X, LampY(lamp), lamp.Z, ShellOf(room)) >= lamp.Range)
                        continue;

                    for (int i = 0; i < lamps.Length; i++)
                        if (lit[i].Contains(room.Name))
                        {
                            conflicts[i].Add(blocked);
                            conflicts[blocked].Add(i);
                        }
                }

            var colours = new int[lamps.Length];
            for (int i = 0; i < colours.Length; i++) colours[i] = -1;
            var used = new HashSet<int>();
            for (int done = 0; done < lamps.Length; done++)
            {
                // The lamp with the most differently coloured neighbours first (DSatur): needs few colours.
                int next = -1, nextTaken = -1;
                for (int i = 0; i < lamps.Length; i++)
                {
                    if (colours[i] >= 0) continue;
                    used.Clear();
                    foreach (int j in conflicts[i])
                        if (colours[j] >= 0) used.Add(colours[j]);
                    if (used.Count > nextTaken || used.Count == nextTaken && conflicts[i].Count > conflicts[next].Count)
                    {
                        next = i;
                        nextTaken = used.Count;
                    }
                }

                used.Clear();
                foreach (int j in conflicts[next])
                    if (colours[j] >= 0) used.Add(colours[j]);
                int colour = 0;
                while (used.Contains(colour)) colour++;
                colours[next] = colour;
            }

            return colours;
        }

        /// <summary>Rendering layer mask per lamp. A colour beyond <see cref="LampLayerBits"/> gets 0 (checked by MansionChecks).</summary>
        public static uint[] LampMasks(Lamp[] lamps)
        {
            int[] colours = LampColours(lamps);
            var masks = new uint[lamps.Length];
            for (int i = 0; i < masks.Length; i++) masks[i] = colours[i] < LampLayerBits ? 1u << (colours[i] + 1) : 0u;
            return masks;
        }

        /// <summary>Rendering layer mask of everything standing in a room.</summary>
        public static uint RoomMask(string room, Lamp[] lamps, uint[] lampMasks)
        {
            uint mask = DefaultLayer;
            for (int i = 0; i < lamps.Length; i++)
                if (LitRooms(lamps[i]).Contains(room)) mask |= lampMasks[i];
            return mask;
        }

        private const float LightGrid = 1f, LightGridInset = 0.4f; // metres between floor samples, and from the walls
        private const int ToonBands = 4;                             // _ShadowSteps of the toon shader

        /// <summary>Estimated lamp light on the floor of a room, sampled on a grid (toon bands, no shadows): the average
        /// and the darkest sample. Same falloff as URP point lights.</summary>
        public static void FloorLight(Room room, Lamp[] lamps, out float average, out float darkest)
        {
            var lamped = lamps.Where(l => LitRooms(l).Contains(room.Name)).ToList();
            float sum = 0f;
            int count = 0;
            darkest = float.MaxValue;
            foreach (float x in Samples(room.X0, room.X1))
            foreach (float z in Samples(room.Z0, room.Z1))
            {
                float y = room.BaseY, light = 0f;
                foreach (Slab s in MansionLayout.Slabs) // solid landings: their top is the floor there
                    if (s.Room == room.Name && x >= s.X0 && x <= s.X1 && z >= s.Z0 && z <= s.Z1
                        && s.TopY - s.Thickness <= room.BaseY + 0.01f)
                        y = Math.Max(y, s.TopY);

                foreach (Lamp lamp in lamped)
                {
                    float dx = lamp.X - x, dy = LampY(lamp) - y, dz = lamp.Z - z;
                    float d2 = dx * dx + dy * dy + dz * dz, range2 = lamp.Range * lamp.Range;
                    if (dy <= 0f || d2 >= range2) continue;

                    float fade = 1f - d2 / range2 * (d2 / range2);
                    float band = Math.Min(ToonBands, (int)(dy / (float)Math.Sqrt(d2) * ToonBands) + 1) / (float)ToonBands;
                    light += lamp.Intensity * MansionLighting.Brightness * Luminance(lamp.Color) * fade * fade * band / d2;
                }

                sum += light;
                count++;
                darkest = Math.Min(darkest, light);
            }

            average = sum / count;
        }

        private static IEnumerable<float> Samples(float from, float to)
        {
            from += LightGridInset;
            to -= LightGridInset;
            int count = Math.Max(2, (int)Math.Ceiling((to - from) / LightGrid) + 1);
            for (int i = 0; i < count; i++) yield return from + (to - from) * i / (count - 1);
        }

        /// <summary>Perceived brightness of a "#RRGGBB" colour in linear space (0..1).</summary>
        private static float Luminance(string hex)
        {
            float Linear(int at)
            {
                float c = Convert.ToInt32(hex.Substring(at, 2), 16) / 255f;
                return c <= 0.04045f ? c / 12.92f : (float)Math.Pow((c + 0.055f) / 1.055f, 2.4);
            }

            return 0.2126f * Linear(1) + 0.7152f * Linear(3) + 0.0722f * Linear(5);
        }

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
