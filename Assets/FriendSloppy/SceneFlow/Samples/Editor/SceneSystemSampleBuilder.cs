using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace FriendSloppy.SceneFlow.Samples
{
    /// <summary>
    /// Generates sample scenes for the scene transition system:
    /// Bootstrap -> Menu (pick a save, its image covers the screen) -> Scene1 <-> Scene2.
    /// Every scene has its own camera + UI canvas, and all cameras run a renderer-feature post effect.
    /// </summary>
    public static class SceneSystemSampleBuilder
    {
        private const string Root = "Assets/FriendSloppy/SceneFlow/Samples";
        private const string ScenesDir = Root + "/Scenes";
        private const string VignetteFeatureName = "SceneSample Vignette";

        [MenuItem("Tools/Scene System/Create Sample Scenes")]
        private static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Directory.CreateDirectory(ScenesDir);
            AssetDatabase.Refresh();

            var director = LoadOrCreateAsset<SceneDirector>(Root + "/SceneDirector.asset");
            director.DefaultLoadingSceneName = "LoadingScene";
            EditorUtility.SetDirty(director);

            var toonMat = LoadOrCreateMaterial(Root + "/ToonSample.mat", "Roystan/ToonURP");
            var vignetteMat = LoadOrCreateMaterial(Root + "/SampleVignette.mat", "Hidden/SceneSystemSample/Vignette");
            if (toonMat == null || vignetteMat == null) return;
            toonMat.SetColor("_Color", new Color(1f, 0.6f, 0.3f));
            EnsureVignetteFeature(vignetteMat);

            var slot1 = CreateCoverSprite(Root + "/SaveSlot1.png", new Color(0.1f, 0.25f, 0.7f), new Color(0.6f, 0.9f, 1f));
            var slot2 = CreateCoverSprite(Root + "/SaveSlot2.png", new Color(0.7f, 0.2f, 0.1f), new Color(1f, 0.85f, 0.4f));

            BuildBootstrap(director);
            BuildMenu(slot1, slot2, toonMat);
            BuildLoading();
            BuildGameScene("Scene1", "Scene2", new Color(0.2f, 0.3f, 0.45f), toonMat, PrimitiveType.Cube);
            BuildGameScene("Scene2", "Scene1", new Color(0.35f, 0.2f, 0.3f), toonMat, PrimitiveType.Sphere);

            SetBuildScenes("Bootstrap", "Menu", "LoadingScene", "Scene1", "Scene2");
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(ScenePath("Bootstrap"));
            Debug.Log("[SceneSystem] Sample scenes created. Press Play in the Bootstrap scene.");
        }

        // ---------------------------------------------------------------- scenes

        private static void BuildBootstrap(SceneDirector director)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera("Bootstrap Camera", Color.black, postProcessing: false, audioListener: true);

            var loader = new GameObject("BootstrapLoader").AddComponent<BootstrapLoader>();
            var so = new SerializedObject(loader);
            var stages = so.FindProperty("_stages");
            stages.arraySize = 1;
            var stage = stages.GetArrayElementAtIndex(0);
            stage.FindPropertyRelative("Name").stringValue = "Core";
            var modules = stage.FindPropertyRelative("BootstrapModules");
            modules.arraySize = 1;
            modules.GetArrayElementAtIndex(0).objectReferenceValue = director;
            so.FindProperty("_nextSceneName").stringValue = "Menu";
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath("Bootstrap"));
        }

        private static void BuildMenu(Sprite slot1, Sprite slot2, Material toonMat)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = CreateCamera("Menu Camera", new Color(0.18f, 0.12f, 0.25f), postProcessing: true, audioListener: true);
            CreateLight();
            CreateEventSystem();
            CreateToonObject(PrimitiveType.Capsule, new Vector3(2.5f, 1f, 0f), toonMat);

            var canvas = CreateCanvas("Menu Canvas", cam);
            CreateText(canvas.transform, "MENU - choose a save", 64, new Vector2(0.5f, 0.85f), new Vector2(1400, 120));
            var b1 = CreateButton(canvas.transform, "Save Slot 1 -> Scene1", new Vector2(0.3f, 0.45f), new Vector2(560, 315), slot1);
            AddCaller(b1, "LoadSave1", "Scene1", slot1);
            var b2 = CreateButton(canvas.transform, "Save Slot 2 -> Scene2", new Vector2(0.7f, 0.45f), new Vector2(560, 315), slot2);
            AddCaller(b2, "LoadSave2", "Scene2", slot2);

            EditorSceneManager.SaveScene(scene, ScenePath("Menu"));
        }

        private static void BuildLoading()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // No AudioListener / EventSystem here: the content scene underneath provides them.
            var fallbackCam = CreateCamera("Loading Fallback Camera", Color.black, postProcessing: false, audioListener: false);

            var canvas = CreateCanvas("Loading Canvas", null);
            var group = canvas.gameObject.AddComponent<CanvasGroup>();
            CreateFullScreenImage(canvas.transform, "Background", Color.black);
            var cover = CreateFullScreenImage(canvas.transform, "Cover Image", Color.white);
            CreateText(canvas.transform, "LOADING...", 56, new Vector2(0.5f, 0.16f), new Vector2(800, 100));

            var sliderGo = DefaultControls.CreateSlider(UiResources);
            sliderGo.name = "Progress";
            sliderGo.transform.SetParent(canvas.transform, false);
            var sliderRt = (RectTransform)sliderGo.transform;
            sliderRt.anchorMin = sliderRt.anchorMax = new Vector2(0.5f, 0.08f);
            sliderRt.sizeDelta = new Vector2(1000, 30);
            var slider = sliderGo.GetComponent<Slider>();
            slider.interactable = false;
            slider.handleRect = null;
            Object.DestroyImmediate(sliderGo.transform.Find("Handle Slide Area").gameObject);

            var ui = canvas.gameObject.AddComponent<LoadingUIController>();
            var so = new SerializedObject(ui);
            so.FindProperty("canvas").objectReferenceValue = canvas;
            so.FindProperty("canvasGroup").objectReferenceValue = group;
            so.FindProperty("fallbackCamera").objectReferenceValue = fallbackCam;
            so.FindProperty("progressBar").objectReferenceValue = slider;
            so.FindProperty("coverImage").objectReferenceValue = cover;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath("LoadingScene"));
        }

        private static void BuildGameScene(string sceneName, string nextScene, Color background, Material toonMat, PrimitiveType shape)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = CreateCamera(sceneName + " Camera", background, postProcessing: true, audioListener: true);
            CreateLight();
            CreateEventSystem();
            CreateToonObject(shape, new Vector3(0f, 1f, 0f), toonMat);
            CreateToonObject(PrimitiveType.Plane, Vector3.zero, toonMat);

            var canvas = CreateCanvas(sceneName + " Canvas", cam);
            CreateText(canvas.transform, sceneName.ToUpper(), 96, new Vector2(0.5f, 0.88f), new Vector2(1000, 150));
            AddCaller(CreateButton(canvas.transform, "Go to " + nextScene, new Vector2(0.35f, 0.12f), new Vector2(420, 100)),
                sceneName + "->" + nextScene, nextScene);
            AddCaller(CreateButton(canvas.transform, "Back to Menu", new Vector2(0.65f, 0.12f), new Vector2(420, 100)),
                sceneName + "->Menu", "Menu");

            EditorSceneManager.SaveScene(scene, ScenePath(sceneName));
        }

        // ---------------------------------------------------------------- render feature

        /// <summary>Adds a full-screen vignette renderer feature to every URP renderer used by the project (once).</summary>
        private static void EnsureVignetteFeature(Material material)
        {
            var assets = new HashSet<UniversalRenderPipelineAsset>();
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset defaultAsset) assets.Add(defaultAsset);
            for (int i = 0; i < QualitySettings.count; i++)
                if (QualitySettings.GetRenderPipelineAssetAt(i) is UniversalRenderPipelineAsset qualityAsset) assets.Add(qualityAsset);

            var renderers = new HashSet<ScriptableRendererData>();
            foreach (var asset in assets)
            {
                // URP 15 keeps the renderer list internal; read the serialized field instead.
                var list = new SerializedObject(asset).FindProperty("m_RendererDataList");
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue is ScriptableRendererData data)
                        renderers.Add(data);
            }

            foreach (var data in renderers)
            {
                if (data.rendererFeatures.Any(f => f != null && f.name == VignetteFeatureName)) continue;

                var feature = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
                feature.name = VignetteFeatureName;
                feature.hideFlags = HideFlags.HideInHierarchy;
                feature.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing;
                feature.requirements = ScriptableRenderPassInput.Color;
                feature.passMaterial = material;

                AssetDatabase.AddObjectToAsset(feature, data);
                data.rendererFeatures.Add(feature);

                // URP validates m_RendererFeatureMap against sub-asset ids; keep it in sync.
                var so = new SerializedObject(data);
                var map = so.FindProperty("m_RendererFeatureMap");
                map.arraySize = data.rendererFeatures.Count;
                for (int i = 0; i < data.rendererFeatures.Count; i++)
                    if (data.rendererFeatures[i] != null &&
                        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(data.rendererFeatures[i], out _, out long localId))
                        map.GetArrayElementAtIndex(i).longValue = localId;
                so.ApplyModifiedPropertiesWithoutUndo();

                data.SetDirty();
                EditorUtility.SetDirty(data);
                Debug.Log($"[SceneSystem] Added '{VignetteFeatureName}' renderer feature to {data.name}");
            }
        }

        // ---------------------------------------------------------------- helpers

        private static string ScenePath(string sceneName) => $"{ScenesDir}/{sceneName}.unity";

        private static void SetBuildScenes(params string[] sceneNames)
        {
            var paths = sceneNames.Select(ScenePath).ToList();
            var others = EditorBuildSettings.scenes.Where(s => !paths.Contains(s.path));
            // Bootstrap must be index 0 so a build starts there
            EditorBuildSettings.scenes = paths.Select(p => new EditorBuildSettingsScene(p, true)).Concat(others).ToArray();
        }

        private static T LoadOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static Material LoadOrCreateMaterial(string path, string shaderName)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            var shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError($"[SceneSystem] Shader '{shaderName}' not found (compile error?).");
                return null;
            }
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>Stand-in for a save-slot screenshot: a gradient PNG imported as a Sprite.</summary>
        private static Sprite CreateCoverSprite(string path, Color bottom, Color top)
        {
            if (!File.Exists(path))
            {
                const int w = 320, h = 180;
                var tex = new Texture2D(w, h);
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var c = Color.Lerp(bottom, top, (float)y / h);
                    if ((x + y) / 20 % 2 == 0) c *= 0.85f; // diagonal stripes so it reads as an image
                    tex.SetPixel(x, y, c);
                }
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
            }

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Camera CreateCamera(string name, Color background, bool postProcessing, bool audioListener)
        {
            var go = new GameObject(name);
            go.transform.SetPositionAndRotation(new Vector3(0f, 2f, -6f), Quaternion.Euler(12f, 0f, 0f));
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderType = CameraRenderType.Base;
            data.renderPostProcessing = postProcessing;
            if (audioListener) go.AddComponent<AudioListener>();
            return cam;
        }

        private static void CreateLight()
        {
            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        private static void CreateEventSystem()
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        private static void CreateToonObject(PrimitiveType type, Vector3 position, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.transform.position = position;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static Canvas CreateCanvas(string name, Camera cam)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            if (cam != null)
            {
                // UI rendered by the scene camera, so it also receives that camera's post-processing
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
            }
            else
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        private static Font LegacyFont => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        private static DefaultControls.Resources UiResources => new DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
        };

        private static Text CreateText(Transform parent, string content, int size, Vector2 anchor, Vector2 sizeDelta)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = sizeDelta;
            var text = go.GetComponent<Text>();
            text.text = content;
            text.font = LegacyFont;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        private static Image CreateFullScreenImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static Button CreateButton(Transform parent, string label, Vector2 anchor, Vector2 size, Sprite image = null)
        {
            var go = DefaultControls.CreateButton(UiResources);
            go.name = "Button - " + label;
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;

            if (image != null) go.GetComponent<Image>().sprite = image;

            var text = go.GetComponentInChildren<Text>();
            if (text != null)
            {
                text.text = label;
                text.font = LegacyFont;
                text.fontSize = 36;
                text.alignment = image != null ? TextAnchor.LowerCenter : TextAnchor.MiddleCenter;
            }
            return go.GetComponent<Button>();
        }

        private static void AddCaller(Button button, string planName, string targetScene, Sprite cover = null)
        {
            var caller = button.gameObject.AddComponent<SceneTransitionCaller>();
            caller.planName = planName;
            caller.unloadActiveScene = true;
            caller.coverImage = cover;
            caller.scenesToLoad = new List<SceneLoadData> { new SceneLoadData { sceneName = targetScene, setActive = true } };
            UnityEventTools.AddPersistentListener(button.onClick, caller.Execute);
        }
    }
}
