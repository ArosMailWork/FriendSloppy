// Interior decor as plain data: Parts() expands the rows into boxes and turned shapes (no colliders, no UnityEngine).
// Decorate another room: add it to Panelled (floor, panelling, frames, beams) and add WallItem / Rug / Chandelier rows.
using System;
using System.Collections.Generic;
using System.Linq;

namespace FriendSloppy.Samples.Mansion.Editor
{
    /// <summary>One visual piece. Profile null = box, else a solid of revolution filling the box.</summary>
    public sealed class DecorPart
    {
        public string Room, Color;
        public Box3 Box;
        public float Rise;      // box only: how much higher its far (+z) end is, for stair handrails
        public float[] Profile; // pairs of (radius 0..1, height 0..1), bottom to top
        public int Sides;
        public bool NoShadow;   // thin parts and light fixtures: lit, but they cast no lamp shadow

        public Box3 Bounds => new Box3(Box.X0, Box.Y0, Box.Z0, Box.X1, Box.Y1 + Rise, Box.Z1);
    }

    public enum WallSide { North, South, East, West }

    public enum WallKind
    {
        Window,   // fake moonlit window with curtains; lift = underside of the glass
        Painting, // framed colour shapes; lift = underside of the frame
        Sconce,   // wall candle; lift = middle of the back plate. Its light is a row in MansionLighting
        Frame,    // wooden frame around something that is not a Door row; lift = its underside
    }

    public sealed class WallItem
    {
        public readonly string Room;
        public readonly WallKind Kind;
        public readonly WallSide Side;
        public readonly float At, Lift, W, H; // At = world x (north/south walls) or z (east/west walls)
        public readonly int Style;            // paintings: which palette

        public WallItem(string room, WallKind kind, WallSide side, float at, float lift, float w = 0f, float h = 0f, int style = 0)
        {
            Room = room; Kind = kind; Side = side; At = at; Lift = lift; W = w; H = h; Style = style;
        }
    }

    public sealed class FloorItem
    {
        public readonly string Room;
        public readonly float X, Z, Size; // rug: radius; chandelier: height of its lowest point above the room floor

        public FloorItem(string room, float x, float z, float size)
        {
            Room = room; X = x; Z = z; Size = size;
        }
    }

    public static class MansionDecor
    {
        // Rooms that get planks, wainscot, skirting, door frames, ceiling beams and turned stair rails.
        public static readonly string[] Panelled = { "Hall" };

        public static readonly FloorItem[] Rugs = { new FloorItem("Hall", 0f, 7.6f, 2.4f) };

        public static readonly FloorItem[] Chandeliers = { new FloorItem("Hall", 0f, 6f, 4.75f) };

        private const WallKind Window = WallKind.Window, Painting = WallKind.Painting, Sconce = WallKind.Sconce;
        private const WallSide North = WallSide.North, South = WallSide.South, East = WallSide.East, West = WallSide.West;

