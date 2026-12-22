// VoiceIcons: microphone / muted-microphone sprites drawn in code (white, tint them with Image.color / SpriteRenderer.color), so no art files are needed.
// To use real art instead: assign your own sprites in VoiceSpeakingIcon / VoiceHudIcon and this class is not called.
using UnityEngine;

namespace FriendSloppy.Features.VoiceIcons
{
    public static class VoiceIconSprites
    {
        private const int Size = 64; // texture edge (px)
        private static Sprite _mic, _micOff;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _mic = null; _micOff = null; }

        public static Sprite Mic => _mic != null ? _mic : (_mic = Build(false));
        public static Sprite MicOff => _micOff != null ? _micOff : (_micOff = Build(true));

        private static Sprite Build(bool slash)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = slash ? "MicOff" : "Mic" };
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float sd = MicDistance(p);
                    float alpha = Mathf.Clamp01(0.5f - sd);
                    if (slash)
                    {
                        float line = SegmentDistance(p, new Vector2(10f, 56f), new Vector2(54f, 8f));
                        alpha *= Mathf.Clamp01(line - 4f + 0.5f);              // transparent gap around the slash
                        alpha = Mathf.Max(alpha, Mathf.Clamp01(0.5f - (line - 2.5f))); // the slash itself
                    }
                    pixels[y * Size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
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
