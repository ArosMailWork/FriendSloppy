// Tests of the mirror geometry.
using NUnit.Framework;
using UnityEngine;

namespace FriendSloppy.Features.PlanarMirror.Tests
{
    public class MirrorMathTests
    {
        private static readonly Vector2 Glass = new Vector2(4f, 2f);

        private static float Amount(float x, float z) =>
            MirrorMath.ReflectionAmount(new Vector3(x, 0f, z), Glass, 10f, 13f);

        [Test]
        public void DistanceIsMeasuredFromTheNearestPointOfTheGlass()
        {
            Assert.AreEqual(3f, MirrorMath.DistanceToGlass(new Vector3(1.9f, -0.9f, 3f), Glass), 1e-5f);
            Assert.AreEqual(5f, MirrorMath.DistanceToGlass(new Vector3(-6f, 0f, 3f), Glass), 1e-5f);
        }

        [Test]
        public void ReflectionIsFullNearAndGoneFarAndBehind()
        {
            Assert.AreEqual(1f, Amount(0f, 0.2f));
            Assert.AreEqual(1f, Amount(0f, 10f));
            Assert.AreEqual(1f, Amount(8f, 7f)); // 9.2 m from the edge of the glass, 10.6 m from its centre
            Assert.AreEqual(0f, Amount(0f, 13f));
            Assert.AreEqual(0f, Amount(0f, 30f));
            Assert.AreEqual(0f, Amount(0f, -2f));
        }

        [Test]
        public void ReflectionFadesWithoutJumpsAcrossTheBand()
        {
            Assert.AreEqual(0.5f, Amount(0f, 11.5f), 1e-5f);
            float previous = 1f;
            for (float z = 9.5f; z <= 13.5f; z += 0.05f)
            {
                float amount = Amount(0f, z);
                Assert.LessOrEqual(amount, previous);
                Assert.Less(previous - amount, 0.03f);
                previous = amount;
            }
        }

        [Test]
        public void ReflectedEyeFrustumEndsAtTheGlassEdges()
        {
            Vector3 eye = MirrorMath.ReflectedEye(new Vector3(0.5f, -0.25f, 2f), new Vector2(3f, 2f),
                out float left, out float right, out float bottom, out float top, out float near);

            Assert.AreEqual(new Vector3(0.5f, -0.25f, -2f), eye);
            Assert.AreEqual(2f, near);
            Assert.AreEqual(-2f, left, 1e-5f);   // glass edge x -1.5 seen from x 0.5
            Assert.AreEqual(1f, right, 1e-5f);
            Assert.AreEqual(-0.75f, bottom, 1e-5f);
            Assert.AreEqual(1.25f, top, 1e-5f);
        }
    }
}