        public static readonly WallItem[] WallItems =
        {
            //            room    kind      wall   at     lift  width height
            new WallItem("Hall", WallKind.Frame, South, 0f, 0f, 2.2f, 2.7f), // front door

            new WallItem("Hall", Window, South, -4f, 1.3f, 1.2f, 1.55f),
            new WallItem("Hall", Window, South, 4f, 1.3f, 1.2f, 1.55f),
            new WallItem("Hall", Window, South, -4f, 4.65f, 1.2f, 1.65f),
            new WallItem("Hall", Window, South, 0f, 4.65f, 1.2f, 1.65f),
            new WallItem("Hall", Window, South, 4f, 4.65f, 1.2f, 1.65f),
            new WallItem("Hall", Window, West, 6f, 4.65f, 1.2f, 1.65f),
            new WallItem("Hall", Window, East, 6f, 4.65f, 1.2f, 1.65f),

            new WallItem("Hall", Painting, South, -2.1f, 1.45f, 0.8f, 1f, 0),
            new WallItem("Hall", Painting, South, 2.1f, 1.45f, 0.8f, 1f, 1),
            new WallItem("Hall", Painting, West, 2.4f, 1.45f, 1f, 0.9f, 2),
            new WallItem("Hall", Painting, East, 2.4f, 1.45f, 1f, 0.9f, 0),
            new WallItem("Hall", Painting, West, 10f, 1.45f, 1.1f, 1f, 1),
            new WallItem("Hall", Painting, East, 10f, 1.45f, 1.1f, 1f, 2),
            new WallItem("Hall", Painting, North, -3f, 1.45f, 1.1f, 0.95f, 2),
            new WallItem("Hall", Painting, North, 3f, 1.45f, 1.1f, 0.95f, 1),
            new WallItem("Hall", Painting, North, -3f, 4.6f, 1.2f, 1.1f, 0),
            new WallItem("Hall", Painting, North, 3f, 4.6f, 1.2f, 1.1f, 2),

            new WallItem("Hall", Sconce, West, 4.4f, 2.1f),
            new WallItem("Hall", Sconce, West, 7.6f, 2.1f),
            new WallItem("Hall", Sconce, East, 4.4f, 2.1f),
            new WallItem("Hall", Sconce, East, 7.6f, 2.1f),
            new WallItem("Hall", Sconce, West, 4.4f, 5.2f),
            new WallItem("Hall", Sconce, West, 7.6f, 5.2f),
            new WallItem("Hall", Sconce, East, 4.4f, 5.2f),
            new WallItem("Hall", Sconce, East, 7.6f, 5.2f),
            new WallItem("Hall", Sconce, North, -2f, 2.1f),
            new WallItem("Hall", Sconce, North, 2f, 2.1f),
            new WallItem("Hall", Sconce, North, -1.5f, 5.2f),
            new WallItem("Hall", Sconce, North, 1.5f, 5.2f),
            new WallItem("Hall", Sconce, South, -2f, 5.2f),
            new WallItem("Hall", Sconce, South, 2f, 5.2f),
        };

        private const string DarkWood = "#3B2418", MidWood = "#4E2F1E", LightWood = "#6E4527", Beam = "#33200F";
        private const string Gold = "#B8862E", Wax = "#EDE3C8", Flame = "#FFB347", Glass = "#6F8FC4";
        private const string Red = "#8E1F2C", DeepRed = "#661420", RugRed = "#5C1F28", Navy = "#27314F", Cream = "#D8C9A3";

        private static readonly string[] PlankColors = { "#5A4231", "#533B2B", "#614734" };

        private static readonly string[][] Palettes = // canvas, then three shapes
        {
            new[] { "#27314F", "#D8C9A3", "#B8862E", "#8E1F2C" },
            new[] { "#C9B48A", "#2F5D46", "#8E1F2C", "#27314F" },
            new[] { "#4A2F45", "#C7785A", "#D8C9A3", "#2F5D46" },
        };

        private const float WainscotHeight = 1.1f, SkirtingHeight = 0.14f, FrameWidth = 0.12f, PanelWidth = 0.9f;
        private const float BeamCell = 2.4f, BeamWidth = 0.22f, BeamDepth = 0.18f;
        private const float StairRise = 0.25f; // same as MansionSceneBuilder.StepRise
        private const float HandrailHeight = 0.9f, BalusterGap = 0.36f;

        private static readonly float[] Disc = { 0, 0, 1, 0, 1, 1, 0, 1 };
        private static readonly float[] Ring = { .88f, 0, 1, 0, 1, 1, .88f, 1, .88f, 0 };
        private static readonly float[] Diamond = { 0, 0, 1, .5f, 0, 1 };
        private static readonly float[] Baluster =
            { 0, 0, 1, 0, 1, .1f, .45f, .14f, .9f, .3f, .35f, .62f, .7f, .67f, .35f, .72f, 1, .9f, 1, 1, 0, 1 };

