// Tests of the paint tub rules.
using NUnit.Framework;
using UnityEngine;

namespace FriendSloppy.Features.PaintTub.Tests
{
    public class PaintLogicTests
    {
        private static readonly Vector2 Inner = new Vector2(2f, 1.6f);

        [TestCase(0f, 0f, 0f, true)]     // standing on the floor of the basin
        [TestCase(0.9f, 0.1f, 0.7f, true)]
        [TestCase(0f, 0.35f, 0f, false)] // on the rim height, above the paint
        [TestCase(0f, 1f, 0f, false)]    // jumping over it
        [TestCase(1.1f, 0f, 0f, false)]  // outside in x
        [TestCase(0f, 0f, 0.9f, false)]  // outside in z
        [TestCase(0f, -2f, 0f, false)]   // far below
        public void IsInPaint(float x, float y, float z, bool expected) =>
            Assert.AreEqual(expected, PaintLogic.IsInPaint(new Vector3(x, y, z), Inner, 0.25f));

        [TestCase(230, 60, 60, "Red")]
        [TestCase(245, 135, 30, "Orange")]
        [TestCase(250, 205, 40, "Yellow")]
        [TestCase(70, 190, 80, "Green")]
        [TestCase(50, 128, 230, "Blue")]
        [TestCase(150, 80, 210, "Purple")]
        [TestCase(240, 110, 180, "Pink")]
        [TestCase(240, 240, 240, "White")]
        [TestCase(10, 10, 10, "Black")]
        public void ColorName(int r, int g, int b, string expected) =>
            Assert.AreEqual(expected, PaintLogic.ColorName(new Color32((byte)r, (byte)g, (byte)b, 255)));
    }
}
