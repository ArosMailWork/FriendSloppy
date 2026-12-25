// Checks how the house is walked: loops on the room graph, free floor between doors and stairs, railed edges.
// A node is one floor of one room ((room, level)); doors and stairs are the edges. Extend: add a method to Run.
using System;
using System.Collections.Generic;

namespace FriendSloppy.Samples.Mansion.Editor
{
    public static class MansionRouteChecks
    {
        public const float PlayerRadius = 0.4f;
        private const float ClosetArea = 20f;   // m2: only floors this small may have a single way out
        private const float Cell = 0.1f;        // grid of the walking check (m)
        private const float Step = 0.5f;        // how far in front of a stair end the walk starts (m)
        private const float UseReach = 1.3f;    // circles, chalk and candles must be this close to walkable floor (m)

        public static bool IsNpcMarker(Marker m) =>
            m.Name.StartsWith("NpcSpawn_") || m.Name.StartsWith("HunterSpawn_") || m.Name.StartsWith("Patrol_");

        public static void Run(List<string> errors)
        {
            CheckLoops(errors);
            CheckWalking(errors);
            CheckEdges(errors);
        }

        private static int LevelOf(float y) => (int)Math.Round(y / MansionLayout.LevelHeight);

        /// <summary>Every floor of every room: its base floor plus each level that has a slab to stand on.</summary>
        public static List<(string room, int level)> Floors()
        {
            var floors = new List<(string, int)>();
            foreach (Room r in MansionLayout.Rooms) floors.Add((r.Name, r.Level));
            foreach (Slab s in MansionLayout.Slabs)
                if (!floors.Contains((s.Room, LevelOf(s.TopY)))) floors.Add((s.Room, LevelOf(s.TopY)));
            return floors;
        }

        private static float Area((string room, int level) floor)
        {
            Room r = MansionLayout.Find(floor.room);
            if (floor.level == r.Level) return (r.X1 - r.X0) * (r.Z1 - r.Z0);
            float area = 0f;
            foreach (Slab s in MansionLayout.Slabs)
                if (s.Room == floor.room && LevelOf(s.TopY) == floor.level) area += (s.X1 - s.X0) * (s.Z1 - s.Z0);
            return area;
        }

        private static void CheckLoops(List<string> errors)
        {
            var edges = new List<((string, int) a, (string, int) b, Door door)>();
            foreach (Door d in MansionLayout.Doors) edges.Add(((d.A, d.Level), (d.B, d.Level), d));
            foreach (Stair s in MansionLayout.Stairs)
                edges.Add(((s.Room, LevelOf(Math.Min(s.YFrom, s.YTo))), (s.Room, LevelOf(Math.Max(s.YFrom, s.YTo))), null));

            List<(string room, int level)> floors = Floors();
            foreach (var floor in floors)
            {
                int ways = edges.FindAll(e => e.a == floor || e.b == floor).Count;
                if (ways < 2 && Area(floor) > ClosetArea) errors.Add($"{floor.room} level {floor.level} is a dead end");
            }

            // With one door removed (null = none) at most one room may drop off the walk from the hall.
            var removals = new List<Door> { null };
            removals.AddRange(MansionLayout.Doors);
            foreach (Door door in removals)
            {
                var reached = new HashSet<(string, int)> { ("Hall", 0) };
                for (bool grew = true; grew;)
                {
                    grew = false;
                    foreach (var e in edges)
                        if ((door == null || e.door != door) && reached.Contains(e.a) != reached.Contains(e.b))
                        {
                            reached.Add(e.a);
                            reached.Add(e.b);
                            grew = true;
                        }
                }

                var cut = new HashSet<string>();
                foreach (var floor in floors)
                    if (!reached.Contains(floor)) cut.Add(floor.room);
                if (cut.Count > (door == null ? 0 : 1))
                    errors.Add((door == null ? "Unreachable: " : $"Without door {door.A}-{door.B} at {door.At} these are cut off: ")
                        + string.Join(", ", cut));
            }
        }