        public static List<DecorPart> Parts()
        {
            var parts = new List<DecorPart>();
            foreach (string name in Panelled)
            {
                Room room = MansionLayout.Find(name);
                Planks(parts, room, room.X0, room.Z0, room.X1, room.Z1, room.BaseY);
                foreach (Slab s in MansionLayout.Slabs.Where(s => s.Room == name)) // gallery floors
                    Planks(parts, room, s.X0, s.Z0, s.X1, s.Z1, s.TopY);
                Panelling(parts, room);
                DoorFrames(parts, room);
                Beams(parts, room);
                CastNoShadow(parts, () => { StairRails(parts, room); GalleryRails(parts, room); });
            }

            foreach (WallItem item in WallItems)
            {
                Room room = MansionLayout.Find(item.Room);
                if (item.Kind == WallKind.Window) BuildWindow(parts, room, item);
                else if (item.Kind == WallKind.Painting) BuildPainting(parts, room, item);
                else if (item.Kind == WallKind.Sconce) CastNoShadow(parts, () => BuildSconce(parts, room, item));
                else Frame(parts, room, item.Side, item.At, item.W, room.BaseY + item.Lift, item.H);
            }

            foreach (FloorItem rug in Rugs) BuildRug(parts, MansionLayout.Find(rug.Room), rug);
            foreach (FloorItem c in Chandeliers)
                CastNoShadow(parts, () => BuildChandelier(parts, MansionLayout.Find(c.Room), c));
            return parts;
        }

        /// <summary>Balusters are thinner than a shadow texel (blotches on the steps) and a lamp's own fixture blocks it.</summary>
        private static void CastNoShadow(List<DecorPart> parts, Action build)
        {
            int from = parts.Count;
            build();
            for (int i = from; i < parts.Count; i++) parts[i].NoShadow = true;
        }

        // ---- floor, walls, ceiling ----

        /// <summary>Lays planks on one floor rectangle of the room, kept clear of the walls.</summary>
        private static void Planks(List<DecorPart> parts, Room r, float x0, float z0, float x1, float z1, float y)
        {
            const float width = 0.35f, length = 2.4f, gap = 0.008f, t = MansionLayout.WallHalf;
            x0 = Math.Max(x0, r.X0 + t);
            x1 = Math.Min(x1, r.X1 - t);
            z0 = Math.Max(z0, r.Z0 + t);
            z1 = Math.Min(z1, r.Z1 - t);
            int columns = (int)Math.Round((x1 - x0) / width);
            float step = (x1 - x0) / columns;
            for (int c = 0; c < columns; c++)
            {
                float x = x0 + step * c;
                float z = z0 - (c * 7 % 5) * 0.45f; // staggered joints
                for (int k = 0; z < z1; k++, z += length)
                {
                    float from = Math.Max(z, z0), to = Math.Min(z + length - gap, z1);
                    if (to - from < 0.05f) continue;
                    Add(parts, r, PlankColors[(c * 5 + k * 3) % PlankColors.Length],
                        new Box3(x, y, from, x + step - gap, y + 0.006f, to));
                }
            }
        }

        /// <summary>Skirting, wainscot with raised panels and a chair rail on every wall and level.</summary>
        private static void Panelling(List<DecorPart> parts, Room r)
        {
            for (int level = 0; level < r.Levels; level++)
            foreach (WallSide side in new[] { North, South, East, West })
            {
                float y = r.BaseY + level * MansionLayout.LevelHeight;
                foreach (float[] span in FreeSpans(r, side, r.Level + level, y))
                {
                    float u0 = span[0], u1 = span[1];
                    float low = y + SkirtingHeight, high = y + WainscotHeight - 0.08f;
                    Add(parts, r, DarkWood, OnWall(r, side, u0, u1, y, low, 0f, 0.06f));
                    Add(parts, r, DarkWood, OnWall(r, side, u0, u1, low, high, 0f, 0.03f));
                    Add(parts, r, LightWood, OnWall(r, side, u0, u1, high, y + WainscotHeight, 0f, 0.08f));
                    if (u1 - u0 < 0.35f) continue;

                    const float stile = 0.08f, inset = 0.09f;
                    int count = Math.Max(1, (int)Math.Round((u1 - u0) / PanelWidth));
                    float panel = (u1 - u0 - stile) / count;
                    for (int i = 0; i <= count; i++)
                        Add(parts, r, DarkWood, OnWall(r, side, u0 + panel * i, u0 + panel * i + stile, low, high, 0f, 0.05f));
                    for (int i = 0; i < count; i++)
                        Add(parts, r, MidWood, OnWall(r, side, u0 + panel * i + stile + inset, u0 + panel * (i + 1) - inset,
                            low + inset, high - inset, 0f, 0.045f));
                }
            }
        }

