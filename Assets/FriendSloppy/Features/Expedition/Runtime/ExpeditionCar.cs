// The car: E = get in / get out (ready flag per connection, the player keeps walking). When every connected player is in,
// a countdown runs and the server travels to the selected map. Extend: departure effects go where TryTravel is called.
using System.Collections.Generic;
using System.Linq;
using FriendSloppy.Features.Interact;
using FriendSloppy.PlayerFeatures;
using Mirror;
using TMPro;
using UnityEngine;

namespace FriendSloppy.Features.Expedition
{
    public class ExpeditionCar : InteractableBase
    {
        private const float UseDistance = 5f; // metres the server accepts, from the car centre

        [Tooltip("Seconds between everybody being in and the departure.")]
        [SerializeField] private float countdownSeconds = 3f;
        [SerializeField] private TMP_Text sign;

        [SyncVar] private int _readyCount;
        [SyncVar] private int _playerCount;
        [SyncVar] private int _secondsLeft;  // 0 = not counting
        [SyncVar] private bool _mapMissing;

        private readonly HashSet<int> _ready = new HashSet<int>(); // server: connection ids
        private readonly Countdown _countdown = new Countdown();

        public override bool ClicksOnPress => true;

        public override void OnStartClient()
        {
            // The hover outline takes every child renderer that is active when it is created: keep the text out of it.
            if (sign != null) sign.gameObject.SetActive(false);
            base.OnStartClient();
            if (sign != null) sign.gameObject.SetActive(true);
        }

        [Server]
        public override void ServerOnInteract(PlayerInteract playerInteract)
        {
            if (!IsPlayerInRange(playerInteract, transform.position, UseDistance)) return;

            NetworkConnectionToClient conn = playerInteract.connectionToClient;
            bool getIn = !_ready.Remove(conn.connectionId);
            if (getIn) _ready.Add(conn.connectionId);
            TargetPrompt(conn, getIn);
        }

        [TargetRpc]
        private void TargetPrompt(NetworkConnectionToClient target, bool inside) =>
            TooltipMessage = inside ? "[E] Get out" : "[E] Get in";

        private void Update()
        {
            if (isServer) ServerTick();
            if (isClient) ShowSign();
        }

        private void ServerTick()
        {
            // Polling: players who left drop out, players still loading count as not ready.
            // Players out of play (IOutOfPlay) are neither counted nor ready.
            _ready.RemoveWhere(id => !NetworkServer.connections.ContainsKey(id));
            (_readyCount, _playerCount) = ExpeditionRules.Count(NetworkServer.connections.Keys,
                id => OutOfPlay.Is(NetworkServer.connections[id].identity), _ready.Contains);

            bool allReady = ExpeditionRules.AllReady(_readyCount, _playerCount);
            _mapMissing = allReady && !ExpeditionSession.IsAvailable(ExpeditionSession.SelectedMap);

            bool depart = _countdown.Tick(allReady && !_mapMissing && !ExpeditionSession.OnExpedition, Time.deltaTime, countdownSeconds);
            _secondsLeft = _countdown.Running ? Mathf.CeilToInt(_countdown.Remaining) : 0;
            if (depart && ExpeditionSession.TryTravel()) _ready.Clear();
        }

        private void ShowSign()
        {
            if (sign == null) return;

            string text = _mapMissing ? "Map not available.\nPick another one on the board."
                : _secondsLeft > 0 ? $"Leaving in {_secondsLeft}"
                : $"{_readyCount}/{_playerCount} ready";
            if (sign.text != text) sign.text = text;

            Camera view = Camera.main; // turn the sign to the viewer
            if (view != null) sign.transform.rotation = Quaternion.LookRotation(sign.transform.position - view.transform.position);
        }
    }
}
