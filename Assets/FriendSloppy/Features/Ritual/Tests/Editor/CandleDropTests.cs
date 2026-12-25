// Regression: placing a candle crashed the host because the drop returned null instead of the dropped item.
using System.Reflection;
using FriendSloppy.Features.HandItems;
using Mirror;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FriendSloppy.Features.Ritual.Tests
{
    public class CandleDropTests
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        [Test]
        public void ServerDropHoldingItem_ReturnsTheDroppedItem()
        {
            PropertyInfo serverActive = typeof(NetworkServer).GetProperty(nameof(NetworkServer.active), Any);
            var player = new GameObject("player");
            var item = new GameObject("candle");
            LogAssert.ignoreFailingMessages = true; // the drop RPC has no spawned object to go to
            try
            {
                serverActive.SetValue(null, true);
                player.AddComponent<NetworkIdentity>();
                item.AddComponent<NetworkIdentity>();
                var inventory = player.AddComponent<PlayerInventory>();
                var body = item.AddComponent<Rigidbody>();
                var candle = item.AddComponent<Candle>();
                // Awake does not run in EditMode: let Mirror link the behaviours to their identity
                MethodInfo link = typeof(NetworkIdentity).GetMethod("InitializeNetworkBehaviours", Any);
                link.Invoke(player.GetComponent<NetworkIdentity>(), null);
                link.Invoke(item.GetComponent<NetworkIdentity>(), null);
                // Mirror compares behaviour SyncVars by netId, so both need one
                PropertyInfo netId = typeof(NetworkIdentity).GetProperty(nameof(NetworkIdentity.netId), Any);
                netId.SetValue(player.GetComponent<NetworkIdentity>(), 1u);
                netId.SetValue(item.GetComponent<NetworkIdentity>(), 2u);
                candle.modelTransform = new GameObject("Model").transform;
                candle.modelTransform.SetParent(item.transform);
                typeof(Item).GetField("Rb", Any).SetValue(candle, body);
                typeof(Item).GetField("Holder", Any).SetValue(candle, inventory);
                // through the woven setter, so the SyncVar netId is stored too
                typeof(PlayerInventory).GetProperty("NetworkholdingItem", Any).SetValue(inventory, candle);

                Item dropped = inventory.ServerDropHoldingItem();

                Assert.AreSame(candle, dropped);
                Assert.IsTrue(inventory.holdingItem == null);
            }
            finally
            {
                serverActive.SetValue(null, false);
                Object.DestroyImmediate(item);
                Object.DestroyImmediate(player);
                LogAssert.ignoreFailingMessages = false;
            }
        }
    }
}