        /// <summary>Wall stretches left after cutting out doors and the furniture standing against the wall.</summary>
        private static List<float[]> FreeSpans(Room r, WallSide side, int level, float y)
        {
            const float t = MansionLayout.WallHalf, corner = 0.09f;
            bool alongX = side == North || side == South;
            // East and west stop short of the corners, so the two walls do not overlap there.
            var spans = new List<float[]>
            {
                alongX ? new[] { r.X0 + t, r.X1 - t } : new[] { r.Z0 + t + corner, r.Z1 - t - corner },
            };

            Box3 zone = OnWall(r, side, spans[0][0], spans[0][1], y, y + WainscotHeight, 0f, corner);

            foreach (Door d in MansionLayout.Doors)
                if (d.Level == level && OnSide(r, side, d))
                    Cut(spans, d.At - d.Width / 2 - FrameWidth, d.At + d.Width / 2 + FrameWidth);

            foreach (Piece p in MansionFurniture.Pieces)
            {
                Box3 box = MansionGeometry.BoxOf(p);
                if (p.Room == r.Name && box.Overlaps(zone))
                    Cut(spans, (alongX ? box.X0 : box.Z0) - FrameWidth, (alongX ? box.X1 : box.Z1) + FrameWidth);
            }

            return spans;
        }

        private static void Cut(List<float[]> spans, float from, float to)
        {
            for (int i = spans.Count - 1; i >= 0; i--)
            {
                float a = spans[i][0], b = spans[i][1];
                if (to <= a || from >= b) continue;
                spans.RemoveAt(i);
                if (from - a > 0.01f) spans.Add(new[] { a, from });
                if (b - to > 0.01f) spans.Add(new[] { to, b });
            }
        }

        private static bool OnSide(Room r, WallSide side, Door d)
        {
            if (d.A != r.Name && d.B != r.Name) return false;
            if (!MansionLayout.SharedEdge(MansionLayout.Find(d.A), MansionLayout.Find(d.B), out bool alongX, out float line, out _, out _))
                return false;
            float wall = side == North ? r.Z1 : side == South ? r.Z0 : side == East ? r.X1 : r.X0;
            return alongX == (side == North || side == South) && line == wall;
        }

        private static void DoorFrames(List<DecorPart> parts, Room r)
        {
            foreach (Door d in MansionLayout.Doors)
            foreach (WallSide side in new[] { North, South, East, West })
                if (OnSide(r, side, d))
                    Frame(parts, r, side, d.At, d.Width, d.Level * MansionLayout.LevelHeight, MansionLayout.DoorHeight);
        }

        /// <summary>Two jambs and a lintel just outside an opening of the given width and height.</summary>
        private static void Frame(List<DecorPart> parts, Room r, WallSide side, float at, float width, float y, float height)
        {
            float u0 = at - width / 2, u1 = at + width / 2, top = y + height;
            Add(parts, r, DarkWood, OnWall(r, side, u0 - FrameWidth, u0, y, top, 0f, 0.12f));
            Add(parts, r, DarkWood, OnWall(r, side, u1, u1 + FrameWidth, y, top, 0f, 0.12f));
            Add(parts, r, DarkWood, OnWall(r, side, u0 - FrameWidth, u1 + FrameWidth, top, top + 0.15f, 0f, 0.13f));
            Add(parts, r, LightWood, OnWall(r, side, u0 - FrameWidth - 0.05f, u1 + FrameWidth + 0.05f, top + 0.15f, top + 0.2f, 0f, 0.15f));
        }

