// Ritual feature: the round itself (one per map). The server calls ServerBegin; clients read the synced state.
// Extend: subscribe to ServerFinished for what happens after a round; goals live in RitualRules.Evaluate.
using System;
using System.Collections.Generic;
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
        [SyncVar] private bool _succeeded;
        [SyncVar] private int _sidesDone;
        [SyncVar] private int _sidesTotal;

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
            _endTime = NetworkTime.time + Settings.durationSeconds;
            _succeeded = false;
            _running = true;
        }

        /// <summary>Server: mana from a burnt object. Ignored while no round runs.</summary>
        [Server]
        public void ServerAddMana(int amount)
        {
            if (_running && amount > 0) _mana += amount;
        }

        [ServerCallback]
        private void Update()
        {
            if (!_running) return;

            int done = 0;
            foreach (SideCircle side in _sides)
                if (side && side.IsComplete) done++;
            _sidesDone = done;

            RitualOutcome outcome = RitualRules.Evaluate(_mana, _manaQuota, done, _sidesTotal, _endTime - NetworkTime.time);
            if (outcome == RitualOutcome.Running) return;

            _running = false;
            _succeeded = outcome == RitualOutcome.Success;
            ServerFinished?.Invoke(_succeeded);
        }
    }
}
