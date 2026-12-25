// Glue of the mansion map: starts the ritual round once the map is loaded, pays the surplus mana into the team wallet and hands
// the result to the expedition; NPCs hear magic stones. So these modules do not know each other. Server only; one per scene, placed by MansionSceneBuilder.
using FriendSloppy.Features.Expedition;
using FriendSloppy.Features.MagicStones;
using FriendSloppy.Features.Npc;
using FriendSloppy.Features.Ritual;
using FriendSloppy.Features.Shop;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Samples.Mansion
{
    public class MansionRitual : MonoBehaviour
    {
        [Tooltip("Mana quota when the map is opened without an expedition.")]
        [SerializeField] private int defaultQuota = 105;
        [SerializeField] private int minSideCircles = 1;
        [SerializeField] private int maxSideCircles = 3;

        private const float MaxQuotaShare = 0.75f; // of the mana lying in the map, so a grown quota stays reachable

        private bool _begun;

        private void OnEnable()
        {
            RitualManager.ServerFinished += OnFinished;
            MagicStone.ServerUsed += OnStoneUsed;
        }

        private void OnDisable()
        {
            RitualManager.ServerFinished -= OnFinished;
            MagicStone.ServerUsed -= OnStoneUsed;
        }

        private static void OnStoneUsed(Vector3 position) => NpcNoise.ServerEmit(position, NoiseKind.Stone);

        private static void OnFinished(bool success)
        {
            RitualManager ritual = RitualManager.Instance;
            if (success && ritual) TeamShop.ServerPay(ritual.SurplusMoney);
            ExpeditionSession.ReportResult(success);
        }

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