        private static void Beams(List<DecorPart> parts, Room r)
        {
            const float t = MansionLayout.WallHalf, half = BeamWidth / 2;
            float x0 = r.X0 + t, x1 = r.X1 - t, z0 = r.Z0 + t, z1 = r.Z1 - t;
            int nx = Math.Max(1, (int)Math.Round((x1 - x0) / BeamCell)), nz = Math.Max(1, (int)Math.Round((z1 - z0) / BeamCell));
            for (int i = 0; i <= nx; i++)
            {
                float x = x0 + half + (x1 - x0 - BeamWidth) * i / nx;
                Add(parts, r, Beam, new Box3(x - half, r.TopY - BeamDepth, z0, x + half, r.TopY, z1));
            }

            for (int i = 0; i <= nz; i++)
            {
                // A little shallower than the other direction, so the crossings do not flicker.
                float z = z0 + half + (z1 - z0 - BeamWidth) * i / nz;
                Add(parts, r, Beam, new Box3(x0, r.TopY - BeamDepth + 0.03f, z - half, x1, r.TopY, z + half));
            }
        }

        // ---- rails ----

        /// <summary>Balusters and a sloped handrail on both sides of every flight that climbs towards +z.</summary>
        private static void StairRails(List<DecorPart> parts, Room r)
        {
            foreach (Stair s in MansionLayout.Stairs)
            {
                if (s.Room != r.Name || s.YTo <= s.YFrom || s.ZTo <= s.ZFrom) continue;
                int steps = (int)Math.Round((s.YTo - s.YFrom) / StairRise);
                float rise = (s.YTo - s.YFrom) / steps, depth = (s.ZTo - s.ZFrom) / steps, slope = rise / depth;
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = s.X + side * (s.Width / 2 - 0.07f);
                    for (int i = 0; i < steps; i++)
                    for (int k = 0; k < 2; k++)
                    {
                        if (i == 0 && k == 0) continue; // the newel stands there
                        float z = s.ZFrom + depth * (i + 0.25f + 0.5f * k);
                        float bottom = s.YFrom + rise * (i + 0.5f), top = s.YFrom + slope * (z - s.ZFrom) + HandrailHeight;
                        Turned(parts, r, DarkWood, x, bottom, z, 0.1f, top - bottom, Baluster, 6);
                    }

                    Add(parts, r, LightWood, new Box3(x - 0.06f, s.YFrom + HandrailHeight, s.ZFrom,
                        x + 0.06f, s.YFrom + HandrailHeight + 0.08f, s.ZTo)).Rise = s.YTo - s.YFrom;
                    Newel(parts, r, x, s.YFrom, s.ZFrom + 0.08f, 1.15f);
                }
            }
        }

        /// <summary>Replaces the look of the MansionLayout.Rails runs (their colliders are built elsewhere).</summary>
        private static void GalleryRails(List<DecorPart> parts, Room r)
        {
            const float y = MansionLayout.LevelHeight, top = y + MansionLayout.RailHeight;
            var newels = new HashSet<(float, float)>();
            foreach (float[] run in MansionLayout.Rails)
            {
                float x0 = run[0], z0 = run[1], x1 = run[2], z1 = run[3];
                if (x0 < r.X0 || x1 > r.X1 || z0 < r.Z0 || z1 > r.Z1) continue;
                bool alongX = z0 == z1;
                float hx = alongX ? 0f : 0.06f, hz = alongX ? 0.06f : 0f;
                Add(parts, r, LightWood, new Box3(x0 - hx, top - 0.08f, z0 - hz, x1 + hx, top, z1 + hz));
                Add(parts, r, DarkWood, new Box3(x0 - hx, y, z0 - hz, x1 + hx, y + 0.05f, z1 + hz));

                int count = (int)Math.Ceiling((alongX ? x1 - x0 : z1 - z0) / BalusterGap);
                for (int i = 1; i < count; i++)
                    Turned(parts, r, DarkWood, x0 + (x1 - x0) * i / count, y + 0.05f, z0 + (z1 - z0) * i / count,
                        0.11f, MansionLayout.RailHeight - 0.13f, Baluster, 6);

                if (newels.Add((x0, z0))) Newel(parts, r, x0, y, z0, 1.2f);
                if (newels.Add((x1, z1))) Newel(parts, r, x1, y, z1, 1.2f);
            }
        }

