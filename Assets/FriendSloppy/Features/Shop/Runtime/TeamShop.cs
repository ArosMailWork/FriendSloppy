// The team shop (server authoritative): one shared wallet; goods thrown into the basket are bought with the buy button and
// unlock for the whole team; the refresh button puts other items on the shelf. Rewards pay with ServerPay (works without a shop).
// Add an item = add it to the cosmetic catalogue. Prices: ShopSettings. Remove: delete Features/Shop and the builder line.
using System.Collections.Generic;
using System.Linq;
using FriendSloppy.Audio;
using FriendSloppy.Features.Cosmetics;
using FriendSloppy.Game;
using FriendSloppy.Networking;
using Mirror;
using TMPro;
using UnityEngine;

namespace FriendSloppy.Features.Shop
{
    public class TeamShop : NetworkBehaviour
    {
        [SerializeField] private CosmeticCatalog catalog;
        [SerializeField] private ShopSettings settings = new ShopSettings();
        [SerializeField] private ShopGood[] goods;
        [SerializeField] private Transform basket;        // centre of the drop zone
        [SerializeField] private Vector3 basketSize = new Vector3(1.2f, 1f, 1f);
        [SerializeField] private TMP_Text sign;
        [SerializeField] private TMP_Text refreshLabel;   // on the refresh button: shows the price

        private const string SaveKey = "shop.team";

        [System.Serializable]
        private class Save
        {
            public int money;
            public List<string> unlocked;
        }

        [SyncVar] private int _money;
        private readonly SyncList<string> _unlocked = new SyncList<string>();
        private readonly System.Random _random = new System.Random();

        private int? _keptMoney; // while test money is on, the saved wallet stays what it was

        public static TeamShop Instance { get; private set; }

        // The wallet of the running session: the shop is a scene object and is reloaded after every trip.
        private static Save s_sessionSave;
        private static int s_session;
        private static int? s_keptMoney;   // _keptMoney of the last shop, for saving without one
        private static bool s_saveProgress;
        private static int s_pendingPay;   // paid before any shop of this session started
        private static int s_pendingSession;

        // Domain reload is disabled in Play mode.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_sessionSave = null;
            s_pendingPay = 0;
        }

        public int Money => _money;
        public CosmeticCatalog Catalog => catalog;
        public int PriceOf(string id) => settings.PriceOf(id);

        public bool IsUnlocked(string id) => ShopLedger.Owned(id, settings, _unlocked);

        private void Awake()
        {
            Instance = this;
            PlayerCosmetics.UnlockRule = IsUnlocked;
            if (refreshLabel != null) refreshLabel.text = $"REFRESH ${settings.refreshCost}";
        }

        private void OnDestroy()
        {
            if (Instance != this) return;

            Instance = null;
            PlayerCosmetics.UnlockRule = null;
        }

        public override void OnStartServer()
        {
            _unlocked.Clear();
            Save save = settings.saveProgress ? JsonUtility.FromJson<Save>(PlayerPrefs.GetString(SaveKey, "")) : null;
            Save session = s_session == FriendSloppyNetworkManager.ServerSession ? s_sessionSave : null;
            List<string> unlocked = session != null ? session.unlocked : save?.unlocked;
            if (unlocked != null) _unlocked.AddRange(unlocked);

            // A serialized value of a scene object: readable whatever starts first (it may still be inactive).
            var game = FindAnyObjectByType<GameManager>(FindObjectsInactive.Include);
            int test = game != null ? game.StartMoney : 0;
            _money = session?.money ?? ShopLedger.StartMoney(test, save?.money, settings.startMoney);
            _keptMoney = test > 0 ? save?.money ?? settings.startMoney : (int?)null;

            Remember(); // a map without a shop can pay into this session
            if (s_pendingPay > 0 && s_pendingSession == FriendSloppyNetworkManager.ServerSession) AddMoney(s_pendingPay);
            s_pendingPay = 0;

            Restock();
        }

        public override void OnStartClient()
        {
            _unlocked.OnChange += OnUnlockedChanged;
            PlayerCosmetics.NotifyUnlocksChanged();
        }

        public override void OnStopClient() => _unlocked.OnChange -= OnUnlockedChanged;

        private void OnUnlockedChanged(SyncList<string>.Operation _, int __, string ___) => PlayerCosmetics.NotifyUnlocksChanged();

        [Server]
        public void AddMoney(int amount)
        {
            _money = Mathf.Max(0, _money + amount);
            Store();
        }

