using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FriendSloppy.SceneFlow
{
    public class BootstrapLoader : MonoBehaviour
    {
        [Serializable]
        public class BootstrapStage
        {
            [Title("Stage Name")]
            public string Name;
        
            [InfoBox("All scripts in this list load at the same time (Multi-threaded style)")]
            public List<BootstrapBase> BootstrapModules;
        }

        [SerializeField, TableList]
        private List<BootstrapStage> _stages = new List<BootstrapStage>();

        [Header("Post-Load")]
        [SerializeField] private string _nextSceneName = "MenuScene";

        public static BootstrapLoader Instance;

        private void Awake()
        {
            // A second loader (e.g. Bootstrap scene loaded again) must not re-run the sequence
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            ExecuteBootstraps().Forget();
        }

        private async UniTask ExecuteBootstraps()
        {
            Debug.Log("<color=orange><b>[Bootstrap] Starting Sequence...</b></color>");

            foreach (var stage in _stages)
            {
                Debug.Log($"<color=cyan>[Stage] Running: {stage.Name}</color>");

                // Prepare all tasks in the current stage
                List<UniTask> tasks = new List<UniTask>();
                foreach (var module in stage.BootstrapModules)
                {
                    if (module != null)
                    {
                        tasks.Add(module.Load());
                    }
                }

                // Run all tasks in this list simultaneously and wait for them all to finish
                await UniTask.WhenAll(tasks);
            
                Debug.Log($"<color=green>[Stage] Finished: {stage.Name}</color>");
            }

            Debug.Log("<color=orange><b>[Bootstrap] All Stages Complete!</b></color>");
        
            // Final action: Load the actual game menu
            if(_nextSceneName != "")
                await SceneManager.LoadSceneAsync(_nextSceneName);
        }
    }
}