        private static void Newel(List<DecorPart> parts, Room r, float x, float y, float z, float height)
        {
            Add(parts, r, DarkWood, Box3.At(x, y, z, 0.14f, height, 0.14f));
            Turned(parts, r, LightWood, x, y + height, z, 0.16f, 0.16f, Diamond, 8);
        }

        // ---- wall items ----

        private static void BuildWindow(List<DecorPart> parts, Room r, WallItem w)
        {
            const float bar = 0.08f, muntin = 0.04f, curtain = 0.36f;
            WallSide side = w.Side;
            float u0 = w.At - w.W / 2, u1 = w.At + w.W / 2, y0 = r.BaseY + w.Lift, y1 = y0 + w.H;

            Add(parts, r, Glass, OnWall(r, side, u0, u1, y0, y1, 0f, 0.015f));
            Add(parts, r, DarkWood, OnWall(r, side, u0 - bar, u0, y0, y1, 0f, 0.07f));
            Add(parts, r, DarkWood, OnWall(r, side, u1, u1 + bar, y0, y1, 0f, 0.07f));
            Add(parts, r, DarkWood, OnWall(r, side, u0 - bar, u1 + bar, y1, y1 + bar, 0f, 0.075f));
            Add(parts, r, DarkWood, OnWall(r, side, u0 - bar - 0.04f, u1 + bar + 0.04f, y0 - bar, y0, 0f, 0.12f)); // sill
            Add(parts, r, DarkWood, OnWall(r, side, w.At - muntin / 2, w.At + muntin / 2, y0, y1, 0f, 0.035f));
            for (int i = 1; i < 4; i++)
            {
                float y = y0 + w.H * i / 4;
                Add(parts, r, DarkWood, OnWall(r, side, u0, u1, y - muntin / 2, y + muntin / 2, 0f, 0.03f));
            }

            // Curtains: four folds each, hanging in front of the window edges.
            float rod = y1 + 0.12f, fold = curtain / 4;
            foreach (float centre in new[] { u0 - bar, u1 + bar })
                for (int i = 0; i < 4; i++)
                {
                    float u = centre - curtain / 2 + fold * i;
                    bool front = i % 2 == 0;
                    Add(parts, r, front ? Red : DeepRed,
                        OnWall(r, side, u, u + fold, y0 - 0.35f, rod, 0.09f, front ? 0.16f : 0.13f));
                }

            Add(parts, r, Gold, OnWall(r, side, u0 - 0.42f, u1 + 0.42f, rod, rod + 0.035f, 0.11f, 0.145f));
            foreach (float u in new[] { u0 - 0.45f, u1 + 0.45f })
            {
                TurnedOnWall(parts, r, side, Gold, u, 0.128f, rod - 0.022f, 0.08f, 0.08f, Diamond, 6);
                Add(parts, r, Gold, OnWall(r, side, u - 0.015f + (u < w.At ? 0.07f : -0.07f), u + 0.015f + (u < w.At ? 0.07f : -0.07f),
                    rod, rod + 0.03f, 0f, 0.11f)); // bracket
            }
        }

