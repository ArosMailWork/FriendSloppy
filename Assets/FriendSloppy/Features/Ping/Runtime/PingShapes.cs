// Simple white icons drawn in code (no art assets, no font glyphs). A shape answers "is this point painted?" for x,y in -1..1.
// Add an icon = add one method. Each UI creates its own sprites with GetSprite().
using System.Collections.Generic;
using UnityEngine;

namespace FriendSloppy.Features.Ping
{
    public static class PingShapes
    {
        public delegate bool Shape(float x, float y);

        private const int Size = 64; // texture pixels

        public static bool Disc(float x, float y) => x * x + y * y <= 1f;

        public static bool Ring(float x, float y)
        {
            float r = x * x + y * y;
            return r <= 0.81f && r >= 0.3f || r <= 0.05f;
        }

        public static bool Chevron(float x, float y)
        {
            float d = y + 0.55f - Mathf.Abs(x); // a "V" pointing down
            return Mathf.Abs(x) <= 0.8f && d >= 0f && d <= 0.5f;
        }

        public static bool Exclamation(float x, float y) =>
            Mathf.Abs(x) <= 0.17f && y >= -0.3f && y <= 0.85f || x * x + (y + 0.65f) * (y + 0.65f) <= 0.04f;

        public static bool Box(float x, float y)
        {
            float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
            return edge <= 0.7f && (edge >= 0.45f || edge <= 0.15f);
        }

        public static bool Person(float x, float y) =>
            x * x + (y - 0.45f) * (y - 0.45f) <= 0.11f || y <= 0f && x * x * 2f + (y + 0.7f) * (y + 0.7f) <= 0.6f && y >= -0.75f;

        public static bool Plus(float x, float y) =>
            Mathf.Abs(x) <= 0.22f && Mathf.Abs(y) <= 0.75f || Mathf.Abs(y) <= 0.22f && Mathf.Abs(x) <= 0.75f;

        /// <summary>Triangle pointing up, used as the off-screen direction hint.</summary>
        public static bool Arrow(float x, float y) => y >= -0.5f && y <= 0.9f - 1.6f * Mathf.Abs(x);

        /// <summary>Returns the sprite for a shape, creating it once per cache.</summary>
        public static Sprite GetSprite(Dictionary<Shape, Sprite> cache, Shape shape)
        {
            if (cache.TryGetValue(shape, out Sprite sprite) && sprite != null) return sprite;

            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[Size * Size];
            for (int py = 0; py < Size; py++)
            {
                for (int px = 0; px < Size; px++)
                {
                    int hits = 0; // 2x2 samples per pixel for smooth edges
                    for (int s = 0; s < 4; s++)
                    {
                        float x = (px + 0.25f + 0.5f * (s % 2)) / Size * 2f - 1f;
                        float y = (py + 0.25f + 0.5f * (s / 2)) / Size * 2f - 1f;
                        if (shape(x, y)) hits++;
                    }

                    pixels[py * Size + px] = new Color32(255, 255, 255, (byte)(hits * 255 / 4));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f));
            cache[shape] = sprite;
            return sprite;
        }
    }
}
