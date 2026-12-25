// Put on the player root. Builds the PlayerContext and calls Init/Shutdown on every IPlayerFeature found on the root and
// its children. To add a feature: add a component implementing IPlayerFeature to the prefab (or call Register at runtime).
using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;

namespace FriendSloppy.PlayerFeatures
{
    [DisallowMultipleComponent]
    public sealed class PlayerFeatureHost : NetworkBehaviour
    {
        [Tooltip("Eye/camera pivot (child of the player root). Pitch is applied to it by the controller.")]
        [SerializeField] private Transform viewPoint;

        [Tooltip("Player rigidbody. Empty = the one on this object (if any).")]
        [SerializeField] private Rigidbody body;

        /// <summary>Raised on the local player's host after its features were initialised.</summary>
        public static event Action<PlayerFeatureHost> LocalPlayerReady;

        private readonly List<IPlayerFeature> _features = new List<IPlayerFeature>();
        private bool _initialized;

        private PlayerContext _context;

        /// <summary>Built on first access, so other components may use it from their own Awake.</summary>
        public PlayerContext Context => _context ??= new PlayerContext(
            gameObject, netIdentity, viewPoint ? viewPoint : transform, body ? body : GetComponent<Rigidbody>());

        public override void OnStartClient() => Initialize();

        // On a host the client path initialises (isLocalPlayer is only known there); the guard also covers any order.
        public override void OnStartServer()
        {
            if (!NetworkClient.active) Initialize();
        }

        public override void OnStopClient() => Shutdown();
        public override void OnStopServer() => Shutdown();

        // A client's scene change destroys the player without OnStopClient; features must still drop static subscriptions.
        private void OnDestroy() => Shutdown();

        /// <summary>The local camera of this player (also when the camera is replaced). Raises ViewCameraChanged.</summary>
        public void SetViewCamera(Camera camera) => Context.SetViewCamera(camera);

        /// <summary>Adds a feature created at runtime. Initialised immediately if the host already started.</summary>
        public void Register(IPlayerFeature feature)
        {
            if (feature == null || _features.Contains(feature)) return;

            _features.Add(feature);
            if (_initialized) feature.Init(Context);
        }

        private void Initialize()
        {
            if (_initialized) return;
            _initialized = true;

            foreach (IPlayerFeature feature in GetComponentsInChildren<IPlayerFeature>(true))
            {
                if (!_features.Contains(feature)) _features.Add(feature);
            }

            // Copy: a feature may call Register from inside Init.
            foreach (IPlayerFeature feature in _features.ToArray()) feature.Init(Context);

            if (Context.IsLocal) LocalPlayerReady?.Invoke(this);
        }

        private void Shutdown()
        {
            if (!_initialized) return;
            _initialized = false;

            foreach (IPlayerFeature feature in _features) feature.Shutdown();
            _features.Clear();
        }
    }
}
