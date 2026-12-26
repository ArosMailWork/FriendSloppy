// Ritual feature: the round itself (one per map). The server calls ServerBegin; clients read the synced state.
// Extend: subscribe to ServerFinished for what happens after a round; goals live in RitualRules.Evaluate.
using System;
using System.Collections.Generic;
using System.Linq;
using FriendSloppy.PlayerFeatures;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.Ritual
{
    public class RitualManager : NetworkBehaviour
    {
        [SerializeField] private RitualSettings settings;

        [SyncVar] private int _mana;
        [SyncVar] private int _manaQuota;
        [SyncVar] private double _endTime;
        [SyncVar] private bool _running;
        [SyncVar] private bool _ready;
        [SyncVar] private bool _succeeded;
        [SyncVar] private int _sidesDone;
        [SyncVar] private int _sidesTotal;
        [SyncVar] private int _sacrificesNeeded;
        [SyncVar] private int _sacrificesGiven;

        private const float ActCheckInterval = 0.5f; // server: "is anybody left who can act?"
        private float _nextActCheck;

        private readonly List<SideCircle> _sides = new List<SideCircle>(); // server: the circles of this round

        /// <summary>Server: raised once when a round ends; true = success.</summary>
        public static event Action<bool> ServerFinished;

        /// <summary>The manager of the loaded map, or null.</summary>
        public static RitualManager Instance { get; private set; }

        public RitualSettings Settings => RitualSettings.Or(settings);
        public int Mana => _mana;
        public int ManaQuota => _manaQuota;
        /// <summary>NetworkTime.time at which the round times out.</summary>
        public double EndTime => _endTime;
        public double TimeLeft => Math.Max(0d, _endTime - NetworkTime.time);
        public bool Running => _running;
        public bool Succeeded => _succeeded;
        public int SideCirclesDone => _sidesDone;
        public int SideCirclesTotal => _sidesTotal;
        public int SacrificesNeeded => _sacrificesNeeded;
        public int SacrificesLeft => Math.Max(0, _sacrificesNeeded - _sacrificesGiven);
        public RitualStage Stage =>
            RitualRules.Stage(_mana, _manaQuota, _sidesDone, _sidesTotal, _sacrificesGiven, _sacrificesNeeded);
        /// <summary>The steps of the round with their current state, for the HUD. Builds a new list: call on changes.</summary>
        public ChecklistRow[] Checklist() =>
            RitualRules.Checklist(_mana, _manaQuota, _sidesDone, _sidesTotal, _sacrificesGiven, _sacrificesNeeded);
        /// <summary>The round can be finished now (quota, circles and sacrifices done).</summary>
        public bool Ready => _running && _ready;
        public int Surplus => Math.Max(0, _mana - _manaQuota);
        /// <summary>Team money the surplus is worth; paid by whoever listens to ServerFinished.</summary>
        public int SurplusMoney => RitualRules.Reward(_mana, _manaQuota, Settings.moneyPerSurplusMana);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() // domain reload is off in Play mode
        {
            ServerFinished = null;
            Instance = null;
        }

        private void OnEnable() => Instance = this;

        private void OnDisable()
        {
            if (Instance == this) Instance = null;
        }

        public override void OnStartServer()
        {
            _running = false;
            _sides.Clear();
        }

        /// <summary>Server: start a round. Call after the map's scene objects are spawned.</summary>
        [Server]
        public void ServerBegin(int manaQuota, int sideCircleCount)
        {
            // Sorted by netId only to make the list independent of the search order; the pick itself is random.
            SideCircle[] spots = FindObjectsByType<SideCircle>(FindObjectsSortMode.None);
            Array.Sort(spots, (a, b) => a.netId.CompareTo(b.netId));

            foreach (SideCircle spot in spots) spot.ServerSetActive(false);
            _sides.Clear();
            int count = RitualRules.ClampSideCount(sideCircleCount, spots.Length);
            foreach (int i in RitualRules.PickIndices(count, spots.Length, new System.Random()))
            {
                spots[i].ServerSetActive(true);
                _sides.Add(spots[i]);
            }

            if (count == 0) Debug.LogWarning("[Ritual] No SideCircle in the map: only the mana quota counts.");

            _mana = 0;
            _manaQuota = Mathf.Max(0, manaQuota);
            _sidesDone = 0;
            _sidesTotal = count;
            _sacrificesGiven = 0;
            _sacrificesNeeded = RitualRules.PickSacrifices(Settings.sacrificesMin, Settings.sacrificesMax, new System.Random());
            foreach (NetworkConnectionToClient connection in NetworkServer.connections.Values)
                if (connection.identity && connection.identity.TryGetComponent(out SacrificablePlayer player)) player.ServerRestore();
            _endTime = NetworkTime.time + Settings.durationSeconds;
            _succeeded = false;
            _ready = false;
            _running = true;
        }

        /// <summary>Server: mana from a burnt object. Ignored while no round runs.</summary>
        [Server]
        public void ServerAddMana(int amount)
        {
            if (_running && amount > 0) _mana += amount;
        }

        /// <summary>Server: take mana away (e.g. to power something). False = no round runs or not enough mana.</summary>
        [Server]
        public bool ServerTrySpendMana(int amount)
        {
            if (!_running || !RitualRules.CanSpend(_mana, amount)) return false;

            _mana -= amount;
            RefreshReady();
            return true;
        }

        /// <summary>Server: give a living being to the ritual (the caller checks that it may be taken). False = not the
        /// sacrifice stage. If that left nobody able to press finish, the round succeeds at once.</summary>
        [Server]
        public bool ServerTrySacrifice(ISacrificable target)
        {
            if (!_running) return false;

            RefreshReady();
            if (Stage != RitualStage.Sacrifice) return false;

            _sacrificesGiven++;
            _mana += target.SacrificeMana;
            target.ServerSacrifice();
            RefreshReady();
            if (_ready && !AnyoneCanAct()) End(true);
            return true;
        }

        /// <summary>Server: end a ready round with success. False = not ready or too late.</summary>
        [Server]
        public bool ServerTryFinish()
        {
            if (!_running) return false;

            RefreshReady();
            if (RitualRules.Evaluate(_ready, true, _endTime - NetworkTime.time) != RitualOutcome.Success) return false;

            End(true);
            return true;
        }

        /// <summary>Server: lose the running round at once (e.g. everybody caught).</summary>
        [Server]
        public void ServerFail()
        {
            if (_running) End(false);
        }

        [ServerCallback]
        private void Update()
        {
            if (!_running) return;

            RefreshReady();
            if (RitualRules.Evaluate(_ready, false, _endTime - NetworkTime.time) == RitualOutcome.Failure) End(false);
            else if (Time.time >= _nextActCheck)
            {
                _nextActCheck = Time.time + ActCheckInterval;
                if (!AnyoneCanAct()) ServerFail();
            }
        }

        private static bool AnyoneCanAct() => RitualRules.AnyCanAct(NetworkServer.connections.Values.Select(c =>
            !c.identity || PlayerActivity.CanAct(c.identity.gameObject)));

        // Server only.
        private void RefreshReady()
        {
            int done = 0;
            foreach (SideCircle side in _sides)
                if (side && side.IsComplete) done++;
            _sidesDone = done;
            _ready = Stage == RitualStage.Ready;
        }

        private void End(bool success)
        {
            _running = false;
            _succeeded = success;
            ServerFinished?.Invoke(success);
        }
    }
}