        private static void BuildPainting(List<DecorPart> parts, Room r, WallItem p)
        {
            const float bar = 0.08f;
            string[] colors = Palettes[p.Style];
            float u0 = p.At - p.W / 2, u1 = p.At + p.W / 2, y0 = r.BaseY + p.Lift, y1 = y0 + p.H;
            Add(parts, r, Gold, OnWall(r, p.Side, u0, u0 + bar, y0, y1, 0f, 0.06f));
            Add(parts, r, Gold, OnWall(r, p.Side, u1 - bar, u1, y0, y1, 0f, 0.06f));
            Add(parts, r, Gold, OnWall(r, p.Side, u0 + bar, u1 - bar, y0, y0 + bar, 0f, 0.06f));
            Add(parts, r, Gold, OnWall(r, p.Side, u0 + bar, u1 - bar, y1 - bar, y1, 0f, 0.06f));
            Add(parts, r, colors[0], OnWall(r, p.Side, u0 + bar, u1 - bar, y0 + bar, y1 - bar, 0f, 0.02f));

            // Shapes in fractions of the canvas: from u, from y, to u, to y.
            var shapes = new[] { new[] { .1f, .1f, .55f, .5f }, new[] { .45f, .35f, .85f, .9f }, new[] { .15f, .65f, .7f, .75f } };
            float w = p.W - 2 * bar, h = p.H - 2 * bar;
            for (int i = 0; i < shapes.Length; i++)
            {
                float[] s = shapes[i];
                Add(parts, r, colors[i + 1], OnWall(r, p.Side, u0 + bar + w * s[0], u0 + bar + w * s[2],
                    y0 + bar + h * s[1], y0 + bar + h * s[3], 0f, 0.025f + 0.006f * i));
            }
        }

        private static void BuildSconce(List<DecorPart> parts, Room r, WallItem s)
        {
            float u = s.At, y = r.BaseY + s.Lift;
            Add(parts, r, DarkWood, OnWall(r, s.Side, u - 0.08f, u + 0.08f, y - 0.17f, y + 0.17f, 0f, 0.03f));
            Add(parts, r, Gold, OnWall(r, s.Side, u - 0.02f, u + 0.02f, y - 0.08f, y - 0.04f, 0.03f, 0.16f));
            TurnedOnWall(parts, r, s.Side, Gold, u, 0.16f, y - 0.06f, 0.12f, 0.08f, Baluster, 6);
            TurnedOnWall(parts, r, s.Side, Wax, u, 0.16f, y + 0.02f, 0.05f, 0.16f, Disc, 6);
            TurnedOnWall(parts, r, s.Side, Flame, u, 0.16f, y + 0.18f, 0.06f, 0.11f, Diamond, 6);
        }

        // ---- rug and chandelier ----

        private static void BuildRug(List<DecorPart> parts, Room r, FloorItem rug)
        {
            // Stacked discs, each a few millimetres higher than the one under it.
            void Layer(string color, float x, float z, float radius, int level, float[] profile, int sides) =>
                Turned(parts, r, color, x, r.BaseY, z, radius * 2, 0.012f + 0.003f * level, profile, sides);

            float size = rug.Size;
            Layer(RugRed, rug.X, rug.Z, size, 0, Disc, 24);
            Layer(Gold, rug.X, rug.Z, size * 0.92f, 1, Disc, 24);
            Layer(RugRed, rug.X, rug.Z, size * 0.87f, 2, Disc, 24);
            Layer(Navy, rug.X, rug.Z, size * 0.67f, 3, Disc, 24);
            Layer(Cream, rug.X, rug.Z, size * 0.42f, 4, Disc, 16);
            Layer(RugRed, rug.X, rug.Z, size * 0.37f, 5, Disc, 16);
            Layer(Gold, rug.X, rug.Z, size * 0.15f, 6, Disc, 8);
            for (int i = 0; i < 8; i++)
            {
                double a = Math.PI * i / 4;
                Layer(Cream, rug.X + size * 0.77f * (float)Math.Cos(a), rug.Z + size * 0.77f * (float)Math.Sin(a), 0.16f, 3, Disc, 4);
            }
        }

