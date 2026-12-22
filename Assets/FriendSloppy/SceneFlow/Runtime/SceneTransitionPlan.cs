using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FriendSloppy.SceneFlow
{
    /// <summary>
    /// Order of a transition:
    /// 1. Load loading scene (additive) and wait until it fully covers the screen.
    /// 2. Unload old scenes.
    /// 3. Load new scenes (additive) and make one of them the active scene.
    /// 4. Fade the loading screen out, revealing the new scene through its own camera.
    /// 5. Unload the loading scene.
    /// </summary>
    public class SceneTransitionPlan
    {
        private string _planName;
        private List<string> _toUnload = new();
        private List<(string name, int order, bool setActive)> _toLoad = new();
        private string _loadingSceneName;
        private Sprite _coverImage;
        private bool _safeSave;

        public SceneTransitionPlan(string name) => _planName = name;

        public SceneTransitionPlan Unload(string sceneName) { _toUnload.Add(sceneName); return this; }
        public SceneTransitionPlan Load(string sceneName, int order = 0, bool setActive = false) { _toLoad.Add((sceneName, order, setActive)); return this; }
        public SceneTransitionPlan WithLoadingScene(string name) { _loadingSceneName = name; return this; }
        /// <summary>Image shown full screen on the loading screen (e.g. a save-slot screenshot).</summary>
        public SceneTransitionPlan WithCoverImage(Sprite cover) { _coverImage = cover; return this; }
        public SceneTransitionPlan WithSafeSaveAll(bool safe) { _safeSave = safe; return this; }

        public async UniTask ExecutePlan()
        {
            var director = SceneDirector.Instance;
            if (director.IsTransitioning)
            {
                Debug.LogWarning($"[SceneTransition] '{_planName}' ignored: another transition is running.");
                return;
            }

            director.IsTransitioning = true;
            try
            {
                await Run(director);
            }
            finally
            {
                director.IsTransitioning = false;
            }
        }

        private async UniTask Run(SceneDirector director)
        {
            var loadingSceneName = string.IsNullOrEmpty(_loadingSceneName) ? director.DefaultLoadingSceneName : _loadingSceneName;

            // 1. Reset progress, bring the loading screen up and wait until it fully covers the screen
            director.CurrentProgress.UpdateProgress(0);
            director.SetActiveLoadingScene(loadingSceneName);
            await SceneManager.LoadSceneAsync(loadingSceneName, LoadSceneMode.Additive);

            var loadingScene = SceneManager.GetSceneByName(loadingSceneName);
            var loadingUI = FindInScene<LoadingUIController>(loadingScene);
            if (loadingUI == null)
                Debug.LogWarning($"[SceneTransition] No LoadingUIController in '{loadingSceneName}', transition will not be covered.");
            else
                await loadingUI.ShowAsync(_coverImage);

            // Never unload the loading scene itself, and skip scenes that are not loaded
            var unloads = _toUnload
                .Where(n => n != loadingSceneName && SceneManager.GetSceneByName(n).isLoaded)
                .Distinct()
                .ToList();
            var loads = _toLoad.OrderBy(x => x.order).ToList();

            int totalOperations = unloads.Count + loads.Count;
            var progressMap = new Dictionary<string, float>();

            void UpdateTotalProgress()
            {
                if (totalOperations == 0) return;
                director.CurrentProgress.UpdateProgress(progressMap.Values.Sum() / totalOperations);
            }

            // Keep the loading scene active while old scenes go away, so the active scene
            // never points at a scene being unloaded.
            SceneManager.SetActiveScene(loadingScene);

            // 2. Execute Unloads
            foreach (var sceneName in unloads)
            {
                var key = "unload:" + sceneName;
                progressMap[key] = 0;
                await TrackOperation(SceneManager.UnloadSceneAsync(sceneName), p =>
                {
                    progressMap[key] = p;
                    UpdateTotalProgress();
                });
            }

            // Free memory from the old scenes before loading the new ones
            if (unloads.Count > 0)
                await Resources.UnloadUnusedAssets();

            // 3. Execute Loads (sorted by order)
            Scene sceneToActivate = default;
            foreach (var (sceneName, _, setActive) in loads)
            {
                var key = "load:" + sceneName;
                progressMap[key] = 0;
                await TrackOperation(SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive), p =>
                {
                    progressMap[key] = p;
                    UpdateTotalProgress();
                });

                if (setActive || !sceneToActivate.IsValid())
                    sceneToActivate = SceneManager.GetSceneByName(sceneName);
            }

            // The active scene supplies lighting/skybox/fog and receives Instantiate()d objects.
            // Without this the loading scene stays active and those objects die with it.
            if (sceneToActivate.IsValid() && sceneToActivate.isLoaded)
                SceneManager.SetActiveScene(sceneToActivate);

            // 4. Finish: reveal the new scene
            director.CurrentProgress.UpdateProgress(1.0f);
            director.OnLoadingFinished?.Invoke();

            // Give new scenes one frame to run Start() and render once before the cover starts fading
            await UniTask.NextFrame();

            if (loadingUI != null)
                await loadingUI.HideAsync();

            // 5. Remove the loading scene
            await director.UnloadCurrentLoadingScene();
        }

        private static T FindInScene<T>(Scene scene) where T : Component
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var found = root.GetComponentInChildren<T>(true);
                if (found != null) return found;
            }
            return null;
        }

        private async UniTask TrackOperation(AsyncOperation op, System.Action<float> onReport)
        {
            if (op == null) return;
            while (!op.isDone)
            {
                // Unity progress goes 0.0 to 0.9, then jumps to 1.0
                float normalized = Mathf.Clamp01(op.progress / 0.9f);
                onReport(normalized);
                await UniTask.Yield();
            }
            onReport(1.0f);
        }
    }
}
