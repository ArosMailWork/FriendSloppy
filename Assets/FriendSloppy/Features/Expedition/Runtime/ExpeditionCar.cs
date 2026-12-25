// The truck: nothing to press. The server watches who stands in the cargo bed; when every player in play is in, a countdown
// runs (red, on both signs) and the server travels to the selected map. Stepping out cancels it. Extend: departure effects go where TryTravel is called.
using FriendSloppy.Audio;
using FriendSloppy.PlayerFeatures;
using Mirror;
using TMPro;
using UnityEngine;

namespace FriendSloppy.Features.Expedition
{
    public class ExpeditionCar : NetworkBehaviour
    {
        [Tooltip("Seconds of the red countdown between everybody being in and the departure.")]
        [SerializeField] private float departSeconds = 5f;
        [Tooltip("Centre of the boarding space, local to the truck.")]
        [SerializeField] private Vector3 zoneCenter;
        [Tooltip("Size of the boarding space: a player counts while their pivot is inside.")]
        [SerializeField] private Vector3 zoneSize;
        [Tooltip("Outer sign above the rear, turns to the viewer.")]
        [SerializeField] private TMP_Text sign;
        [Tooltip("Sign on the inner front wall of the cargo bed, fixed.")]
        [SerializeField] private TMP_Text insideSign;

        [SyncVar] private int _readyCount;
        [SyncVar] private int _playerCount;
        [SyncVar] private double _departAt;  // server time (NetworkTime) of the departure, 0 = not counting
        [SyncVar] private bool _mapMissing;

        private readonly Countdown _countdown = new Countdown();
        private int _shownSeconds;

        private void Update()
        {
            if (isServer) ServerTick();
            if (isClient) ShowSign();
        }

        private void ServerTick()
        {
            if (ExpeditionSession.OnExpedition) return; // leaving: the signs keep the last number

            // Players out of play (IOutOfPlay) are not counted; players still loading count as not inside.
            (_readyCount, _playerCount) = ExpeditionRules.Count(NetworkServer.connections.Values,
                connection => OutOfPlay.Is(connection.identity), IsAboard);

            bool allReady = ExpeditionRules.AllReady(_readyCount, _playerCount);
            _mapMissing = allReady && !ExpeditionSession.IsAvailable(ExpeditionSession.SelectedMap);

            bool depart = _countdown.Tick(allReady && !_mapMissing, Time.deltaTime, departSeconds);
            if (depart) ExpeditionSession.TryTravel();
            else if (!_countdown.Running) _departAt = 0d;
            else if (_departAt == 0d) _departAt = NetworkTime.time + _countdown.Remaining;
        }

        private bool IsAboard(NetworkConnectionToClient connection) =>
            connection.identity && new Bounds(zoneCenter, zoneSize)
                .Contains(transform.InverseTransformPoint(connection.identity.transform.position));

        private void ShowSign()
        {
            int seconds = ExpeditionRules.SecondsLeft(_departAt, NetworkTime.time);
            if (seconds != _shownSeconds)
            {
                _shownSeconds = seconds;
                if (seconds > 0) GameSfx.Play(GameSfx.ButtonPress, transform.TransformPoint(zoneCenter));
            }

            string text = ExpeditionRules.SignText(_readyCount, _playerCount, seconds, _mapMissing);
            SetText(sign, text);
            SetText(insideSign, text);

            Camera view = Camera.main; // turn the outer sign to the viewer
            if (sign != null && view != null)
                sign.transform.rotation = Quaternion.LookRotation(sign.transform.position - view.transform.position);
        }

        private static void SetText(TMP_Text target, string text)
        {
            if (target != null && target.text != text) target.text = text;
        }
    }
}
