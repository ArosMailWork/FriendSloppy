// Category icons drawn in code (white, tinted by the tab), so no art files are needed. Add one = add a shape to the
// table. To use real art instead, assign a sprite to Wardrobe.icons at the slot's index.
using System;
using System.Collections.Generic;
using FriendSloppy.Features.Cosmetics;
using UnityEngine;

namespace FriendSloppy.Features.Wardrobe
{
    public static class WardrobeIcons
    {
        private const int Size = 64; // texture edge (px); shapes below use these pixel coordinates, y up

        // Signed distance (px, negative inside) of each slot's shape.
        private static readonly Dictionary<CosmeticSlot, Func<Vector2, float>> Shapes =
            new Dictionary<CosmeticSlot, Func<Vector2, float>>
            {
                // top hat: crown with a band cut out, wide brim
                { CosmeticSlot.Hat, p => Mathf.Min(Mathf.Max(Box(p, 32, 37, 14, 17), -Box(p, 32, 28, 15, 2)), Line(p, 8, 17, 56, 17, 4)) },
                // t-shirt: body, two sleeves, round neck cut out
                { CosmeticSlot.Clothes, p => Mathf.Max(
                    Mathf.Min(Box(p, 32, 28, 13, 21), Mathf.Min(Line(p, 24, 43, 10, 34, 7), Line(p, 40, 43, 54, 34, 7))),
                    -Circle(p, 32, 51, 8)) },
                // two lenses, bridge and arms
                { CosmeticSlot.Glasses, p => Mathf.Min(
                    Mathf.Min(Ring(p, 18, 30, 11, 3.5f), Ring(p, 46, 30, 11, 3.5f)),
                    Mathf.Min(Line(p, 28, 34, 36, 34, 3), Mathf.Min(Line(p, 7, 32, 4, 42, 3), Line(p, 57, 32, 60, 42, 3)))) },
                // beaded chain (lower half of a circle) with a pendant
                { CosmeticSlot.Necklace, p => Mathf.Min(Beads(p, 32, 50, 22, 9, 4.5f), Circle(p, 32, 16, 9)) },
                // boot seen from the side, with its sole
                { CosmeticSlot.Shoes, p => Mathf.Min(
                    Mathf.Min(Box(p, 21, 36, 10, 17), Mathf.Min(Box(p, 29, 26, 18, 7), Circle(p, 46, 27, 9))),
                    Line(p, 12, 12, 54, 12, 3)) },
                // mitten with a thumb and a cuff
                { CosmeticSlot.Hands, p => Mathf.Min(
                    Mathf.Min(Line(p, 35, 30, 35, 43, 14), Line(p, 24, 27, 12, 39, 6)),
                    Box(p, 35, 10, 14, 5)) },
                // smiling face
                { CosmeticSlot.Face, p => Mathf.Min(
                    Mathf.Min(Ring(p, 32, 32, 25, 4), Mathf.Min(Circle(p, 23, 39, 4), Circle(p, 41, 39, 4))),
                    Mathf.Max(Ring(p, 32, 33, 13, 4), p.y - 27f)) },
            };

        private static readonly Dictionary<CosmeticSlot, Sprite> Cache = new Dictionary<CosmeticSlot, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Cache.Clear();

        /// <summary>Null when the slot has no drawn icon.</summary>
        public static Sprite Get(CosmeticSlot slot)
        {
            if (!Shapes.TryGetValue(slot, out Func<Vector2, float> shape)) return null;
            if (!Cache.TryGetValue(slot, out Sprite sprite) || sprite == null) Cache[slot] = sprite = Build(slot.ToString(), shape);
            return sprite;
        }

        private static Sprite Build(string name, Func<Vector2, float> distance)
        {
            // Mipmaps: the icon is only a few dozen screen pixels from 2 m away.
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, name = name };
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float alpha = Mathf.Clamp01(0.5f - distance(new Vector2(x + 0.5f, y + 0.5f)));
                    pixels[y * Size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size, 0, SpriteMeshType.FullRect);
        }

        private static float Circle(Vector2 p, float x, float y, float radius) => (p - new Vector2(x, y)).magnitude - radius;

        private static float Ring(Vector2 p, float x, float y, float radius, float width) =>
            Mathf.Abs(Circle(p, x, y, radius)) - width * 0.5f;

        private static float Box(Vector2 p, float x, float y, float halfWidth, float halfHeight) =>
            Mathf.Max(Mathf.Abs(p.x - x) - halfWidth, Mathf.Abs(p.y - y) - halfHeight);

        // Thick line with round ends.
        private static float Line(Vector2 p, float ax, float ay, float bx, float by, float radius)
        {
            var a = new Vector2(ax, ay);
            Vector2 ab = new Vector2(bx, by) - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude - radius;
        }

        // `count` dots along the lower half of a circle, ends included.
        private static float Beads(Vector2 p, float x, float y, float radius, int count, float beadRadius)
        {
            float d = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                float angle = Mathf.PI * (1f + i / (count - 1f));
                d = Mathf.Min(d, Circle(p, x + Mathf.Cos(angle) * radius, y + Mathf.Sin(angle) * radius, beadRadius));
            }

            return d;
        }
    }
}
