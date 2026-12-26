// EditMode checks of the mansion lighting data: light layers per room and the room lookup of moving things.
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace FriendSloppy.Samples.Mansion.Editor.Tests
{
    public class MansionLightTests
    {
        private static bool Reaches(Lamp lamp, Room room) => MansionGeometry.Distance(lamp.X, MansionGeometry.LampY(lamp), lamp.Z,
            MansionGeometry.ShellOf(room)) < lamp.Range;

        [Test]
        public void NoLampLightsARoomThroughAWall()
        {
            Lamp[] lamps = MansionLighting.Lamps;
            uint[] masks = MansionGeometry.LampMasks(lamps);
            foreach (Room room in MansionLayout.Rooms)
            {
                uint mask = MansionGeometry.RoomMask(room.Name, lamps, masks);
                for (int i = 0; i < lamps.Length; i++)
                {
                    Assert.AreNotEqual(0u, masks[i], "not enough light layers");
                    bool lit = MansionGeometry.LitRooms(lamps[i]).Contains(room.Name);
                    if (lit) Assert.AreNotEqual(0u, mask & masks[i], lamps[i].Room + " does not light " + room.Name);
                    else if (Reaches(lamps[i], room))
                        Assert.AreEqual(0u, mask & masks[i], lamps[i].Room + " shines into " + room.Name);
                }
            }
        }

        [Test]
        public void ALampLightsItsRoomAndOpenNeighboursOnly()
        {
            var hall = MansionGeometry.LitRooms(new Lamp("Hall", 0f, 4.6f, 6f, 16f, 1f, "#FFFFFF"));
            Assert.That(hall, Does.Contain("Hall").And.Contain("Dining").And.Contain("Bedroom1"));
            Assert.That(hall, Does.Not.Contain("Cellar").And.Not.Contain("Kitchen"));

            var small = MansionGeometry.LitRooms(new Lamp("Cellar", -1f, 2f, 33f, 2f, 1f, "#FFFFFF"));
            Assert.That(small, Is.EquivalentTo(new[] { "Cellar" }));
        }

        [Test]
        public void TheBrightnessEstimateDropsWhenARoomLosesItsLamps()
        {
            Room crypt = MansionLayout.Find("Crypt");
            MansionGeometry.FloorLight(crypt, MansionLighting.Lamps, out float average, out float darkest);
            MansionGeometry.FloorLight(crypt, System.Array.FindAll(MansionLighting.Lamps, l => l.Room != "Crypt"),
                out float without, out _);
            Assert.Greater(average, darkest);
            Assert.Greater(darkest, 0f);
            Assert.Less(without, average * 0.5f);
        }

        [Test]
        public void EveryPointOfARoomIsFoundInThatRoom()
        {
            var areas = new List<RoomArea>();
            foreach (Room room in MansionLayout.Rooms)
            {
                Box3 b = MansionGeometry.ShellOf(room);
                var bounds = new Bounds();
                bounds.SetMinMax(new Vector3(b.X0, b.Y0, b.Z0), new Vector3(b.X1, b.Y1, b.Z1));
                areas.Add(new RoomArea { bounds = bounds });
            }

            for (int i = 0; i < areas.Count; i++)
            {
                Room room = MansionLayout.Rooms[i];
                var feet = new Vector3((room.X0 + room.X1) * 0.5f, room.BaseY + 0.1f, (room.Z0 + room.Z1) * 0.5f);
                Assert.AreEqual(i, RoomLights.RoomAt(areas, feet), room.Name);
            }

            Assert.AreEqual(-1, RoomLights.RoomAt(areas, new Vector3(100f, 0f, 0f)));
        }
    }
}
