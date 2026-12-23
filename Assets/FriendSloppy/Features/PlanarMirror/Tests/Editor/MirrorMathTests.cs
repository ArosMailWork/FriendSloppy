// Tests of the mirror geometry.
using NUnit.Framework;
using UnityEngine;

namespace FriendSloppy.Features.PlanarMirror.Tests
{
    public class MirrorMathTests
    {
        [Test]
        public void CanSeeOnlyFromTheFrontAndNearby()
        {
            Assert.IsTrue(MirrorMath.CanSee(new Vector3(1f, 0f, 2f), 8f));
            Assert.IsFalse(MirrorMath.CanSee(new Vector3(0f, 0f, -2f), 8f));
            Assert.IsFalse(MirrorMath.CanSee(new Vector3(0f, 0f, 9f), 8f));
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