        /// <summary>A player sized circle must get from any door or stair end of a floor to all the others.</summary>
        private static void CheckWalking(List<string> errors)
        {
            const float margin = MansionLayout.WallHalf + PlayerRadius;
            foreach (var (name, level) in Floors())
            {
                Room room = MansionLayout.Find(name);
                float y = level * MansionLayout.LevelHeight;
                List<Box3> blocked = Blocked(room, level);
                int nx = (int)((room.X1 - room.X0) / Cell), nz = (int)((room.Z1 - room.Z0) / Cell);

                bool Free(int i, int j)
                {
                    float x = room.X0 + (i + 0.5f) * Cell, z = room.Z0 + (j + 0.5f) * Cell;
                    if (x < room.X0 + margin || x > room.X1 - margin || z < room.Z0 + margin || z > room.Z1 - margin) return false;
                    if (level != room.Level && !OnSlab(name, x, z, y)) return false;
                    foreach (Box3 b in blocked)
                    {
                        float dx = Math.Max(0f, Math.Max(b.X0 - x, x - b.X1)), dz = Math.Max(0f, Math.Max(b.Z0 - z, z - b.Z1));
                        if (dx * dx + dz * dz < PlayerRadius * PlayerRadius) return false;
                    }

                    return true;
                }

                var targets = new List<(string what, float x, float z)>();
                foreach (Door d in MansionLayout.Doors)
                {
                    if (d.Level != level || (d.A != name && d.B != name)) continue;
                    MansionLayout.SharedEdge(MansionLayout.Find(d.A), MansionLayout.Find(d.B), out bool alongX, out float line, out _, out _);
                    float inward = alongX ? Math.Sign((room.Z0 + room.Z1) / 2 - line) : Math.Sign((room.X0 + room.X1) / 2 - line);
                    float depth = line + inward * (margin + 0.1f);
                    targets.Add(($"door {d.A}-{d.B}", alongX ? d.At : depth, alongX ? depth : d.At));
                }

                foreach (Stair s in MansionLayout.Stairs)
                {
                    if (s.Room != name) continue;
                    float dir = Math.Sign(s.ZTo - s.ZFrom);
                    if (LevelOf(s.YFrom) == level) targets.Add(("stair start", s.X, s.ZFrom - dir * Step));
                    if (LevelOf(s.YTo) == level) targets.Add(("stair end", s.X, s.ZTo + dir * Step));
                }

                if (targets.Count == 0) continue;
                var seen = new bool[nx, nz];
                var open = new Stack<(int, int)>();

                void Visit(int i, int j)
                {
                    if (i < 0 || j < 0 || i >= nx || j >= nz || seen[i, j] || !Free(i, j)) return;
                    seen[i, j] = true;
                    open.Push((i, j));
                }

                Visit((int)((targets[0].x - room.X0) / Cell), (int)((targets[0].z - room.Z0) / Cell));
                while (open.Count > 0)
                {
                    var (i, j) = open.Pop();
                    Visit(i + 1, j);
                    Visit(i - 1, j);
                    Visit(i, j + 1);
                    Visit(i, j - 1);
                }

                bool Reached(float x, float z, float reach)
                {
                    for (int i = 0; i < nx; i++)
                    for (int j = 0; j < nz; j++)
                    {
                        if (!seen[i, j]) continue;
                        float dx = room.X0 + (i + 0.5f) * Cell - x, dz = room.Z0 + (j + 0.5f) * Cell - z;
                        if (dx * dx + dz * dz <= reach * reach) return true;
                    }

                    return false;
                }

                foreach (var t in targets)
                    if (!Reached(t.x, t.z, Cell)) errors.Add($"{name} level {level}: no walk to the {t.what} at ({t.x:0.#}, {t.z:0.#})");
                if (level != room.Level) continue;
                foreach (Marker m in MansionProps.Markers)
                    if (m.Room == name && !Reached(m.X, m.Z, IsNpcMarker(m) ? Cell : UseReach))
                        errors.Add($"Marker {m.Name} cannot be reached");
            }
        }

