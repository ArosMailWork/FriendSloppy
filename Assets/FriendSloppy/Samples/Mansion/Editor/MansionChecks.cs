// Sanity checks on the mansion data (no scene needed). Returns one line per problem; empty = fine.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace FriendSloppy.Samples.Mansion.Editor
{
    public static class MansionChecks
    {
        private const float MinDoorWidth = 1.4f, MinCorridor = 2f, MaxSlope = 40f;
        private static readonly float MinDoorHeight = 2.3f;
        private const float DoorApproach = 1f; // free floor needed on both sides of a doorway
        private const float MinRoomLight = 0.18f; // average estimated lamp light on a room's floor (the hall has 0.36)
        private const float MinSpotLight = 0.03f; // darkest floor sample: corners and the ends of long corridors

        public static List<string> Run()
        {
            var errors = new List<string>();
            CheckRooms(errors);
            CheckDoors(errors);
            CheckStairs(errors);
            CheckContents(errors);
            CheckCounts(errors);
            CheckDecor(errors);
            CheckLightLayers(errors);
            CheckBrightness(errors);
            MansionRouteChecks.Run(errors);
            return errors;
        }

        private static void CheckRooms(List<string> errors)
        {
            Room[] rooms = MansionLayout.Rooms;
            for (int i = 0; i < rooms.Length; i++)
            {
                if (Math.Min(rooms[i].X1 - rooms[i].X0, rooms[i].Z1 - rooms[i].Z0) - 2 * MansionLayout.WallHalf < MinCorridor)
                    errors.Add(rooms[i].Name + " is narrower than " + MinCorridor);
                for (int j = i + 1; j < rooms.Length; j++)
                    if (Shell(rooms[i]).Overlaps(Shell(rooms[j])))
                        errors.Add($"{rooms[i].Name} overlaps {rooms[j].Name}");
            }

            var reached = new HashSet<string> { "Hall" };
            for (bool grew = true; grew;)
            {
                grew = false;
                foreach (Door d in MansionLayout.Doors)
                    if (reached.Contains(d.A) != reached.Contains(d.B))
                    {
                        reached.Add(d.A);
                        reached.Add(d.B);
                        grew = true;
                    }
            }

            foreach (Room r in rooms)
                if (!reached.Contains(r.Name)) errors.Add(r.Name + " is not reachable from the hall");
        }

        private static void CheckLightLayers(List<string> errors)
        {
            uint used = 0;
            int[] colours = MansionGeometry.LampColours(MansionLighting.Lamps);
            foreach (uint mask in MansionGeometry.LampMasks(MansionLighting.Lamps)) used |= mask;
            foreach (int colour in colours)
                if (colour >= MansionGeometry.LampLayerBits)
                {
                    errors.Add("Not enough light layers: shorten lamp ranges, some walls would let light through");
                    break;
                }

            if ((used & ~RenderingLayerMask.GetDefinedRenderingLayersCombinedMaskValue()) != 0)
                errors.Add("Lamps use rendering layers without a name: add them in Project Settings > Tags and Layers");
        }

        private static void CheckBrightness(List<string> errors)
        {
            foreach (Room room in MansionLayout.Rooms)
            {
                MansionGeometry.FloorLight(room, MansionLighting.Lamps, out float average, out float darkest);
                if (average < MinRoomLight || darkest < MinSpotLight)
                    errors.Add($"{room.Name} is too dark (average {average:0.000}, darkest spot {darkest:0.000}): see MansionLighting");
            }
        }

        private static Box3 Shell(Room r) => new Box3(r.X0, r.BaseY, r.Z0, r.X1, r.TopY, r.Z1);

        private static void CheckDoors(List<string> errors)
        {
            if (MansionLayout.DoorHeight < MinDoorHeight) errors.Add("Doors are too low");
            foreach (Door d in MansionLayout.Doors)
            {
                string name = $"Door {d.A}-{d.B} at {d.At}";
                Room a = MansionLayout.Find(d.A), b = MansionLayout.Find(d.B);
                if (!MansionLayout.SharedEdge(a, b, out bool alongX, out float line, out float from, out float to))
                {
                    errors.Add(name + ": rooms share no wall");
                    continue;
                }

                if (d.Width < MinDoorWidth) errors.Add(name + ": too narrow");
                if (d.At - d.Width / 2 < from + MansionLayout.WallHalf || d.At + d.Width / 2 > to - MansionLayout.WallHalf)
                    errors.Add(name + ": outside the shared wall");
                float sill = d.Level * MansionLayout.LevelHeight;
                foreach (Room r in new[] { a, b })
                    if (sill < r.BaseY || sill + MansionLayout.DoorHeight > r.TopY) errors.Add(name + ": wrong level for " + r.Name);

                Box3 zone = alongX
                    ? new Box3(d.At - d.Width / 2, sill + 0.05f, line - DoorApproach, d.At + d.Width / 2, sill + 2f, line + DoorApproach)
                    : new Box3(line - DoorApproach, sill + 0.05f, d.At - d.Width / 2, line + DoorApproach, sill + 2f, d.At + d.Width / 2);
                foreach (Stair st in MansionLayout.Stairs)
                    if ((st.Room == d.A || st.Room == d.B) && zone.Overlaps(Flight(st))) errors.Add($"{name}: blocked by a stair");
                foreach (Piece p in MansionFurniture.Pieces)
                    if (zone.Overlaps(MansionGeometry.BoxOf(p))) errors.Add($"{name}: blocked by {p.Name} in {p.Room}");
                foreach (Prop p in MansionProps.Props)
                    if (zone.Overlaps(MansionGeometry.BoxOf(p))) errors.Add($"{name}: blocked by prop {p.Name}");
            }
        }

        private static void CheckStairs(List<string> errors)
        {
            foreach (Stair s in MansionLayout.Stairs)
            {
                double slope = Math.Atan(Math.Abs(s.YTo - s.YFrom) / Math.Abs(s.ZTo - s.ZFrom)) * 180 / Math.PI;
                if (slope > MaxSlope) errors.Add($"Stair in {s.Room} is too steep ({slope:0} deg)");
                if (s.Width < MinCorridor - 0.001f) errors.Add($"Stair in {s.Room} is too narrow");
                foreach (Piece p in MansionFurniture.Pieces)
                    if (Flight(s).Overlaps(MansionGeometry.BoxOf(p))) errors.Add($"Stair in {s.Room} runs through {p.Name}");
            }
        }

        private static Box3 Flight(Stair s) => new Box3(s.X - s.Width / 2, Math.Min(s.YFrom, s.YTo), Math.Min(s.ZFrom, s.ZTo),
            s.X + s.Width / 2, Math.Max(s.YFrom, s.YTo), Math.Max(s.ZFrom, s.ZTo));

        private static void CheckContents(List<string> errors)
        {
            var solids = new List<Box3>();
            foreach (Piece p in MansionFurniture.Pieces) solids.Add(MansionGeometry.BoxOf(p));
            foreach (Stair s in MansionLayout.Stairs) solids.Add(Flight(s));

            var taken = new List<(string name, Box3 box)>();
            foreach (Prop p in MansionProps.Props)
            {
                Box3 box = MansionGeometry.BoxOf(p);
                if (!Inside(p.Room, box)) errors.Add($"Prop {p.Name} is not inside {p.Room}");
                if (solids.Exists(s => s.Overlaps(box))) errors.Add($"Prop {p.Name} is inside furniture or stairs");
                foreach (var other in taken)
                    if (other.box.Overlaps(box)) errors.Add($"Prop {p.Name} overlaps {other.name}");
                taken.Add((p.Name, box));
            }

            foreach (Marker m in MansionProps.Markers)
            {
                float y = MansionGeometry.SurfaceY(m.Room, m.X, m.Z);
                bool circle = m.Name.Contains("Circle"), npc = MansionRouteChecks.IsNpcMarker(m);
                float radius = m.Name == "MagicCircle" ? MansionProps.MagicCircleRadius : circle ? MansionProps.SideCircleRadius
                    : npc ? MansionRouteChecks.PlayerRadius : 0.05f;
                if (circle || npc) y = MansionLayout.Find(m.Room).BaseY;
                var box = new Box3(m.X - radius, y + 0.03f, m.Z - radius, m.X + radius, y + 0.2f, m.Z + radius);
                if (!Inside(m.Room, box)) errors.Add($"Marker {m.Name} is not inside {m.Room}");
                if (solids.Exists(s => s.Overlaps(box))) errors.Add($"Marker {m.Name} is not free (furniture or stairs)");
                foreach (var other in taken)
                    if (other.box.Overlaps(box)) errors.Add($"Marker {m.Name} is covered by prop {other.name}");
            }

            foreach (float[] s in MansionLayout.Spawns)
            {
                var box = new Box3(s[0] - 0.4f, 0.05f, s[1] - 0.4f, s[0] + 0.4f, 1.8f, s[1] + 0.4f);
                if (!Inside("Hall", box) || solids.Exists(o => o.Overlaps(box)) || taken.Exists(o => o.box.Overlaps(box)))
                    errors.Add($"Spawn ({s[0]}, {s[1]}) is not free");
            }
        }

        /// <summary>Decor has no colliders, but it must stay in its room and not hide doorways, props or markers.</summary>
        private static void CheckDecor(List<string> errors)
        {
            const float flat = 0.05f; // planks and rugs lie this low; things may stand on them
            foreach (DecorPart part in MansionDecor.Parts())
            {
                Box3 box = part.Bounds;
                string name = $"Decor {part.Color} at ({box.X0:0.##}, {box.Y0:0.##}, {box.Z0:0.##}) in {part.Room}";
                if (!Inside(part.Room, box)) errors.Add(name + " leaves the room");

                foreach (Door d in MansionLayout.Doors)
                {
                    if (d.A != part.Room && d.B != part.Room) continue;
                    MansionLayout.SharedEdge(MansionLayout.Find(d.A), MansionLayout.Find(d.B), out bool alongX, out float line, out _, out _);
                    float sill = d.Level * MansionLayout.LevelHeight, top = sill + MansionLayout.DoorHeight;
                    Box3 zone = alongX
                        ? new Box3(d.At - d.Width / 2, sill + flat, line - DoorApproach, d.At + d.Width / 2, top, line + DoorApproach)
                        : new Box3(line - DoorApproach, sill + flat, d.At - d.Width / 2, line + DoorApproach, top, d.At + d.Width / 2);
                    if (zone.Overlaps(box)) errors.Add($"{name} covers the door {d.A}-{d.B} at {d.At}");
                }

                foreach (Marker m in MansionProps.Markers)
                {
                    bool main = m.Name == "MagicCircle";
                    float radius = main ? MansionProps.MagicCircleRadius
                        : m.Name.Contains("Circle") ? MansionProps.SideCircleRadius : 0.05f;
                    float y = m.Name.Contains("Circle") ? MansionLayout.Find(m.Room).BaseY : MansionGeometry.SurfaceY(m.Room, m.X, m.Z);
                    // Nothing at all may lie on the main circle; elsewhere flat floor decor is fine.
                    var zone = new Box3(m.X - radius, main ? y - 0.01f : y + flat, m.Z - radius, m.X + radius, y + 0.5f, m.Z + radius);
                    if (zone.Overlaps(box)) errors.Add($"{name} covers the marker {m.Name}");
                }

                if (box.Y1 <= MansionLayout.Find(part.Room).BaseY + flat) continue;
                foreach (Prop p in MansionProps.Props)
                    if (MansionGeometry.BoxOf(p).Overlaps(box)) errors.Add($"{name} intersects prop {p.Name}");
            }
        }

        private static bool Inside(string roomName, Box3 box)
        {
            Room r = MansionLayout.Find(roomName);
            const float t = MansionLayout.WallHalf - 0.001f;
            return box.X0 >= r.X0 + t && box.X1 <= r.X1 - t && box.Z0 >= r.Z0 + t && box.Z1 <= r.Z1 - t && box.Y0 >= r.BaseY - 0.001f && box.Y1 <= r.TopY;
        }

        private static void CheckCounts(List<string> errors)
        {
            int heavy = 0;
            var names = new HashSet<string>();
            foreach (Prop p in MansionProps.Props)
            {
                if (p.Kind.Heavy) heavy++;
                if (!names.Add(p.Name)) errors.Add("Duplicate prop name " + p.Name);
            }

            if (MansionProps.Props.Length < 60 || MansionProps.Props.Length > 75 || heavy < 12) errors.Add($"Prop counts: {MansionProps.Props.Length} total, {heavy} heavy");
            if (MansionLayout.Spawns.Length < 8) errors.Add("Fewer than 8 spawn points");
            if (MansionLighting.Lamps.Length > 56) errors.Add("More than 56 lamps");
            foreach (Room r in MansionLayout.Rooms)
                if (!System.Array.Exists(MansionLighting.Lamps, l => l.Room == r.Name)) errors.Add(r.Name + " has no lamp");

            int up = 0, down = 0;
            foreach (Stair s in MansionLayout.Stairs)
            {
                if (Math.Min(s.YFrom, s.YTo) == 0f && Math.Max(s.YFrom, s.YTo) > 0f) up++;
                if (Math.Min(s.YFrom, s.YTo) < 0f) down++;
            }

            if (up < 5 || down < 2) errors.Add($"Stairs: {up} to the upper floor, {down} to the cellar");
            var minimums = new[] { ("SideCircle_", 6), ("Chalk_", 5), ("Candle_", 14), ("NpcSpawn_", 8), ("HunterSpawn_", 1), ("Patrol_", 16), ("Bat_", 3) };
            foreach (var (prefix, min) in minimums)
            {
                int count = System.Array.FindAll(MansionProps.Markers, m => m.Name.StartsWith(prefix)).Length;
                if (count < min) errors.Add($"Only {count} {prefix} markers");
            }

            var rooms = new HashSet<string>();
            foreach (Marker m in MansionProps.Markers)
                if (m.Name.StartsWith("SideCircle") && (m.Room == "Cellar" || !rooms.Add(m.Room))) errors.Add(m.Name + " needs its own non-cellar room");
            int shadows = 0;
            foreach (Lamp l in MansionLighting.Lamps)
                if (l.Shadows) shadows++;
            if (shadows > 4) errors.Add("More than 4 shadow lights");
        }
    }
}
