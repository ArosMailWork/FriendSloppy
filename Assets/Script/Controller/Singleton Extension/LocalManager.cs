using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;
using UnityEngine.SceneManagement;
using FriendSloppy.Core;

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

    protected override void OnAwake()
    {
        base.OnAwake();
        DontDestroyOnLoad(gameObject);

        //if (!playerBuffUI) playerBuffUI = GetComponentInChildren<PlayerBuffUI>();

        if (!interactionUIPanel) interactionUIPanel = GetComponentInChildren<InteractionUIPanel>();
        if (!heldItemActionPanel) heldItemActionPanel = GetComponentInChildren<HeldItemActionPanel>();
    }

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;

    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!this || !gameObject) return;

        string sceneName = scene.name;
        if (sceneName == "NetworkSetupScene" || sceneName == "MainMenuScene")
        {
            //GameSettings gameSettings = Resources.Load<GameSettings>("GameSettings");
            //if (gameSettings != null) gameSettings.gameHasStarted = false;

            enabled = false;
            Destroy(gameObject, 0.01f);
            return;
        }

        if (sceneName == "HomeScene")
        {
            UICursorSimple instance = UICursorSimple.Instance;
            if (instance != null) instance.HideCursor();
        }

        ReplaceMainCamera();
        players.Clear();
    }

    private void Start() => ReplaceMainCamera();

    public void SetCrosshair(bool isEnabled) => crosshair.SetActive(isEnabled);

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
    }
}