// Glue of the mansion map: starts the ritual round once the map is loaded and hands its result to the expedition,
// so neither module knows the other. Server only; one per scene, placed by MansionSceneBuilder.
using FriendSloppy.Features.Expedition;
using FriendSloppy.Features.Ritual;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Samples.Mansion
{
    public class MansionRitual : MonoBehaviour
    {
        [Tooltip("Mana quota when the map is opened without an expedition.")]
        [SerializeField] private int defaultQuota = 60;
        [SerializeField] private int minSideCircles = 1;
        [SerializeField] private int maxSideCircles = 3;

        private const float MaxQuotaShare = 0.75f; // of the mana lying in the map, so a grown quota stays reachable

        private bool _begun;

        private void OnEnable() => RitualManager.ServerFinished += ExpeditionSession.ReportResult;

        private void OnDisable() => RitualManager.ServerFinished -= ExpeditionSession.ReportResult;

        /// <summary>The quota limited to a share of the mana in the map; a map without valued props is not limited.</summary>
        public static int CapQuota(int quota, int availableMana) =>
            availableMana > 0 ? Mathf.Min(quota, Mathf.FloorToInt(availableMana * MaxQuotaShare)) : quota;

        private void Update()
        {
            if (_begun || !NetworkServer.active || NetworkServer.isLoadingScene) return;

            RitualManager ritual = RitualManager.Instance;
            if (ritual == null || !ritual.isServer) return; // isServer = the scene objects are spawned

            _begun = true;
            int quota = ExpeditionSession.OnExpedition ? ExpeditionSession.CurrentQuota : defaultQuota;
            int available = 0;
            foreach (ManaValue value in FindObjectsByType<ManaValue>(FindObjectsSortMode.None)) available += value.mana;

            ritual.ServerBegin(CapQuota(quota, available), Random.Range(minSideCircles, maxSideCircles + 1));
        }
    }
}
