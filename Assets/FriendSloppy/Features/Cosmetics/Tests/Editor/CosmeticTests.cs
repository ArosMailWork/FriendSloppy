using NUnit.Framework;
using UnityEngine;

namespace FriendSloppy.Features.Cosmetics.Tests
{
    public class CosmeticTests
    {
        private static readonly Color32 Red = new Color32(230, 60, 60, 255);
        private static readonly Color32 Blue = new Color32(50, 120, 230, 255);
        private CosmeticCatalog _catalog;

        [SetUp]
        public void SetUp()
        {
            _catalog = ScriptableObject.CreateInstance<CosmeticCatalog>();
            _catalog.palette.Add(Red);
            _catalog.palette.Add(Blue);
            _catalog.items.Add(new CosmeticItem { id = "hat.a", slot = CosmeticSlot.Hat });
            _catalog.items.Add(new CosmeticItem { id = "glasses.a", slot = CosmeticSlot.Glasses, wornByDefault = true });
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_catalog);

        [Test]
        public void Lookup()
        {
            Assert.AreEqual(CosmeticSlot.Hat, _catalog.Find("hat.a").slot);
            Assert.IsNull(_catalog.Find("nope"));
            Assert.IsNull(_catalog.Find(""));
        }

        [Test]
        public void Validation()
        {
            Assert.IsTrue(_catalog.IsValid(CosmeticSlot.Hat, "hat.a"));
            Assert.IsTrue(_catalog.IsValid(CosmeticSlot.Hat, ""));
            Assert.IsFalse(_catalog.IsValid(CosmeticSlot.Face, "hat.a"));
            Assert.IsFalse(_catalog.IsValid(CosmeticSlot.Hat, "nope"));
            Assert.IsFalse(_catalog.IsValid((CosmeticSlot)99, ""));
            Assert.IsFalse(_catalog.IsPaletteColor(new Color32(1, 2, 3, 255)));
        }

        [Test]
        public void SanitizeDropsBadValues()
        {
            CosmeticLook bad = new CosmeticLook { color = new Color32(1, 2, 3, 255) }
                .With(CosmeticSlot.Hat, "removed.item").With(CosmeticSlot.Face, "hat.a").With(CosmeticSlot.Glasses, "glasses.a");
            CosmeticLook look = _catalog.Sanitize(bad, Blue);
            Assert.IsTrue(CosmeticCatalog.Same(Blue, look.color));
            Assert.AreEqual("", look.Get(CosmeticSlot.Hat));
            Assert.AreEqual("", look.Get(CosmeticSlot.Face));
            Assert.AreEqual("glasses.a", look.Get(CosmeticSlot.Glasses));
        }

        [Test]
        public void DefaultLookPicksUnusedColour()
        {
            CosmeticLook look = _catalog.DefaultLook(new[] { Red });
            Assert.IsTrue(CosmeticCatalog.Same(Blue, look.color));
            Assert.AreEqual("glasses.a", look.Get(CosmeticSlot.Glasses));
        }

        [Test]
        public void SaveRoundTripKeepsUnknownIdUntilSanitized()
        {
            CosmeticLook saved = new CosmeticLook { color = Red }
                .With(CosmeticSlot.Hat, "hat.a").With(CosmeticSlot.Shoes, "removed.item");
            Assert.IsTrue(CosmeticSave.TryFromJson(CosmeticSave.ToJson(saved), out CosmeticLook loaded));
            Assert.IsTrue(CosmeticCatalog.Same(Red, loaded.color));
            Assert.AreEqual("hat.a", loaded.Get(CosmeticSlot.Hat));
            Assert.AreEqual("", _catalog.Sanitize(loaded, Blue).Get(CosmeticSlot.Shoes));
        }

        [TestCase("")]
        [TestCase("not json")]
        [TestCase("{\"version\":99}")]
        public void BadSaveIsIgnored(string json) => Assert.IsFalse(CosmeticSave.TryFromJson(json, out _));
    }
}
