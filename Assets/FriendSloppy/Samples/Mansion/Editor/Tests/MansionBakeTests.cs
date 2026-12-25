// EditMode checks of the mansion light bake (probes, shadow channels) and the stair railings.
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
        public void LampsThatOverlapNeverShareAShadowChannel()
        {
            Lamp[] lamps = MansionLighting.Lamps;
            int[] channels = MansionGeometry.ShadowChannels(lamps);
            for (int i = 0; i < lamps.Length; i++)
            {
                Assert.Less(channels[i], 4);
                for (int j = 0; j < i; j++)
                    if (channels[i] >= 0 && MansionGeometry.LampsOverlap(lamps[i], lamps[j]))
                        Assert.AreNotEqual(channels[i], channels[j], lamps[i].Room + " / " + lamps[j].Room);
            }
        }

        [Test]
        public void GrandStairRailsAreTooHighToJumpAndLeaveAWideWalkway()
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

            Assert.AreEqual(2, railed);
        }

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
