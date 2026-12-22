// Composition root glue: connects the local player's features to the HUD. The core only handles the camera; every HUD part is an
// IHudBinding listed in _bindings below. To drop a feature's HUD, delete its *HudBinding file and its line in the list.
// Bindings look features up with context.Get<T>() and do nothing when the feature is not on the player prefab.
using Mirror;
using UnityEngine;
using FriendSloppy.PlayerFeatures;

namespace FriendSloppy.App
{
    /// <summary>One HUD part wired to one player feature (implemented in this assembly, see Interact/HandItems bindings).</summary>
    internal interface IHudBinding
    {
        void Bind(PlayerContext context, LocalManager manager);
        void Unbind();
        void SetCamera(Camera camera);
    }

    public sealed class LocalPlayerBinder
    {
        // Register HUD parts here.
        private readonly IHudBinding[] _bindings =
        {
            new InteractHudBinding(),
            new HandItemsHudBinding()
        };

        private PlayerFeatureHost _host;

        public bool IsBound => _host != null;

        /// <summary>Connects the local player's features to the UI owned by <paramref name="manager"/>.</summary>
        public void Bind(NetworkIdentity player, LocalManager manager)
        {
            Unbind();
            if (!player.TryGetComponent(out _host)) return;

            foreach (IHudBinding binding in _bindings) binding.Bind(_host.Context, manager);
            SetCamera(manager.mainCamera);
        }

        public void Unbind()
        {
            foreach (IHudBinding binding in _bindings) binding.Unbind();
            _host = null;
        }

        /// <summary>Gives the bound player and world-space UI the (new) main camera.</summary>
        public void SetCamera(Camera camera)
        {
            if (_host != null) _host.SetViewCamera(camera);
            foreach (IHudBinding binding in _bindings) binding.SetCamera(camera);
        }
    }
}
