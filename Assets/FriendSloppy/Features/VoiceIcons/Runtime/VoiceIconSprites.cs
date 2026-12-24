// VoiceIcons: microphone, "closed" slash and key-cap sprites drawn in code (white, tint them with Image.color / SpriteRenderer.color), so no art files are needed.
// To use real art instead: assign your own sprites in VoiceSpeakingIcon / VoiceHudIcon.
using UnityEngine;

namespace FriendSloppy.Features.VoiceIcons
{
    public static class VoiceIconSprites
    {
        private const int Size = 64;    // texture edge (px)
        private const int CapSize = 24; // key cap texture edge (px)
        private const float CapRadius = 7f;

        /// <summary>Lowest / highest point of the drawn mic as a fraction of the sprite height (for fill meters).</summary>
        public const float MicBottom = 9f / Size, MicTop = 53f / Size;

        private const float SilentLevel = 0.02f; // below = room noise, no fill (else a thin strip stays at the foot)

        private static Sprite _mic, _slash, _keyCap;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _mic = null; _slash = null; _keyCap = null; }

        public static Sprite Mic => _mic != null ? _mic : (_mic = Build("Mic", Size, 0f, p => Fill(MicDistance(p), 1f)));

        /// <summary>Diagonal line with its own dark rim; tinting colours the line and leaves the rim dark.</summary>
        public static Sprite Slash => _slash != null ? _slash : (_slash = Build("MicSlash", Size, 0f, p =>
        {
            float line = SegmentDistance(p, new Vector2(13f, 53f), new Vector2(49f, 15f));
            return Fill(line - 5f, Mathf.Lerp(0.08f, 1f, Mathf.Clamp01(0.5f - (line - 2.5f))));
        }));

        /// <summary>White rounded square, 9-sliced so it can be any width.</summary>
        public static Sprite KeyCap => _keyCap != null ? _keyCap : (_keyCap = Build("KeyCap", CapSize, CapRadius + 1f, p =>
        {
            float half = CapSize * 0.5f;
            var q = new Vector2(Mathf.Abs(p.x - half), Mathf.Abs(p.y - half)) - Vector2.one * (half - CapRadius);
            return Fill(Vector2.Max(q, Vector2.zero).magnitude - CapRadius, 1f);
        }));

        /// <summary>Loudness 0..1 -> part of the sprite height to fill. For the built-in mic it is mapped onto the drawn
        /// shape, so quiet sounds are not lost in the empty margin.</summary>
        public static float FillAmount(float level, bool builtInMic)
        {
            if (level < SilentLevel) return 0f;
            return builtInMic ? Mathf.Lerp(MicBottom, MicTop, level) : level;
        }

        /// <summary>Copies of `full` cut off at every pixel row (index = rows kept from the bottom, 0 = none), lined up
        /// with `full` at the same position. A SpriteRenderer has no fill mode: swap these instead. The caller destroys them.</summary>
        public static Sprite[] BottomSlices(Sprite full)
        {
            Rect r = full.rect;
            var slices = new Sprite[Mathf.RoundToInt(r.height) + 1];
            for (int rows = 1; rows < slices.Length; rows++)
            {
                slices[rows] = Sprite.Create(full.texture, new Rect(r.x, r.y, r.width, rows),
                    new Vector2(full.pivot.x / r.width, full.pivot.y / rows), full.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            }

            return slices;
        }

        // Anti-aliased colour of a shape from its signed distance (negative inside).
        private static Color Fill(float distance, float shade) => new Color(shade, shade, shade, Mathf.Clamp01(0.5f - distance));

        private static Sprite Build(string name, int size, float border, System.Func<Vector2, Color> pixel)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = name };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++) pixels[y * size + x] = pixel(new Vector2(x + 0.5f, y + 0.5f));
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
        }

        // Signed distance (px, negative inside) to the union of: capsule body, lower holder arc, stem, base.
        private static float MicDistance(Vector2 p)
        {
            float body = SegmentDistance(p, new Vector2(32f, 34f), new Vector2(32f, 44f)) - 9f;
            Vector2 c = new Vector2(32f, 36f);
            float arc = Mathf.Max(Mathf.Abs((p - c).magnitude - 16f) - 1.75f, p.y - c.y); // lower half of a ring
            float stem = SegmentDistance(p, new Vector2(32f, 20f), new Vector2(32f, 12f)) - 1.75f;
            float foot = SegmentDistance(p, new Vector2(23f, 11f), new Vector2(41f, 11f)) - 1.75f;
            return Mathf.Min(Mathf.Min(body, arc), Mathf.Min(stem, foot));
        }

        private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }
    }
}
