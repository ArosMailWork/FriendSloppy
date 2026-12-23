using System;
using Cysharp.Threading.Tasks;
using FriendSloppy.Networking;
using FriendSloppy.SceneFlow;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Game
{
    /// <summary>
    /// Shows the SceneFlow loading screen while Mirror changes scene (host, server-driven change, or client following the server).
    /// Mirror loads the scene in Single mode, which would unload a loading *scene*, so this uses a
    /// <see cref="LoadingUIController"/> that lives under the NetworkManager object (persistent) instead of a SceneTransitionPlan.
    /// Order: cover screen -> let Mirror's load finish (held at 90% until covered) -> wait for the local player to spawn -> fade out.
    /// Uses <see cref="SceneDirector.Instance"/> (Bootstrap stage), or loads <c>director</c> when the game starts in the menu.
    /// The loading UI object is only active while loading: an invisible cover would still swallow every click.
    /// </summary>
    public class NetworkLoadingBridge : MonoBehaviour
    {
        [SerializeField] private FriendSloppyNetworkManager manager;
        [Tooltip("Must be a child of the NetworkManager object so it survives the scene change.")]
        [SerializeField] private LoadingUIController loadingUI;
        [Tooltip("Used when no Bootstrap stage created SceneDirector.Instance.")]
        [SerializeField] private SceneDirector director;
        [Tooltip("Max seconds to wait for the scene to load / the local player to spawn before the screen is revealed anyway.")]
        [SerializeField] private float revealTimeout = 30f;

        private bool _running;

        private void Awake()
        {
            if (manager == null) manager = GetComponent<FriendSloppyNetworkManager>();
            if (loadingUI != null && loadingUI.transform.root != transform.root)
                Debug.LogWarning("[NetworkLoadingBridge] LoadingUIController is not under the NetworkManager root; it will be destroyed by the scene change.", this);
            if (loadingUI != null) loadingUI.gameObject.SetActive(false);
            if (SceneDirector.Instance == null && director != null) director.Load().Forget();
        }

        private void OnEnable()
        {
            if (manager != null) manager.SceneChangeStarted += OnSceneChangeStarted;
        }

        private void OnDisable()
        {
            if (manager != null)
            {
                manager.SceneChangeStarted -= OnSceneChangeStarted;
                manager.HoldSceneActivation = false;
            }
        }

        private void OnSceneChangeStarted(string sceneName)
        {
            if (_running) return;
            if (loadingUI == null || SceneDirector.Instance == null)
            {
                Debug.LogWarning("[NetworkLoadingBridge] No loading UI or SceneDirector: loading '" + sceneName + "' without a loading screen.");
                return;
            }

            _running = true;
            manager.HoldSceneActivation = true; // keep the old scene alive until the cover is fully visible
            RunAsync().Forget();
        }

        private async UniTaskVoid RunAsync()
        {
            SceneProgress progress = SceneDirector.Instance.CurrentProgress;
            try
            {
                // LoadingUIController subscribes to the progress in OnEnable, which may have run before SceneDirector existed.
                loadingUI.gameObject.SetActive(true);
                loadingUI.enabled = false;
                loadingUI.enabled = true;

                progress.UpdateProgress(0f);
                await loadingUI.ShowAsync();

                // Covered: let the scene activate and report load progress.
                manager.HoldSceneActivation = false;
                await WaitFor(() =>
                {
                    AsyncOperation op = NetworkManager.loadingSceneAsync;
                    if (op != null) progress.UpdateProgress(Mathf.Clamp01(op.progress / 0.9f) * 0.9f);
                    return op == null;
                });

                // Scene is loaded; the server now spawns the player(s).
                progress.UpdateProgress(0.9f);
                await WaitFor(() => NetworkClient.localPlayer != null || (!NetworkClient.active && !NetworkServer.active));

                progress.UpdateProgress(1f);
                await loadingUI.HideAsync();
                loadingUI.gameObject.SetActive(false);
            }
            catch (OperationCanceledException)
            {
                // Loading UI destroyed (back to the menu): nothing to reveal.
            }
            finally
            {
                manager.HoldSceneActivation = false;
                _running = false;
            }
        }

        private async UniTask WaitFor(Func<bool> condition)
        {
            float deadline = Time.unscaledTime + revealTimeout;
            while (!condition())
            {
                if (Time.unscaledTime > deadline)
                {
                    Debug.LogWarning("[NetworkLoadingBridge] Timed out waiting; revealing the scene anyway.");
                    return;
                }

                await UniTask.Yield(PlayerLoopTiming.Update, loadingUI.destroyCancellationToken);
            }
        }
    }
}
