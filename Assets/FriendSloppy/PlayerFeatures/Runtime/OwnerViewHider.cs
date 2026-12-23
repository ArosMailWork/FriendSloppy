// Keeps the local player's own body out of their first-person camera: renderers under the listed roots only cast
// shadows while that camera renders, so mirrors and other cameras still see the whole player. Add a root to hide more.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FriendSloppy.PlayerFeatures
{
    public class OwnerViewHider : MonoBehaviour, IPlayerFeature
    {
        [SerializeField] private Transform[] roots; // children added later are hidden too

        private readonly List<Renderer> _found = new List<Renderer>();
        private readonly List<(Renderer renderer, ShadowCastingMode mode)> _hidden = new List<(Renderer, ShadowCastingMode)>();
        private PlayerContext _ctx;

        public void Init(PlayerContext context)
        {
            if (!context.IsLocal) return;

            _ctx = context;
            RenderPipelineManager.beginCameraRendering += Hide;
            RenderPipelineManager.endCameraRendering += Restore;
        }

        public void Shutdown()
        {
            RenderPipelineManager.beginCameraRendering -= Hide;
            RenderPipelineManager.endCameraRendering -= Restore;
            _ctx = null;
        }

        private void OnDestroy() => Shutdown();

        private void Hide(ScriptableRenderContext _, Camera cam)
        {
            if (_ctx == null || cam != _ctx.ViewCamera) return;

            foreach (Transform root in roots)
            {
                if (root == null) continue;
                root.GetComponentsInChildren(_found);
                foreach (Renderer r in _found)
                {
                    _hidden.Add((r, r.shadowCastingMode));
                    r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                }
            }
        }

        private void Restore(ScriptableRenderContext _, Camera cam)
        {
            foreach ((Renderer renderer, ShadowCastingMode mode) in _hidden)
                if (renderer != null) renderer.shadowCastingMode = mode;
            _hidden.Clear();
        }
    }
}
