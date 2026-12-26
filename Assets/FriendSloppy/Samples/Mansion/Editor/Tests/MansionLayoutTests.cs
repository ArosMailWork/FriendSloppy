// EditMode check of the mansion data tables (rooms, doors, stairs, furniture, props, markers, railings).
using System.Collections.Generic;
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
        public void OpenStairRailsAreTooHighToJumpAndLeaveAWideWalkway()
        {
            const float jump = 6.5f * 6.5f / (2f * 9.81f); // player jump velocity and gravity
            int railed = 0;
            foreach (Stair s in MansionLayout.Stairs)
            {
                if (!s.Railed) continue;
                railed++;
                List<Box3> boxes = MansionGeometry.StairRails(s);
                for (float z = Mathf.Min(s.ZFrom, s.ZTo) + 0.01f; z < Mathf.Max(s.ZFrom, s.ZTo); z += 0.1f)
                {
                    float step = Mathf.Lerp(s.YFrom, s.YTo, Mathf.InverseLerp(s.ZFrom, s.ZTo, z));
                    List<Box3> here = boxes.FindAll(b => z >= b.Z0 && z <= b.Z1);
                    Assert.GreaterOrEqual(here.Count, 2);
                    foreach (Box3 b in here)
                    {
                        Assert.LessOrEqual(b.Y0, step + 0.001f);
                        Assert.Greater(b.Y1 - step, jump);
                        Assert.IsTrue(b.X1 <= s.X - 0.9f + 0.001f || b.X0 >= s.X + 0.9f - 0.001f, "walkway narrower than 1.8 m");
                    }
                }

                foreach (Box3 b in boxes) // both ends stay open
                {
                    Assert.GreaterOrEqual(b.Z0, Mathf.Min(s.ZFrom, s.ZTo) - 0.001f);
                    Assert.LessOrEqual(b.Z1, Mathf.Max(s.ZFrom, s.ZTo) + 0.001f);
                }
            }

            Assert.AreEqual(6, railed);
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
