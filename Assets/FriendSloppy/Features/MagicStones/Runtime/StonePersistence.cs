// MagicStones feature (server): a player who joins a session gets one random stone in slot 1; travelling items (ITravellingItem: stones with durability and
// cooldown, rope; slot) travel with the player across scene changes. Keyed by the connection object, which lives exactly as long as the player is in
// this session. Hooks itself up: nothing to place in a scene. Remove with the module.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FriendSloppy.Features.HandItems;
using FriendSloppy.Networking;
using Mirror;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FriendSloppy.Features.MagicStones
{
    public static class StonePersistence
    {
        private static readonly ItemStore<NetworkConnectionToClient> Store = new ItemStore<NetworkConnectionToClient>();
        private static StoneCatalog _catalog;

        // Domain reload is disabled in Play mode.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook()
        {
            Store.Clear();
            _catalog = StoneCatalog.Load();
            PlayerInventory.ServerStarted -= OnInventoryStarted;
            PlayerInventory.ServerStarted += OnInventoryStarted;
            FriendSloppyNetworkManager.ServerSceneLeaving -= Save;
            FriendSloppyNetworkManager.ServerSceneLeaving += Save;
            FriendSloppyNetworkManager.ServerClientDisconnecting -= Forget;
            FriendSloppyNetworkManager.ServerClientDisconnecting += Forget;
            SceneManager.sceneLoaded -= RegisterPrefabs;
            SceneManager.sceneLoaded += RegisterPrefabs;
        }

        /// <summary>Server: a new stone of this kind, lying at position (give it with ServerGiveTo). Null without a catalog.</summary>
        public static Item ServerSpawn(int kind, Vector3 position)
        {
            if (!_catalog || kind < 0 || kind >= _catalog.items.Length) return null;

            Item item = Object.Instantiate(_catalog.items[kind], position, Quaternion.identity);
            NetworkServer.Spawn(item.gameObject);
            return item;
        }

        // Clients can only create spawned objects whose prefab the NetworkManager knows, also the menu's one.
        private static void RegisterPrefabs(Scene scene, LoadSceneMode mode)
        {
            NetworkManager manager = NetworkManager.singleton;
            if (!manager || !_catalog) return;

            foreach (Item item in _catalog.items)
                if (item && !manager.spawnPrefabs.Contains(item.gameObject)) manager.spawnPrefabs.Add(item.gameObject);
        }

        private static void OnInventoryStarted(PlayerInventory inventory)
        {
            if (_catalog && _catalog.items.Length > 0) inventory.StartCoroutine(Equip(inventory));
        }

        private static IEnumerator Equip(PlayerInventory inventory)
        {
            yield return null; // the player object has to reach the clients before an item can point at it
            NetworkConnectionToClient conn = inventory.connectionToClient;
            if (conn == null) yield break;

            if (Store.Join(conn, out List<SavedItem> kept))
            {
                // The starting gift is a stone, never another travelling item.
                List<int> stones = Enumerable.Range(0, _catalog.items.Length).Where(i => _catalog.items[i] is MagicStone).ToList();
                if (stones.Count > 0) Give(inventory, new SavedItem { slot = 0, kind = stones[Random.Range(0, stones.Count)] }, false);
                yield break;
            }

            foreach (SavedItem saved in kept) Give(inventory, saved, true);
        }

        private static void Give(PlayerInventory inventory, SavedItem saved, bool restore)
        {
            Item item = ServerSpawn(saved.kind, inventory.transform.position);
            if (!item) return;

            if (restore && item is ITravellingItem travelling) travelling.ServerLoad(saved);
            item.ServerGiveTo(inventory, saved.slot);
        }

        private static void Save()
        {
            if (!_catalog) return;

            foreach (NetworkConnectionToClient conn in NetworkServer.connections.Values)
            {
                if (!conn.identity) continue; // still loading: keep what was saved
                var inventory = conn.identity.GetComponentInChildren<PlayerInventory>();
                if (!inventory) continue;

                var kept = new List<SavedItem>();
                for (int i = 0; i < SlotRules.Count; i++)
                {
                    Item item = inventory.ItemIn(i);
                    if (!item || !(item is ITravellingItem travelling)) continue;

                    var saved = new SavedItem { slot = i, kind = _catalog.KindOf(item) };
                    travelling.ServerSave(ref saved);
                    kept.Add(saved);
                }

                Store.Save(conn, kept);
            }
        }

        private static void Forget(NetworkConnectionToClient conn) => Store.Forget(conn);
    }
}
