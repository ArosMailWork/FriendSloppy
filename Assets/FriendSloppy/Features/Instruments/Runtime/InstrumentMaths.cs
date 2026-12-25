// Instruments, pure logic: note layouts, pitch, which note is under a point, step retrigger, rate limit and the synthesized
// placeholder samples. No scene or FMOD access (EditMode tests). Extend: add a layout function or a synth here.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace FriendSloppy.Features.Instruments
{
    /// <summary>One key or string: its pitch and its rectangle on the play surface (piano: x/z, harp: x/y, local metres).</summary>
    [Serializable]
    public struct NoteArea
    {
        public int midi;    // 60 = middle C
        public Rect area;
        public bool raised; // black key: wins over the white key under it
    }

    public static class InstrumentMaths
    {
        public const int SampleRate = 32000;
        private static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 }; // semitones of the white keys above C

        public static float Frequency(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        /// <summary>Semitones above a C of the n-th white key.</summary>
        private static int WhiteStep(int n) => n / 7 * 12 + Major[n % 7];

        /// <summary>Piano keys left to right, centred on x = 0; black keys sit at the far (+z) end. <paramref name="lowC"/> must be a C.</summary>
        public static NoteArea[] PianoLayout(int lowC, int whiteCount, float whiteWidth, float length, float blackWidth, float blackLength)
        {
            var notes = new List<NoteArea>();
            float left = -whiteCount * whiteWidth * 0.5f;
            for (int i = 0; i < whiteCount; i++)
            {
                float x = left + i * whiteWidth;
                notes.Add(new NoteArea { midi = lowC + WhiteStep(i), area = new Rect(x, -length * 0.5f, whiteWidth, length) });
                if (i + 1 < whiteCount && WhiteStep(i + 1) - WhiteStep(i) == 2)
                    notes.Add(new NoteArea
                    {
                        midi = lowC + WhiteStep(i) + 1, raised = true,
                        area = new Rect(x + whiteWidth - blackWidth * 0.5f, length * 0.5f - blackLength, blackWidth, blackLength)
                    });
            }

            return notes.ToArray();
        }

        /// <summary>Harp strings left (low) to right, centred on x = 0, each owning a slot one spacing wide.</summary>
        public static NoteArea[] HarpLayout(int lowC, int count, float spacing, float height)
        {
            var notes = new NoteArea[count];
            float left = -count * spacing * 0.5f;
            for (int i = 0; i < count; i++)
                notes[i] = new NoteArea { midi = lowC + WhiteStep(i), area = new Rect(left + i * spacing, 0f, spacing, height) };
            return notes;
        }

        /// <summary>Index of the note under a surface point (raised ones first), -1 = none.</summary>
        public static int NoteAt(IReadOnlyList<NoteArea> notes, Vector2 point)
        {
            int found = -1;
            for (int i = 0; i < notes.Count; i++)
            {
                if (!notes[i].area.Contains(point)) continue;
                if (notes[i].raised) return i;
                found = i;
            }

            return found;
        }

        /// <summary>The key a walker is on now. The previous key is kept up to <paramref name="margin"/> past its edge, so
        /// standing on a border does not flicker. Play a note when the result differs from <paramref name="current"/> and is not -1.</summary>
        public static int SteppedKey(IReadOnlyList<NoteArea> notes, int current, Vector2 point, float margin)
        {
            int next = NoteAt(notes, point);
            if (current < 0 || current >= notes.Count || next == current) return next;
            if (next >= 0 && notes[next].raised && !notes[current].raised) return next;

            Rect a = notes[current].area;
            bool near = point.x > a.xMin - margin && point.x < a.xMax + margin && point.y > a.yMin - margin && point.y < a.yMax + margin;
            return near ? current : next;
        }

        /// <summary>Decaying harmonics, the higher ones dying faster.</summary>
        public static float[] PianoSample(float frequency, float seconds)
        {
            var data = new float[(int)(seconds * SampleRate)];
            for (int h = 1; h <= 6 && h * frequency < SampleRate * 0.45f; h++)
            {
                double step = 2.0 * Math.PI * h * frequency / SampleRate;
                float amp = 1f / Mathf.Pow(h, 1.6f);
                float decay = Mathf.Exp(-(2f + h) / SampleRate);
                for (int i = 0; i < data.Length; i++, amp *= decay) data[i] += amp * (float)Math.Sin(step * i);
            }

            return Shape(data);
        }

        /// <summary>Karplus-Strong plucked string. <paramref name="actual"/> is the pitch the delay line really produces:
        /// play at frequency / actual to be in tune.</summary>
        public static float[] HarpSample(float frequency, float seconds, out float actual)
        {
            var line = new float[Mathf.Max(2, Mathf.RoundToInt(SampleRate / frequency - 0.5f))];
            actual = SampleRate / (line.Length + 0.5f);
            var random = new System.Random(line.Length); // same string, same sound on every machine
            for (int i = 0; i < line.Length; i++) line[i] = (float)random.NextDouble() * 2f - 1f;

            var data = new float[(int)(seconds * SampleRate)];
            for (int i = 0, p = 0; i < data.Length; i++, p = (p + 1) % line.Length)
            {
                data[i] = line[p];
                line[p] = 0.498f * (line[p] + line[(p + 1) % line.Length]);
            }

            return Shape(data);
        }

        // Peak 0.9, 4 ms attack and a fade over the last quarter so nothing clicks.
        private static float[] Shape(float[] data)
        {
            float peak = 0.0001f;
            foreach (float v in data) peak = Mathf.Max(peak, Mathf.Abs(v));

            int attack = SampleRate / 250, release = data.Length / 4;
            for (int i = 0; i < data.Length; i++)
                data[i] *= 0.9f / peak * Mathf.Min(1f, (float)i / attack) * Mathf.Min(1f, (float)(data.Length - 1 - i) / release);
            return data;
        }

        /// <summary>Volume by distance: full up to <paramref name="reference"/>, then -6 dB per doubling, faded to silence at
        /// <paramref name="max"/>. Same model as the game sounds.</summary>
        public static float Rolloff(float distance, float reference, float max)
        {
            if (distance >= max) return 0f;
            if (distance <= reference) return 1f;
            float start = Mathf.Max(reference, max * 0.6f);
            float t = Mathf.Max(0f, (distance - start) / (max - start));
            return reference / distance * (1f - t * t * (3f - 2f * t));
        }
    }

    /// <summary>Token bucket per player: <c>burst</c> notes at once, refilled at <c>perSecond</c>.</summary>
    public sealed class NoteRateLimiter
    {
        private readonly Dictionary<int, Vector2> _buckets = new Dictionary<int, Vector2>(); // x = tokens left, y = last time

        public bool Allow(int player, float now, float perSecond, int burst)
        {
            float tokens = _buckets.TryGetValue(player, out Vector2 b) ? Mathf.Min(burst, b.x + (now - b.y) * perSecond) : burst;
            bool allowed = tokens >= 1f;
            _buckets[player] = new Vector2(allowed ? tokens - 1f : tokens, now);
            return allowed;
        }
    }
}
