// EditMode check of the mansion data tables (rooms, doors, stairs, furniture, props, markers).
using FriendSloppy.Features.Expedition;
using NUnit.Framework;
using UnityEngine;

namespace FriendSloppy.Samples.Mansion.Editor.Tests
{
    public class MansionLayoutTests
    {
        [Test]
        public void QuotaIsCappedToAShareOfTheMapMana()
        {
            Assert.AreEqual(60, Mansion.MansionRitual.CapQuota(60, 155));
            Assert.AreEqual(116, Mansion.MansionRitual.CapQuota(183, 155));
            Assert.AreEqual(183, Mansion.MansionRitual.CapQuota(183, 0));
        }

        [Test]
        public void MansionData_HasNoProblems() => Assert.That(MansionChecks.Run(), Is.Empty);

        [Test]
        public void Routes_EveryBigFloorHasTwoWaysAndNoDoorCutsOffTwoRooms()
        {
            var errors = new System.Collections.Generic.List<string>();
            MansionRouteChecks.Run(errors);
            Assert.That(errors, Is.Empty);
        }

        [Test]
        public void Mana_SmallPropsGiveLittleHeavyMuchAndQuotaIsAbout40Percent()
        {
            int total = 0;
            foreach (Prop prop in MansionProps.Props)
            {
                if (prop.Kind.Heavy) Assert.That(prop.Kind.Mana, Is.InRange(8, 15), prop.Name);
                else Assert.That(prop.Kind.Mana, Is.InRange(1, 3), prop.Name);
                total += prop.Kind.Mana;
            }

            var catalog = ScriptableObject.CreateInstance<MapCatalog>();
            int quota = catalog.maps.Find(map => map.id == "Mansion").baseQuota;
            Object.DestroyImmediate(catalog);
            Assert.That((float)quota / total, Is.InRange(0.35f, 0.45f), $"quota {quota} of {total}");
        }
    }
}
