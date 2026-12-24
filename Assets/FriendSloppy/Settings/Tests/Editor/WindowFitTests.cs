using NUnit.Framework;
using UnityEngine;

namespace FriendSloppy.Settings.Tests
{
    public class WindowFitTests
    {
        private static readonly Vector2Int WorkArea = new Vector2Int(2481, 1440), Frame = new Vector2Int(20, 50);

        [Test]
        public void NativeSizeWindowIsShrunkSoItsFrameFitsTheWorkArea() =>
            Assert.AreEqual(new Vector2Int(2461, 1390), ScreenSettingsGroup.FitWindow(new Vector2Int(2560, 1440), WorkArea, Frame));

        [Test]
        public void SmallerWindowKeepsItsSize() =>
            Assert.AreEqual(new Vector2Int(1280, 720), ScreenSettingsGroup.FitWindow(new Vector2Int(1280, 720), WorkArea, Frame));

        [Test]
        public void EachSideIsFittedOnItsOwn() =>
            Assert.AreEqual(new Vector2Int(1920, 1030),
                ScreenSettingsGroup.FitWindow(new Vector2Int(1920, 1080), new Vector2Int(2560, 1080), Frame));
    }
}
