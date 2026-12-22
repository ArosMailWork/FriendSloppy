using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using Cysharp.Threading.Tasks;

namespace FriendSloppy.SceneFlow
{
    [CreateAssetMenu(fileName = "SceneDirector", menuName = "Bootstrap/Scene Director")]
    public class SceneDirector : BootstrapBase
    {
        public static SceneDirector Instance;

        public string DefaultLoadingSceneName = "LoadingScene";
        public readonly SceneProgress CurrentProgress = new SceneProgress();

        // Fired when all scenes are loaded and the UI should start its Exit animation
        public Action OnLoadingFinished;

        // True while a plan is running; a second plan started meanwhile is rejected.
        public bool IsTransitioning { get; internal set; }

        private string _activeLoadingSceneName;


        public SceneTransitionPlan CreatePlan(string planName = "") => new SceneTransitionPlan(planName);

        public async UniTask UnloadCurrentLoadingScene()
        {
            if (string.IsNullOrEmpty(_activeLoadingSceneName)) return;

            var sceneName = _activeLoadingSceneName;
            _activeLoadingSceneName = null; // clear first so a second call can't unload twice

            if (SceneManager.GetSceneByName(sceneName).isLoaded)
                await SceneManager.UnloadSceneAsync(sceneName);
        }

        internal void SetActiveLoadingScene(string name) => _activeLoadingSceneName = name;

        public override UniTask Load()
        {
            Instance = this;

            // ScriptableObject state survives between play sessions in the Editor
            // (Enter Play Mode Options), so stale listeners/flags must be cleared here.
            OnLoadingFinished = null;
            CurrentProgress.OnProgressChanged = null;
            CurrentProgress.UpdateProgress(0);
            IsTransitioning = false;
            _activeLoadingSceneName = null;

            return UniTask.CompletedTask;
        }
    }

    public class SceneProgress
    {
        public float Ratio { get; private set; } // 0 to 1
        public float Percentage => Ratio * 100f;
        public System.Action<float> OnProgressChanged;

        public void UpdateProgress(float ratio)
        {
            Ratio = UnityEngine.Mathf.Clamp01(ratio);
            OnProgressChanged?.Invoke(Ratio);
        }
    }
}
