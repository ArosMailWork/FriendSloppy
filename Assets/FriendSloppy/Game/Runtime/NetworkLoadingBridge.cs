// Shows the loading screen around Mirror scene changes (host, client following the server, client joining).
// Order: cover (fade in) -> Mirror's load (held at 90% until covered) -> local player and camera ready -> fade out.
// The overlay is a child of the NetworkManager object, so it survives the scene change and goes away with the session.
using System.IO;
using FriendSloppy.Input;
using FriendSloppy.Networking;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Game
{
    public class NetworkLoadingBridge : MonoBehaviour
    {
        [SerializeField] private FriendSloppyNetworkManager manager;
        [Tooltip("Seconds to fade the screen in; the server waits a little longer than this before it changes scene.")]
        [SerializeField] private float fadeInSeconds = 0.3f;
        [Tooltip("Seconds to fade the screen out.")]
        [SerializeField] private float fadeOutSeconds = 0.4f;
        [Tooltip("The screen never stays longer than this (seconds).")]
        [SerializeField] private float revealTimeout = 30f;
        [Tooltip("Name shown for the online scene; other scenes show their file name.")]
        [SerializeField] private string waitingRoomName = "Waiting room";

        private LoadingOverlay _overlay;
        private bool _covering;     // true = fading in / covered, false = fading out
        private bool _loadStarted;  // Mirror began the load (the cover can be requested earlier)
        private int _loadFrame;
        private float _deadline;
        private InputLayer _layerAfter;

        private bool IsShowing => _overlay != null && _overlay.gameObject.activeSelf;

        private void Awake()
        {
            if (manager == null) manager = GetComponent<FriendSloppyNetworkManager>();
        }

        private void OnEnable()
        {
            if (manager == null) return;

            manager.SceneCoverRequested += Cover;
            manager.SceneChangeStarted += OnSceneChangeStarted;
            manager.ClientStopped += ReleaseLoad;
        }

        private void OnDisable()
        {
            if (manager == null) return;

            manager.SceneCoverRequested -= Cover;
            manager.SceneChangeStarted -= OnSceneChangeStarted;
            manager.ClientStopped -= ReleaseLoad;
            if (_covering) Reveal();
            if (_overlay != null) _overlay.gameObject.SetActive(false);
        }

        private void Cover(string sceneName)
        {
            if (IsShowing && _covering) return;
            if (_overlay == null) _overlay = LoadingOverlay.Create(transform);

            string fileName = Path.GetFileNameWithoutExtension(sceneName);
            _overlay.Title = fileName == Path.GetFileNameWithoutExtension(manager.onlineScene) ? waitingRoomName : fileName;
            if (!IsShowing) _overlay.Alpha = 0f;
            _overlay.Progress = 0f;
            _overlay.gameObject.SetActive(true);

            _covering = true;
            _loadStarted = false;
            _deadline = Time.unscaledTime + revealTimeout;
            _layerAfter = InputEvents.ActiveLayer;
            manager.HoldSceneActivation = true; // keep the old scene until the cover is opaque
            StopHeldInput();
        }

        private void OnSceneChangeStarted(string sceneName)
        {
            Cover(sceneName);
            _loadStarted = true;
            _loadFrame = Time.frameCount;
        }

        private void Update()
        {
            if (!IsShowing) return;

            float fade = _covering ? fadeInSeconds : fadeOutSeconds;
            _overlay.Alpha = Mathf.MoveTowards(_overlay.Alpha, _covering ? 1f : 0f, Time.unscaledDeltaTime / fade);
            if (!_covering)
            {
                if (_overlay.Alpha <= 0f) _overlay.gameObject.SetActive(false);
                return;
            }

            BlockInput();
            if (_overlay.Alpha >= 1f) manager.HoldSceneActivation = false;

            AsyncOperation load = NetworkManager.loadingSceneAsync;
            // Mirror creates the load operation right after its "change started" hook, hence the frame check.
            bool loaded = _loadStarted && Time.frameCount > _loadFrame + 1 && load == null;
            if (load != null) _overlay.Progress = load.progress; // stops at 0.9 while activation is held
            else if (loaded) _overlay.Progress = 0.9f;           // the server still has to spawn the player

            bool ready = loaded && NetworkClient.localPlayer != null && Camera.main != null;
            bool lost = !NetworkClient.active && !NetworkServer.active;
            bool timedOut = Time.unscaledTime > _deadline;
            if (!ready && !lost && !timedOut) return;

            if (timedOut) Debug.LogWarning("[NetworkLoadingBridge] Timed out waiting; revealing the scene anyway.");
            _overlay.Progress = 1f;
            Reveal();
        }

        // Voice is not an input layer matter, so talking goes on.
        private void BlockInput()
        {
            if (InputEvents.ActiveLayer == InputLayer.Cutscene) return;

            _layerAfter = InputEvents.ActiveLayer; // e.g. the spawn lock set for the new player
            InputEvents.ActiveLayer = InputLayer.Cutscene;
        }

        private void Reveal()
        {
            _covering = false;
            ReleaseLoad();
            if (InputEvents.ActiveLayer != InputLayer.Cutscene) return;

            // The menu that held the UI layer went away with the old scene.
            InputEvents.ActiveLayer = _layerAfter == InputLayer.UI ? InputLayer.Default : _layerAfter;
        }

        // A held load would block every later one (the offline scene after a disconnect).
        private void ReleaseLoad() => manager.HoldSceneActivation = false;

        /// <summary>Keys held now never send their release once the input is blocked.</summary>
        private static void StopHeldInput()
        {
            InputEvents.OnMoveEvent?.Invoke(Vector2.zero);
            InputEvents.OnAimEvent?.Invoke(Vector2.zero);
            InputEvents.UpdateSprint(false);
            InputEvents.UpdateCrouch(false);
            InputEvents.UpdateGrab(false);
        }
    }
}
