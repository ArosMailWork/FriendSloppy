using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;
using UnityEngine.SceneManagement;
using FriendSloppy.Core;
using FriendSloppy.Input;
using FriendSloppy.Player;
using FriendSloppy.UI;

namespace FriendSloppy.App
{
    /// <summary>
    /// Composition root of the local client: owns the camera, the HUD panels and the player list, and wires the
    /// local player's gameplay events to the UI (see <see cref="LocalPlayerBinder"/>). Nothing in the Features,
    /// Player or UI references this class.
    /// </summary>
    public class LocalManager : MonoSingleton<LocalManager>
    {
        public Camera mainCamera;
        //public PlayerBuffUI playerBuffUI;
        public InteractionUIPanel interactionUIPanel;
        public HeldItemActionPanel heldItemActionPanel;
        public BaseCursor baseCursor;
        public GameObject crosshair;
        public GameObject itemInputsUI;
        public List<PlayerReferences> players;
        public Action<PlayerReferences> OnNewPlayerRegistered;

        [Header("Scene Rules")]
        [Tooltip("Loading one of these scenes destroys this manager (the HUD only exists in gameplay scenes).")]
        [SerializeField] private string[] destroyOnScenes = { "NetworkSetupScene", "MainMenuScene" };

        [Tooltip("Loading one of these scenes hides the software cursor.")]
        [SerializeField] private string[] hideCursorOnScenes = { "HomeScene" };

        private readonly LocalPlayerBinder _binder = new LocalPlayerBinder();

        protected override void OnAwake()
        {
            base.OnAwake();
            DontDestroyOnLoad(gameObject);

            //if (!playerBuffUI) playerBuffUI = GetComponentInChildren<PlayerBuffUI>();

            if (!interactionUIPanel) interactionUIPanel = GetComponentInChildren<InteractionUIPanel>();
            if (!heldItemActionPanel) heldItemActionPanel = GetComponentInChildren<HeldItemActionPanel>();

            TooltipKeyParser.BindingNameResolver = ResolveBindingName;
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            PlayerProfile.ClientStarted += OnPlayerStarted;
            PlayerProfile.ClientStopped += OnPlayerStopped;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            PlayerProfile.ClientStarted -= OnPlayerStarted;
            PlayerProfile.ClientStopped -= OnPlayerStopped;
            _binder.Unbind();
        }

        private static string ResolveBindingName(string actionName, int bindingIndex) =>
            InputReader.Instance != null ? InputReader.Instance.GetBindingDisplayName(actionName, bindingIndex) : null;

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!this || !gameObject) return;

            string sceneName = scene.name;
            if (Array.IndexOf(destroyOnScenes, sceneName) >= 0)
            {
                //GameSettings gameSettings = Resources.Load<GameSettings>("GameSettings");
                //if (gameSettings != null) gameSettings.gameHasStarted = false;

                enabled = false;
                Destroy(gameObject, 0.01f);
                return;
            }

            if (Array.IndexOf(hideCursorOnScenes, sceneName) >= 0)
            {
                UICursorSimple instance = UICursorSimple.Instance;
                if (instance != null) instance.HideCursor();
            }

            ReplaceMainCamera();
            players.Clear();
        }

        private void Start() => ReplaceMainCamera();

        public void SetCrosshair(bool isEnabled) => crosshair.SetActive(isEnabled);

        private void OnPlayerStarted(NetworkIdentity identity)
        {
            RegisterPlayer(identity);
            if (identity.isLocalPlayer) _binder.Bind(identity, this);
        }

        private void OnPlayerStopped(NetworkIdentity identity)
        {
            UnregisterPlayer(identity);
            if (identity.isLocalPlayer) _binder.Unbind();
        }

        public void RegisterPlayer(NetworkIdentity identity)
        {
            PlayerReferences playerReferences = new PlayerReferences(identity);
            players.Add(playerReferences);
            OnNewPlayerRegistered?.Invoke(playerReferences);
        }

        public void UnregisterPlayer(NetworkIdentity identity) =>
            players.Remove(players.Find(player => player.identity == identity));

        private void ReplaceMainCamera()
        {
            if (mainCamera)
                Destroy(mainCamera.gameObject);

            mainCamera = Instantiate(Resources.Load<Camera>("Camera"), transform);
            _binder.SetCamera(mainCamera);
        }
    }
}
