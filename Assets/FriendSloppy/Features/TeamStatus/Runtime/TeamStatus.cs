// TeamStatus feature: team money (top left) and DAY (top right) for everybody. The server owns both values (shop wallet and
// expedition are server statics); this scene object syncs them, late joiners included. The canvas is its child
// (TeamStatusBuilder). Extend: add a SyncVar, fill it in ServerRead, show it in Show.
using FriendSloppy.Features.Expedition;
using FriendSloppy.Features.Shop;
using Mirror;
using TMPro;
using UnityEngine;

namespace FriendSloppy.Features.TeamStatus
{
    public class TeamStatus : NetworkBehaviour
    {
        [SerializeField] private TMP_Text moneyText;
        [SerializeField] private TMP_Text dayText;

        [SyncVar] private int _money;
        [SyncVar] private int _day;

        private int _shownMoney = -1, _shownDay = -1;

        // The day is read once per scene: a won round raises it while the result is still shown, and the HUD should
        // only change when the team is back in the waiting room (which spawns its own TeamStatus).
        public override void OnStartServer()
        {
            _day = ExpeditionRules.Day(ExpeditionSession.QuotaLevel);
            ServerRead();
        }

        private void Update()
        {
            if (isServer) ServerRead();
            if (isClient) Show();
        }

        private void ServerRead()
        {
            _money = TeamShop.ServerWallet;
        }

        private void Show()
        {
            if (_money != _shownMoney)
            {
                _shownMoney = _money;
                moneyText.text = _money.ToString();
            }

            if (_day != _shownDay)
            {
                _shownDay = _day;
                dayText.text = $"DAY {_day}";
            }
        }
    }
}
