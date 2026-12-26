// EditMode tests of the graphics quality presets (pure mapping, no URP asset needed).
using System.Collections.Generic;
using NUnit.Framework;

namespace FriendSloppy.Settings.Tests
{
    public class QualityPresetsTests
    {
        private static Dictionary<string, float> Rows(int preset)
        {
            var values = new Dictionary<string, float>();
            for (int r = 0; r < QualityPresets.Rows.Length; r++) values[QualityPresets.Rows[r]] = QualityPresets.Presets[preset][r];
            return values;
        }

        [Test]
        public void EveryPresetMatchesItself()
        {
            for (int p = 0; p < QualityPresets.Presets.Length; p++)
            {
                Dictionary<string, float> rows = Rows(p);
                Assert.AreEqual(QualityPresets.Rows.Length, QualityPresets.Presets[p].Length);
                Assert.AreEqual(p, QualityPresets.Match(id => rows[id]), QualityPresets.Names[p]);
            }

            Assert.AreEqual(QualityPresets.Presets.Length + 1, QualityPresets.Names.Length);
            Assert.AreEqual("High", QualityPresets.Names[QualityPresets.Default]);
        }

        [Test]
        public void ChangingAnyRowByHandGivesCustom()
        {
            foreach (string id in QualityPresets.Rows)
            {
                Dictionary<string, float> rows = Rows(QualityPresets.Default);
                rows[id] += 0.05f;
                Assert.AreEqual(QualityPresets.Custom, QualityPresets.Match(row => rows[row]), id);
            }
        }

        [Test]
        public void ApplyWritesOnlyTheRowsThatDiffer()
        {
            Dictionary<string, float> rows = Rows(QualityPresets.Default);
            var written = new List<string>();
            QualityPresets.Apply(QualityPresets.Default, id => rows[id], (id, v) => written.Add(id));
            QualityPresets.Apply(QualityPresets.Custom, id => rows[id], (id, v) => written.Add(id));
            Assert.That(written, Is.Empty);

            QualityPresets.Apply(0, id => rows[id], (id, v) => rows[id] = v);
            Assert.AreEqual(0, QualityPresets.Match(id => rows[id]));
        }

        [Test]
        public void LowerQualityNeverHasMoreShadows()
        {
            // Shadows are the only rows that change how dark the picture is.
            foreach (string id in new[] { "graphics.shadowDistance", "graphics.lampShadows" })
            {
                int column = System.Array.IndexOf(QualityPresets.Rows, id);
                for (int p = 1; p < QualityPresets.Presets.Length; p++)
                    Assert.LessOrEqual(QualityPresets.Presets[p - 1][column], QualityPresets.Presets[p][column], id);
            }
        }
    }
}
