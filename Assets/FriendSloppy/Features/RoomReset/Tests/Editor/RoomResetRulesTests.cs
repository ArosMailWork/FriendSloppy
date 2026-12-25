using FriendSloppy.Features.RoomReset;
using NUnit.Framework;
using UnityEngine;

namespace FriendSloppy.Features.RoomReset.Tests
{
    public class RoomResetRulesTests
    {
        [Test]
        public void Contains_InsideFaceAndOutside()
        {
            var center = new Vector3(0f, 3f, -10f);
            var size = new Vector3(40f, 6f, 20f);
            Assert.IsTrue(RoomVolume.Contains(new Vector3(3f, 1f, -6f), center, size));
            Assert.IsTrue(RoomVolume.Contains(new Vector3(20f, 0f, 0f), center, size));
            Assert.IsFalse(RoomVolume.Contains(new Vector3(0f, 1f, 0.1f), center, size));
            Assert.IsFalse(RoomVolume.Contains(new Vector3(0f, -1f, -6f), center, size));
        }

        [Test]
        public void Cooldown_BlocksUntilItRunsOut()
        {
            var cooldown = new Cooldown();
            Assert.IsTrue(cooldown.TryUse(0f, 3f));
            Assert.IsFalse(cooldown.TryUse(2.9f, 3f));
            Assert.IsTrue(cooldown.TryUse(3f, 3f));
            Assert.IsFalse(cooldown.TryUse(4f, 3f));
        }
    }
}