        /// <summary>What stops a player on this floor: furniture, heavy props, flights and solid landings.</summary>
        private static List<Box3> Blocked(Room room, int level)
        {
            float y = level * MansionLayout.LevelHeight, head = y + 1.8f;
            var boxes = new List<Box3>();
            void Add(Box3 b)
            {
                if (b.Y1 > y + 0.05f && b.Y0 < head) boxes.Add(b);
            }

            foreach (Piece p in MansionFurniture.Pieces)
                if (p.Room == room.Name && p.Kind != PieceKind.Decor) Add(MansionGeometry.BoxOf(p));
            foreach (Prop p in MansionProps.Props)
                if (p.Room == room.Name && p.Kind.Heavy) Add(MansionGeometry.BoxOf(p));
            foreach (Stair s in MansionLayout.Stairs)
                if (s.Room == room.Name)
                    Add(new Box3(s.X - s.Width / 2, Math.Min(s.YFrom, s.YTo), Math.Min(s.ZFrom, s.ZTo),
                        s.X + s.Width / 2, Math.Max(s.YFrom, s.YTo), Math.Max(s.ZFrom, s.ZTo)));
            foreach (Slab s in MansionLayout.Slabs)
                if (s.Room == room.Name && s.TopY > y + 0.05f) Add(new Box3(s.X0, s.TopY - s.Thickness, s.Z0, s.X1, s.TopY, s.Z1));
            return boxes;
        }

        private static bool OnSlab(string room, float x, float z, float topY)
        {
            foreach (Slab s in MansionLayout.Slabs)
                if (s.Room == room && Math.Abs(s.TopY - topY) < 0.01f && x >= s.X0 && x <= s.X1 && z >= s.Z0 && z <= s.Z1)
                    return true;
            return false;
        }

        /// <summary>Every slab edge above a drop needs a railing; a flight without rails needs walls on both sides.</summary>
        private static void CheckEdges(List<string> errors)
        {
            const float beyond = 0.15f, spacing = 0.25f;
            foreach (Stair s in MansionLayout.Stairs)
            {
                Room r = MansionLayout.Find(s.Room);
                if (!s.Railed && r.X1 - r.X0 - 2 * MansionLayout.WallHalf - s.Width > 0.3f)
                    errors.Add($"Stair in {s.Room} has open sides but no rails");
            }

            var rails = new List<(float[] line, int level)>();
            foreach (float[] r in MansionLayout.Rails) rails.Add((r, 1));
            foreach (float[] r in MansionLayout.LandingRails) rails.Add((r, (int)r[4]));

            foreach (Slab s in MansionLayout.Slabs)
            {
                Room room = MansionLayout.Find(s.Room);
                int level = LevelOf(s.TopY);
                if (level == room.Level) continue;

                // (x, z) is just beyond the edge, (ex, ez) on it.
                bool Safe(float x, float z, float ex, float ez)
                {
                    const float t = MansionLayout.WallHalf;
                    if (x <= room.X0 + t || x >= room.X1 - t || z <= room.Z0 + t || z >= room.Z1 - t) return true;
                    if (OnSlab(s.Room, x, z, s.TopY)) return true;
                    foreach (Stair st in MansionLayout.Stairs)
                    {
                        if (st.Room != s.Room || Math.Abs(x - st.X) > st.Width / 2 + 0.11f) continue;
                        float end = Math.Abs(st.YTo - s.TopY) < 0.01f ? st.ZTo : Math.Abs(st.YFrom - s.TopY) < 0.01f ? st.ZFrom : float.NaN;
                        if (Math.Abs(z - end) <= beyond + 0.01f) return true;
                    }

                    return rails.Exists(r => r.level == level
                        && ex >= Math.Min(r.line[0], r.line[2]) - 0.11f && ex <= Math.Max(r.line[0], r.line[2]) + 0.11f
                        && ez >= Math.Min(r.line[1], r.line[3]) - 0.11f && ez <= Math.Max(r.line[1], r.line[3]) + 0.11f);
                }

                bool open = false;
                for (float x = s.X0 + 0.12f; x < s.X1 - 0.12f; x += spacing)
                    open |= !Safe(x, s.Z0 - beyond, x, s.Z0) || !Safe(x, s.Z1 + beyond, x, s.Z1);
                for (float z = s.Z0 + 0.12f; z < s.Z1 - 0.12f; z += spacing)
                    open |= !Safe(s.X0 - beyond, z, s.X0, z) || !Safe(s.X1 + beyond, z, s.X1, z);
                if (open) errors.Add($"Slab in {s.Room} at ({s.X0:0.#}, {s.Z0:0.#}) has an edge without a railing");
            }
        }
    }
}
