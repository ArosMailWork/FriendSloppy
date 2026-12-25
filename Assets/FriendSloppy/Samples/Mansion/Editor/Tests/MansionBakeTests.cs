// EditMode check of the mansion light probe positions.
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace FriendSloppy.Samples.Mansion.Editor.Tests
{
    public class MansionBakeTests
    {
        private static bool Inside(Room r, Vector3 p) =>
            p.x > r.X0 && p.x < r.X1 && p.z > r.Z0 && p.z < r.Z1 && p.y > r.BaseY && p.y < r.TopY;

        [Test]
        public void EveryProbeIsInsideARoom()
        {
            foreach (Vector3 probe in MansionBake.ProbePositions())
                Assert.IsTrue(System.Array.Exists(MansionLayout.Rooms, r => Inside(r, probe)), probe.ToString());
        }

        [Test]
        public void EveryLevelOfEveryRoomHasProbes()
        {
            List<Vector3> probes = MansionBake.ProbePositions();
            foreach (Room room in MansionLayout.Rooms)
                for (int level = 0; level < room.Levels; level++)
                {
                    float floor = room.BaseY + level * MansionLayout.LevelHeight;
                    Assert.IsTrue(probes.Exists(p => Inside(room, p) && p.y > floor && p.y < floor + MansionLayout.LevelHeight),
                        room.Name + " level " + level);
                }
        }
    }
}
