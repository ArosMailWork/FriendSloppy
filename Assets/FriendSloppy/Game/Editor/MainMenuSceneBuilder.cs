// Builds the main menu scene (menu Tools/FriendSloppy/Build Main Menu) and puts it first in Build Settings.
// The online map and player prefab are the FPS test ones: change the two paths below for a real map.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FriendSloppy.Lobby;
using FriendSloppy.Networking;
using FriendSloppy.SceneFlow;
using FriendSloppy.UI.Settings;
using FriendSloppy.Voice;
using kcp2k;
using Mirror;
using Mirror.FizzySteam;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FriendSloppy.Game.Editor
{
    public static class MainMenuSceneBuilder
    {
        private const string SceneDir = "Assets/FriendSloppy/Game/Scenes";
        private const string ScenePath = SceneDir + "/MainMenu.unity";
        private const string DirectorPath = SceneDir + "/SceneDirector.asset";
        private const string OnlineScenePath = "Assets/FriendSloppy/Samples/FPSTest/Generated/FPSTest.unity";
        private const string PlayerPrefabPath = "Assets/FriendSloppy/Samples/FPSTest/Generated/Prefabs/FPSPlayer.prefab";
        private const string FontDir = "Assets/FriendSloppy/Art/Fonts/";
        private const int MaxPlayers = 4; // same as SteamLobbyService.maxMembers

        [MenuItem("Tools/FriendSloppy/Build Main Menu")]
        private static void BuildFromMenu() => Debug.Log(Build());

        /// <summary>Rebuilds the scene from scratch and returns a short report. Never shows dialogs.</summary>
        public static string Build()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    return "ABORTED: an open scene has unsaved changes. Save it, then run again.";

            var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (player == null || !File.Exists(OnlineScenePath))
                return "ABORTED: online scene or player prefab is missing. Run Tools/FriendSloppy/Build FPS Test first.";

            if (!AssetDatabase.IsValidFolder(SceneDir)) AssetDatabase.CreateFolder("Assets/FriendSloppy/Game", "Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var director = AssetDatabase.LoadAssetAtPath<SceneDirector>(DirectorPath);
            if (director == null)
            {
                director = ScriptableObject.CreateInstance<SceneDirector>();
                AssetDatabase.CreateAsset(director, DirectorPath);
            }

            BuildCamera();
            new GameObject("SteamManager").AddComponent<SteamManager>(); // own root: it is DontDestroyOnLoad by itself
            new GameObject("VoiceChatManager").AddComponent<VoiceChatManager>(); // persists; the settings menu tests the mic with it
            BuildNetwork(player, director);
            BuildMenu();

            var events = new GameObject("EventSystem", typeof(EventSystem));
            events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings();
            AssetDatabase.SaveAssets();
            return "OK: main menu built: " + ScenePath + " (first in Build Settings)";
        }

        private static void BuildCamera()
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.06f, 0.09f);
            cam.cullingMask = 0; // the menu is UI only
            go.AddComponent<AudioListener>();
            go.AddComponent<FMODUnity.StudioListener>();
        }

        private static void BuildNetwork(GameObject playerPrefab, SceneDirector director)
        {
            var go = new GameObject("Network");
            var kcp = go.AddComponent<KcpTransport>();
            var steam = go.AddComponent<FizzySteamworks>();
            steam.UseNextGenSteamNetworking = true;

            var manager = go.AddComponent<FriendSloppyNetworkManager>();
            manager.transport = kcp;
            manager.offlineScene = ScenePath;
            manager.onlineScene = OnlineScenePath;
            manager.playerPrefab = playerPrefab;
            manager.autoCreatePlayer = false;
            manager.maxConnections = MaxPlayers;
            Set(manager, "kcpTransport", kcp);
            Set(manager, "steamTransport", steam);

            var lobby = go.AddComponent<SteamLobbyService>();
            var bootstrap = go.AddComponent<NetworkBootstrap>();
            Set(bootstrap, "manager", manager);
            Set(bootstrap, "lobby", lobby);

            var bridge = go.AddComponent<NetworkLoadingBridge>();
            Set(bridge, "manager", manager);
            Set(bridge, "loadingUI", BuildLoadingUI(go.transform));
            Set(bridge, "director", director);
        }

        private static LoadingUIController BuildLoadingUI(Transform parent)
        {
            var go = new GameObject("LoadingUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            Scale(go);

            Image cover = UiKit.Box(go.transform, "Cover", new Color(0.05f, 0.06f, 0.09f, 1f));
            UiKit.Stretch(cover.rectTransform);
            TMP_Text label = UiKit.Label(go.transform, "Loading...", Font("Rolade-Bold"), 48f, UiKit.TextColor, TextAlignmentOptions.Center);
            UiKit.Center(label.rectTransform, new Vector2(600f, 70f));
            Slider bar = UiKit.MakeSlider(go.transform, 0f, 1f);
            UiKit.Center((RectTransform)bar.transform, new Vector2(600f, 30f));
            ((RectTransform)bar.transform).anchoredPosition = new Vector2(0f, -70f);
            bar.interactable = false;
            bar.transition = Selectable.Transition.None;
            bar.handleRect.gameObject.SetActive(false);

            var controller = go.AddComponent<LoadingUIController>();
            Set(controller, "canvas", canvas);
            Set(controller, "canvasGroup", go.GetComponent<CanvasGroup>());
            Set(controller, "progressBar", bar);
            go.SetActive(false); // NetworkLoadingBridge turns it on while loading
            return controller;
        }

        private static void BuildMenu()
        {
            var go = new GameObject("MainMenu", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            Scale(go);
            var style = go.AddComponent<MenuStyle>();
            style.boldFont = Font("Rolade-Bold");
            style.mediumFont = Font("Rolade-Medium");
            go.AddComponent<ConfirmDialog>();
            go.AddComponent<SettingsMenu>();
            go.AddComponent<MainMenuController>();
        }

        private static void Scale(GameObject canvas)
        {
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f; // height decides: the menu is one centred column
        }

        private static TMP_FontAsset Font(string name) => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontDir + name + " SDF.asset");

        private static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddToBuildSettings()
        {
            List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
