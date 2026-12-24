// Checks the placeholder item list of CosmeticsAssetBuilder without building any asset.
using System.Linq;
using FriendSloppy.Features.Cosmetics.Editor;
using NUnit.Framework;
using UnityEngine;

namespace FriendSloppy.Features.Cosmetics.Tests
{
    public class CosmeticItemsTests
    {
        private CosmeticCatalog _catalog;

        [SetUp]
        public void SetUp() => _catalog = CosmeticsAssetBuilder.Describe();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_catalog);

        [TestCase(CosmeticSlot.Hat, 16)]
        [TestCase(CosmeticSlot.Clothes, 12)]
        [TestCase(CosmeticSlot.Face, 11)]
        [TestCase(CosmeticSlot.Glasses, 10)]
        [TestCase(CosmeticSlot.Shoes, 8)]
        [TestCase(CosmeticSlot.Necklace, 7)]
        [TestCase(CosmeticSlot.Hands, 5)]
        public void ItemsPerSlot(CosmeticSlot slot, int count) =>
            Assert.AreEqual(count, _catalog.items.Count(i => i.slot == slot));

        [Test]
        public void IdsAreUniqueAndPrefixedBySlot()
        {
            CollectionAssert.AllItemsAreUnique(_catalog.items.Select(i => i.id));
            foreach (CosmeticItem item in _catalog.items)
                StringAssert.StartsWith(item.slot.ToString().ToLowerInvariant() + ".", item.id);
        }

        [Test]
        public void SavedIdsStillExist()
        {
            // Players' saves refer to these: never remove or rename.
            string[] saved =
            {
                "hat.top", "hat.cap", "hat.crown", "clothes.shirt", "clothes.overalls", "clothes.suit",
                "glasses.sunglasses", "glasses.round", "glasses.visor", "necklace.pearls", "necklace.chain", "necklace.scarf",
                "shoes.sneakers", "shoes.boots", "shoes.clown", "hands.gloves", "hands.ring", "hands.bracelet",
                "face.eyes", "face.moustache", "face.smile"
            };
            CollectionAssert.IsSubsetOf(saved, _catalog.items.Select(i => i.id));
        }

        [Test]
        public void OnlySunglassesAreWornByDefault() =>
            CollectionAssert.AreEqual(new[] { "glasses.sunglasses" },
                _catalog.items.Where(i => i.wornByDefault).Select(i => i.id));
    }
}
