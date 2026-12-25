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
