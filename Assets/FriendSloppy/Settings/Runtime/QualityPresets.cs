// Graphics "Quality" presets as one table plus the pure mapping between a preset and the rows it sets.
// Add a preset: one name and one Presets row. Add a row to the presets: its id in Rows and one value per preset.
using System;

namespace FriendSloppy.Settings
{
    public static class QualityPresets
    {
        /// <summary>Settings a preset writes, in the column order of <see cref="Presets"/>.</summary>
        public static readonly string[] Rows =
            { "graphics.renderScale", "graphics.aa", "graphics.msaa", "graphics.shadowDistance", "graphics.lampShadows" };

        /// <summary>Choice columns hold option indices: AA 1 = FXAA, 2 = SMAA; MSAA 0 = off, 1 = 2x, 2 = 4x; lamps 0..3 = 0/1/2/4.</summary>
        public static readonly float[][] Presets =
        {
            //      scale  AA MSAA shadow m  lamp shadows
            new[] { 0.75f, 1f, 0f,  40f,     0f }, // Low
            new[] { 1f,    1f, 0f,  60f,     1f }, // Medium
            new[] { 1f,    2f, 1f,  90f,     2f }, // High
            new[] { 1f,    2f, 2f, 120f,     3f }, // Ultra
        };

        public static readonly string[] Names = { "Low", "Medium", "High", "Ultra", "Custom" };
        public const int Default = 2;                   // High
        public static int Custom => Presets.Length;     // the rows match no preset

        /// <summary>Lamps that cast shadows, per option of the "Lamp shadows" row.</summary>
        public static readonly int[] LampShadowCounts = { 0, 1, 2, 4 };

        /// <summary>The preset whose values all rows have, else <see cref="Custom"/>.</summary>
        public static int Match(Func<string, float> get)
        {
            for (int p = 0; p < Presets.Length; p++)
            {
                bool same = true;
                for (int r = 0; r < Rows.Length && same; r++) same = Same(get(Rows[r]), Presets[p][r]);
                if (same) return p;
            }

            return Custom;
        }

        /// <summary>Writes the rows that differ from the preset; Custom writes nothing.</summary>
        public static void Apply(int preset, Func<string, float> get, Action<string, float> set)
        {
            if (preset < 0 || preset >= Presets.Length) return;

            for (int r = 0; r < Rows.Length; r++)
                if (!Same(get(Rows[r]), Presets[preset][r])) set(Rows[r], Presets[preset][r]);
        }

        private static bool Same(float a, float b) => Math.Abs(a - b) < 0.001f;
    }
}
