// Server-side expedition state that survives scene changes; reset by every new host session. A round module calls
// ReportResult once; cutscenes for a failed round go into FailureCutscene.
using System.Collections;
using FriendSloppy.Game;
using FriendSloppy.Networking;
using Mirror;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FriendSloppy.Features.Expedition
{
    public static class ExpeditionSession
    {
        private const float QuotaGrowth = 1.25f;     // quota multiplier per successful round
        private const float SuccessWaitSeconds = 5f; // time to read the result before going back
        private const float FailureWaitSeconds = 5f; // time to read the result before the session ends
        private const float SendWaitSeconds = 0.5f;  // lets the end reason reach the clients before the host stops
        private const string FailureReason = "The ritual failed."; // shown in everyone's main menu

        private static ExpeditionState s_state = new ExpeditionState();
        private static MapCatalog s_catalog;
        private static string s_waitingRoom; // scene to return to
        private static int s_session = -1;

        // Domain reload is disabled in Play mode.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_state = new ExpeditionState();
            s_catalog = null;
            s_waitingRoom = null;
            s_session = -1;
        }

        private static ExpeditionState State
        {
            get
            {
                if (s_session != FriendSloppyNetworkManager.ServerSession)
                {
                    ResetStatics();
                    s_session = FriendSloppyNetworkManager.ServerSession;
                }

                return s_state;
            }
        }

        public static MapCatalog Catalog
        {
            get { _ = State; return s_catalog; }
            set { _ = State; s_catalog = value; }
        }

        public static int MapIndex => State.MapIndex;
        public static int QuotaLevel => State.QuotaLevel;
        public static bool OnExpedition => State.OnExpedition;

        /// <summary>Null until a map board started on the server.</summary>
        public static MapCatalog.Entry SelectedMap =>
            Catalog != null && MapIndex < Catalog.maps.Count ? Catalog.maps[MapIndex] : null;

        public static int CurrentQuota =>
            SelectedMap != null ? ExpeditionRules.Quota(SelectedMap.baseQuota, QuotaLevel, QuotaGrowth) : 0;

        /// <summary>The scene exists in this build.</summary>
        public static bool IsAvailable(MapCatalog.Entry map) =>
            map != null && !string.IsNullOrEmpty(map.scene) && Application.CanStreamedLevelBeLoaded(map.scene);

        /// <summary>Server: host picked the next map on the board.</summary>
        public static void NextMap()
        {
            if (Catalog != null) State.MapIndex = ExpeditionRules.NextMap(MapIndex, Catalog.maps.Count);
        }

        /// <summary>Server: drive to the selected map. False when it cannot be loaded.</summary>
        public static bool TryTravel()
        {
            if (!NetworkServer.active || NetworkServer.isLoadingScene || !IsAvailable(SelectedMap)) return false;

            s_waitingRoom = SceneManager.GetActiveScene().path;
            State.Depart();
            FriendSloppyNetworkManager.ChangeSceneCovered(SelectedMap.scene);
            return true;
        }

        /// <summary>[Server] The round is over. Ignored when called twice or outside a map.</summary>
        public static void ReportResult(bool success)
        {
            if (!NetworkServer.active)
            {
                Debug.LogWarning("[Expedition] ReportResult is server only.");
                return;
            }

            if (NetworkServer.isLoadingScene || !State.TryReport(success)) return;

            // The NetworkManager survives scene changes, so the wait cannot be cut off by the map.
            NetworkManager.singleton.StartCoroutine(AfterResult(success));
        }

        private static IEnumerator AfterResult(bool success)
        {
            int session = s_session;
            yield return new WaitForSecondsRealtime(success ? SuccessWaitSeconds : FailureWaitSeconds);
            if (!StillRunning(session)) yield break;

            if (success)
            {
                FriendSloppyNetworkManager.ChangeSceneCovered(s_waitingRoom);
                yield break;
            }

            yield return FailureCutscene();
            if (!StillRunning(session)) yield break;

            if (NetworkBootstrap.Instance != null)
            {
                NetworkBootstrap.Instance.AnnounceEndReason(FailureReason);
                yield return new WaitForSecondsRealtime(SendWaitSeconds);
                if (!StillRunning(session)) yield break;
            }

            // Clean path: also leaves the Steam lobby; clients follow when the host stops.
            if (NetworkBootstrap.Instance != null) NetworkBootstrap.Instance.Leave();
            else NetworkManager.singleton.StopHost(); // scene played directly, without the menu
        }

        private static bool StillRunning(int session) =>
            NetworkServer.active && session == FriendSloppyNetworkManager.ServerSession;

        /// <summary>The owner's failure cutscene goes here.</summary>
        private static IEnumerator FailureCutscene()
        {
            yield break;
        }
    }
}
