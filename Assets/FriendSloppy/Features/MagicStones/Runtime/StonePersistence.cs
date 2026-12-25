// MagicStones feature (server): a player who joins a session gets one random stone in slot 1; stones (durability, cooldown, slot)
// travel with the player across scene changes. Keyed by the connection object, which lives exactly as long as the player is in
// this session. Hooks itself up: nothing to place in a scene. Remove with the module.
using System.Collections;
using System.Collections.Generic;
using FriendSloppy.Features.HandItems;
using FriendSloppy.Networking;
using Mirror;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FriendSloppy.Features.MagicStones
{
    public static class StonePersistence
    {
        private static readonly StoneStore<NetworkConnectionToClient> Store = new StoneStore<NetworkConnectionToClient>();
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
        public static MagicStone ServerSpawn(int kind, Vector3 position)
        {
            if (!_catalog || kind < 0 || kind >= _catalog.stones.Length) return null;

            MagicStone stone = Object.Instantiate(_catalog.stones[kind], position, Quaternion.identity);
            NetworkServer.Spawn(stone.gameObject);
            return stone;
        }

        // Clients can only create spawned objects whose prefab the NetworkManager knows, also the menu's one.
        private static void RegisterPrefabs(Scene scene, LoadSceneMode mode)
        {
            NetworkManager manager = NetworkManager.singleton;
            if (!manager || !_catalog) return;

            foreach (MagicStone stone in _catalog.stones)
                if (stone && !manager.spawnPrefabs.Contains(stone.gameObject)) manager.spawnPrefabs.Add(stone.gameObject);
        }

        private static void OnInventoryStarted(PlayerInventory inventory)
        {
            if (_catalog && _catalog.stones.Length > 0) inventory.StartCoroutine(Equip(inventory));
        }

        private static IEnumerator Equip(PlayerInventory inventory)
        {
            yield return null; // the player object has to reach the clients before an item can point at it
            NetworkConnectionToClient conn = inventory.connectionToClient;
            if (conn == null) yield break;

            if (Store.Join(conn, out List<SavedStone> kept))
            {
                Give(inventory, new SavedStone { slot = 0, kind = Random.Range(0, _catalog.stones.Length) }, false);
                yield break;
            }

            foreach (SavedStone saved in kept) Give(inventory, saved, true);
        }

        private static void Give(PlayerInventory inventory, SavedStone saved, bool restore)
        {
            MagicStone stone = ServerSpawn(saved.kind, inventory.transform.position);
            if (!stone) return;

            if (restore) stone.ServerLoad(saved);
            stone.ServerGiveTo(inventory, saved.slot);
        }

        private static void Save()
        {
            if (!_catalog) return;

            foreach (NetworkConnectionToClient conn in NetworkServer.connections.Values)
            {
                if (!conn.identity) continue; // still loading: keep what was saved
                var inventory = conn.identity.GetComponentInChildren<PlayerInventory>();
                if (!inventory) continue;

                var stones = new List<SavedStone>();
                for (int i = 0; i < SlotRules.Count; i++)
                {
                    if (!(inventory.ItemIn(i) is MagicStone stone) || !stone) continue;

                    var saved = new SavedStone { slot = i, kind = _catalog.KindOf(stone) };
                    stone.ServerSave(ref saved);
                    stones.Add(saved);
                }

                Store.Save(conn, stones);
            }
        }

        private static void Forget(NetworkConnectionToClient conn) => Store.Forget(conn);
    }
}