        /// <summary>Server: the running session's money, also in a scene without a shop.</summary>
        public static int ServerWallet
        {
            get
            {
                int session = FriendSloppyNetworkManager.ServerSession;
                return ShopLedger.Wallet(
                    Instance != null && Instance.isServer ? Instance._money : (int?)null,
                    s_session == session ? s_sessionSave?.money : null,
                    s_pendingSession == session ? s_pendingPay : 0);
            }
        }

        /// <summary>Server: add reward money to the running session, also in a scene without a shop.</summary>
        public static void ServerPay(int amount)
        {
            if (!NetworkServer.active || amount <= 0) return;

            if (Instance != null)
            {
                Instance.AddMoney(amount);
                return;
            }

            int session = FriendSloppyNetworkManager.ServerSession;
            if (s_sessionSave != null && s_session == session)
            {
                s_sessionSave.money += amount;
                WriteSave();
                return;
            }

            // No shop yet in this session: the first one adds it (and saves).
            if (s_pendingSession != session) s_pendingPay = 0;
            s_pendingSession = session;
            s_pendingPay += amount;
        }

        /// <summary>Server: pay from the team wallet (other counters, e.g. the stone stand). False = not enough, nothing taken.</summary>
        [Server]
        public bool ServerTrySpend(int amount)
        {
            if (amount > _money)
            {
                RpcSound(GameSfx.ShopDeny);
                return false;
            }

            _money -= amount;
            Store();
            RpcSound(GameSfx.ShopBuy);
            return true;
        }

        [Server]
        public void Buy()
        {
            List<ShopGood> chosen = InBasket();
            int total = ShopLedger.Total(chosen.Select(g => g.ItemId), settings, _unlocked);
            if (chosen.Count == 0 || total > _money)
            {
                RpcSound(GameSfx.ShopDeny);
                return;
            }

            _money -= total;
            foreach (ShopGood good in chosen)
            {
                if (!IsUnlocked(good.ItemId)) _unlocked.Add(good.ItemId);
                good.ServerPut(""); // gone until the next refresh
            }

            Store();
            RpcSound(GameSfx.ShopBuy);
        }

        [Server]
        public void Refresh()
        {
            if (_money < settings.refreshCost)
            {
                RpcSound(GameSfx.ShopDeny);
                return;
            }

            _money -= settings.refreshCost;
            Restock();
            Store();
            RpcSound(GameSfx.ShopRefresh);
        }

        // Goods somebody is carrying stay as they are.
        [Server]
        private void Restock()
        {
            var kept = goods.Where(g => g.IsHeld).Select(g => g.ItemId).ToList();
            List<string> stock = ShopLedger.PickStock(catalog.items.Where(i => i != null && !kept.Contains(i.id)).Select(i => i.id),
                settings, _unlocked, goods.Length, _random);
            int next = 0;
            foreach (ShopGood good in goods)
                if (!good.IsHeld) good.ServerPut(next < stock.Count ? stock[next++] : "");
        }

        // A carried box does not count: it has to be dropped or thrown in.
        private List<ShopGood> InBasket() => goods.Where(g => g.ItemId.Length > 0 && !g.IsHeld && Inside(g.transform.position)).ToList();

        private bool Inside(Vector3 point)
        {
            Vector3 local = basket.InverseTransformPoint(point);
            return Mathf.Abs(local.x) <= basketSize.x * 0.5f && Mathf.Abs(local.y) <= basketSize.y * 0.5f
                && Mathf.Abs(local.z) <= basketSize.z * 0.5f;
        }

        private void Store()
        {
            Remember();
            WriteSave();
        }

        private void Remember()
        {
            s_session = FriendSloppyNetworkManager.ServerSession;
            s_sessionSave = new Save { money = _money, unlocked = _unlocked.ToList() };
            s_keptMoney = _keptMoney;
            s_saveProgress = settings.saveProgress;
        }

        private static void WriteSave()
        {
            if (!s_saveProgress) return;

            var save = new Save { money = s_keptMoney ?? s_sessionSave.money, unlocked = s_sessionSave.unlocked };
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(save));
            PlayerPrefs.Save();
        }

        [ClientRpc]
        private void RpcSound(string sound) => GameSfx.Play(sound, basket.position);

        private void Update()
        {
            if (!isClient || sign == null) return;

            int total = ShopLedger.Total(InBasket().Select(g => g.ItemId), settings, _unlocked);
            string text = $"Team money ${_money}\nBasket ${total}";
            if (sign.text != text) sign.text = text;
        }
    }
}
