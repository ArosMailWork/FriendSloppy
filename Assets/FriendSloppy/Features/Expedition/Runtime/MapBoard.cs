// The board next to the car: the host presses E to pick the next map; name, description and quota are synced to everyone.
// Extend: more lines on the board go into Refresh.
using FriendSloppy.Features.Interact;
using Mirror;
using TMPro;
using UnityEngine;

namespace FriendSloppy.Features.Expedition
{
    public class MapBoard : InteractableBase
    {
        private const float UseDistance = 5f;   // metres the server accepts
        private const float NoticeSeconds = 2f; // how long "only the host" stays on the board

        [SerializeField] private MapCatalog catalog;
        [SerializeField] private TMP_Text text;

        [SyncVar] private int _mapIndex;
        [SyncVar] private int _quota;

        private float _noticeUntil;

        public override bool ClicksOnPress => true;

        public override void OnStartServer()
        {
            ExpeditionSession.Catalog = catalog;
            Publish();
        }

        public override void OnStartClient()
        {
            // The hover outline takes every child renderer that is active when it is created: keep the text out of it.
            if (text != null) text.gameObject.SetActive(false);
            base.OnStartClient();
            if (text != null) text.gameObject.SetActive(true);
        }

        [Server]
        public override void ServerOnInteract(PlayerInteract playerInteract)
        {
            if (!IsPlayerInRange(playerInteract, transform.position, UseDistance)) return;

            if (playerInteract.connectionToClient != NetworkServer.localConnection)
            {
                TargetOnlyHost(playerInteract.connectionToClient);
                return;
            }

            ExpeditionSession.NextMap();
            Publish();
        }

        private void Publish()
        {
            _mapIndex = ExpeditionSession.MapIndex;
            _quota = ExpeditionSession.CurrentQuota;
        }

        [TargetRpc]
        private void TargetOnlyHost(NetworkConnectionToClient target) => _noticeUntil = Time.time + NoticeSeconds;

        private void Update()
        {
            if (isClient && text != null) Refresh();
        }

        private void Refresh()
        {
            string line = "No maps";
            if (catalog != null && _mapIndex < catalog.maps.Count)
            {
                MapCatalog.Entry map = catalog.maps[_mapIndex];
                string footer = Time.time < _noticeUntil ? "Only the host can choose"
                    : ExpeditionSession.IsAvailable(map) ? "Host: [E] next map"
                    : "This map is not in the game yet. Host: [E] next map";
                line = $"<b>{map.displayName}</b>\n{map.description}\nQuota: {_quota} mana\n<size=70%>{footer}</size>";
            }

            if (text.text != line) text.text = line;
        }
    }
}
