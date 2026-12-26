using Mirror;
using NUnit.Framework;
using UnityEngine;

namespace FriendSloppy.Networking.Tests
{
    public class SceneObjectWakerTests
    {
        private GameObject _go;

        private NetworkIdentity Create(ulong sceneId, bool active)
        {
            _go = new GameObject("identity", typeof(NetworkIdentity));
            var identity = _go.GetComponent<NetworkIdentity>();
            identity.sceneId = sceneId;
            _go.SetActive(active);
            return identity;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_go);

        [Test]
        public void SleepingSceneObjectIsPickedAndStaysDisabled()
        {
            NetworkIdentity identity = Create(1, false);

            Assert.IsTrue(SceneObjectWaker.IsSleepingSceneObject(identity));
            SceneObjectWaker.Wake(new[] { identity });
            Assert.IsFalse(_go.activeSelf);
        }

        [TestCase(0UL, false)] // spawned from a prefab
        [TestCase(1UL, true)] // already awake
        public void OtherObjectsAreLeftAlone(ulong sceneId, bool active)
        {
            NetworkIdentity identity = Create(sceneId, active);

            Assert.IsFalse(SceneObjectWaker.IsSleepingSceneObject(identity));
            SceneObjectWaker.Wake(new[] { identity });
            Assert.AreEqual(active, _go.activeSelf);
        }
    }
}
