using System;
using System.Collections.Generic;
using UnityEngine;
using Sirenix.OdinInspector;
using Cysharp.Threading.Tasks;
using UnityEngine.SceneManagement;

namespace FriendSloppy.SceneFlow
{
    public class SceneTransitionCaller : MonoBehaviour
    {
        [Title("Plan Settings")]
        public string planName = "Transition";
        public bool unloadActiveScene = true;
    
        [Tooltip("If enabled, calls the Safe Save logic in the Transition Plan")]
        public bool doSafeSave = false;

        public bool doCustomLoadingScene = false;
        [ShowIf("doCustomLoadingScene")]
        [Tooltip("Name of the specific loading scene to use for this transition.")]
        public string customLoadingSceneName;

        [Tooltip("Optional full-screen image on the loading screen (e.g. save-slot screenshot). Can be set from code before Execute().")]
        public Sprite coverImage;

        [Title("Lists")]
        [Tooltip("Add specific scenes to unload here.")]
        public List<string> additionalUnloads = new();

        [TableList]
        public List<SceneLoadData> scenesToLoad = new();

        [Button(ButtonSizes.Large), GUIColor(0, 1, 0)]
        public void Execute() => ExecuteAsync().Forget();

        public async UniTask ExecuteAsync()
        {
            // 1. Initialize the plan
            var plan = SceneDirector.Instance.CreatePlan(planName).WithCoverImage(coverImage);

            // 2. Apply Custom Loading Scene if toggled
            if (doCustomLoadingScene && !string.IsNullOrEmpty(customLoadingSceneName))
            {
                plan.WithLoadingScene(customLoadingSceneName);
            }

            // 3. Apply Safe Save setting
            plan.WithSafeSaveAll(doSafeSave);

            // 4. Add current active scene if requested
            if (unloadActiveScene)
            {
                string activeScene = SceneManager.GetActiveScene().name;
            
                // Get the loading scene name (either custom or default) to prevent accidental unloading
                string currentLoadingName = doCustomLoadingScene ? customLoadingSceneName : SceneDirector.Instance.DefaultLoadingSceneName;

                if (activeScene != currentLoadingName)
                {
                    plan.Unload(activeScene);
                }
            }

            // 5. Add manual unloads
            foreach (var sceneName in additionalUnloads)
            {
                plan.Unload(sceneName);
            }

            // 6. Add loads
            foreach (var data in scenesToLoad)
            {
                plan.Load(data.sceneName, data.order, data.setActive);
            }

            // 7. Execute (the plan fades the loading screen out and unloads it itself)
            await plan.ExecutePlan();
        }
    }

    [Serializable]
    public class SceneLoadData
    {
        public string sceneName;
        public int order;
        [Tooltip("Becomes the active scene (lighting, skybox, Instantiate target). If none is ticked, the first loaded scene is used.")]
        public bool setActive;
    }
}