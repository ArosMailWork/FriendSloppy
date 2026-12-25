// The truck: nothing to press. The server watches who stands in the cargo bed; when every player in play is in, a countdown
// runs and the server travels to the selected map. Stepping out cancels it. Extend: departure effects go where TryTravel is called.
using FriendSloppy.PlayerFeatures;
using Mirror;
using TMPro;
using UnityEngine;

namespace FriendSloppy.Features.Expedition
{
    public class ExpeditionCar : NetworkBehaviour
    {
        [Tooltip("Seconds between everybody being in and the departure.")]
        [SerializeField] private float countdownSeconds = 3f;
        [Tooltip("Centre of the boarding space, local to the truck.")]
        [SerializeField] private Vector3 zoneCenter;
        [Tooltip("Size of the boarding space: a player counts while their pivot is inside.")]
        [SerializeField] private Vector3 zoneSize;
        [SerializeField] private TMP_Text sign;

        [SyncVar] private int _readyCount;
        [SyncVar] private int _playerCount;
        [SyncVar] private int _secondsLeft;  // 0 = not counting
        [SyncVar] private bool _mapMissing;

        private readonly Countdown _countdown = new Countdown();

        private void Update()
        {
            if (isServer) ServerTick();
            if (isClient) ShowSign();
        }

        private void ServerTick()
        {
            // Players out of play (IOutOfPlay) are not counted; players still loading count as not inside.
            (_readyCount, _playerCount) = ExpeditionRules.Count(NetworkServer.connections.Values,
                connection => OutOfPlay.Is(connection.identity), IsAboard);

            bool allReady = ExpeditionRules.AllReady(_readyCount, _playerCount);
            _mapMissing = allReady && !ExpeditionSession.IsAvailable(ExpeditionSession.SelectedMap);

            bool depart = _countdown.Tick(allReady && !_mapMissing && !ExpeditionSession.OnExpedition, Time.deltaTime, countdownSeconds);
            _secondsLeft = _countdown.Running ? Mathf.CeilToInt(_countdown.Remaining) : 0;
            if (depart) ExpeditionSession.TryTravel();
        }

        private bool IsAboard(NetworkConnectionToClient connection) =>
            connection.identity && new Bounds(zoneCenter, zoneSize)
                .Contains(transform.InverseTransformPoint(connection.identity.transform.position));

        private void ShowSign()
        {
            if (sign == null) return;

            string text = _mapMissing ? "Map not available.\nPick another one on the board."
                : _secondsLeft > 0 ? $"Leaving in {_secondsLeft}"
                : $"Get in the truck\n{_readyCount}/{_playerCount}";
            if (sign.text != text) sign.text = text;

            Camera view = Camera.main; // turn the sign to the viewer
            if (view != null) sign.transform.rotation = Quaternion.LookRotation(sign.transform.position - view.transform.position);
        }
    }
}
