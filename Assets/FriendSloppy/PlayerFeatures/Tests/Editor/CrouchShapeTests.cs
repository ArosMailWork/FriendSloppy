using FriendSloppy.PlayerFeatures;
using NUnit.Framework;

namespace FriendSloppy.PlayerFeatures.Tests
{
    public class CrouchShapeTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void Shift_KeepsBelow_MovesAbove_CompressesBetween()
        {
            Assert.AreEqual(-1f, CrouchShape.Shift(-1f, -0.5f, 0.5f, 0.4f), Tolerance);
            Assert.AreEqual(0.6f, CrouchShape.Shift(1f, -0.5f, 0.5f, 0.4f), Tolerance);
            Assert.AreEqual(-0.2f, CrouchShape.Shift(0f, -0.5f, 0.5f, 0.4f), Tolerance);
            Assert.AreEqual(0.25f, CrouchShape.Shift(0.25f, -0.5f, 0.5f, 0f), Tolerance);
        }

        [Test]
        public void ShiftSpan_SquashesOnlyThePartInsideTheZone()
        {
            CrouchShape.ShiftSpan(1f, 0.1f, -0.5f, 0.5f, 0.4f, out float centre, out float scale);
            Assert.AreEqual(0.6f, centre, Tolerance);
            Assert.AreEqual(1f, scale, Tolerance);

            CrouchShape.ShiftSpan(0f, 0.5f, -0.5f, 0.5f, 0.4f, out centre, out scale);
            Assert.AreEqual(-0.2f, centre, Tolerance);
            Assert.AreEqual(0.6f, scale, Tolerance);
        }

        [Test]
        public void ClampDrop_StopsAtABall()
        {
            Assert.AreEqual(0.3f, CrouchShape.ClampDrop(0.3f, 1.15f, 0.4f), Tolerance);
            Assert.AreEqual(0.35f, CrouchShape.ClampDrop(1f, 1.15f, 0.4f), Tolerance);
            Assert.AreEqual(0f, CrouchShape.ClampDrop(-1f, 1.15f, 0.4f), Tolerance);
        }

        [Test]
        public void StaysCrouched_UntilReleasedAndThereIsRoom()
        {
            Assert.IsTrue(CrouchShape.StaysCrouched(true, false, false));
            Assert.IsTrue(CrouchShape.StaysCrouched(false, true, false));
            Assert.IsFalse(CrouchShape.StaysCrouched(false, true, true));
            Assert.IsFalse(CrouchShape.StaysCrouched(false, false, false));
        }
    }
}