        private static void BuildChandelier(List<DecorPart> parts, Room r, FloorItem c)
        {
            float x = c.X, z = c.Z, y = r.BaseY + c.Size;
            Turned(parts, r, Gold, x, y, z, 0.22f, 0.2f, Diamond, 8);       // finial
            Turned(parts, r, Gold, x, y + 0.2f, z, 0.24f, 0.8f, Baluster, 8); // spindle

            // Two tiers: a ring, four spokes and candles standing on the ring.
            Tier(0.85f, y + 0.25f, 8);
            Tier(0.45f, y + 0.75f, 4);

            // Chain up to the beams.
            float top = r.TopY - BeamDepth + 0.03f;
            int i = 0;
            for (float link = y + 1f; link < top; link += 0.11f, i++)
                Add(parts, r, DarkWood, Box3.At(x, link, z, i % 2 == 0 ? 0.08f : 0.025f,
                    Math.Min(0.13f, top - link), i % 2 == 0 ? 0.025f : 0.08f));

            void Tier(float radius, float height, int candles)
            {
                Turned(parts, r, Gold, x, height, z, radius * 2, 0.06f, Ring, 16);
                Add(parts, r, Gold, new Box3(x - radius * 0.95f, height + 0.01f, z - 0.02f, x + radius * 0.95f, height + 0.04f, z + 0.02f));
                Add(parts, r, Gold, new Box3(x - 0.02f, height + 0.015f, z - radius * 0.95f, x + 0.02f, height + 0.045f, z + radius * 0.95f));
                for (int n = 0; n < candles; n++)
                {
                    double a = 2 * Math.PI * n / candles;
                    float cx = x + radius * 0.93f * (float)Math.Cos(a), cz = z + radius * 0.93f * (float)Math.Sin(a);
                    Turned(parts, r, Gold, cx, height + 0.05f, cz, 0.11f, 0.04f, Disc, 6);
                    Turned(parts, r, Wax, cx, height + 0.09f, cz, 0.05f, 0.15f, Disc, 6);
                    Turned(parts, r, Flame, cx, height + 0.24f, cz, 0.055f, 0.1f, Diamond, 6);
                }
            }
        }

        // ---- helpers ----

        private static DecorPart Add(List<DecorPart> parts, Room r, string color, Box3 box)
        {
            var part = new DecorPart { Room = r.Name, Color = color, Box = box };
            parts.Add(part);
            return part;
        }

        private static void Turned(List<DecorPart> parts, Room r, string color, float x, float bottom, float z,
            float diameter, float height, float[] profile, int sides)
        {
            DecorPart part = Add(parts, r, color, Box3.At(x, bottom, z, diameter, height, diameter));
            part.Profile = profile;
            part.Sides = sides;
        }

        private static void TurnedOnWall(List<DecorPart> parts, Room r, WallSide side, string color, float u, float depth,
            float bottom, float diameter, float height, float[] profile, int sides)
        {
            Box3 at = OnWall(r, side, u, u, bottom, bottom, depth, depth);
            Turned(parts, r, color, at.X0, bottom, at.Z0, diameter, height, profile, sides);
        }

        /// <summary>A box given in wall coordinates: u along the wall, depth = from the inner wall face into the room.</summary>
        private static Box3 OnWall(Room r, WallSide side, float u0, float u1, float y0, float y1, float d0, float d1)
        {
            const float t = MansionLayout.WallHalf;
            switch (side)
            {
                case WallSide.North: return new Box3(u0, y0, r.Z1 - t - d1, u1, y1, r.Z1 - t - d0);
                case WallSide.South: return new Box3(u0, y0, r.Z0 + t + d0, u1, y1, r.Z0 + t + d1);
                case WallSide.East: return new Box3(r.X1 - t - d1, y0, u0, r.X1 - t - d0, y1, u1);
                default: return new Box3(r.X0 + t + d0, y0, u0, r.X0 + t + d1, y1, u1);
            }
        }
    }
}
