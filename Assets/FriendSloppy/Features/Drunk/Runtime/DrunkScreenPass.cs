// Full-screen warp of the drunk effect, enqueued by DrunkEffect for the local view camera only (no renderer asset edit).
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace FriendSloppy.Features.Drunk
{
    internal sealed class DrunkScreenPass : ScriptableRenderPass
    {
        private static readonly int StrengthId = Shader.PropertyToID("_Strength");
        private static readonly int WaveId = Shader.PropertyToID("_Wave");
        private static readonly int SwirlId = Shader.PropertyToID("_Swirl");
        private static readonly int SwayId = Shader.PropertyToID("_Sway");

        private Material _material;
        private bool _missing;

        public DrunkScreenPass()
        {
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing; // screen-space overlay UI is drawn later
            requiresIntermediateTexture = true;
        }

        /// <returns>False if the shader cannot be used (warned once).</returns>
        public bool Setup(float strength, float wave, float swirl, float sway)
        {
            if (_missing) return false;
            if (!_material)
            {
                var shader = Resources.Load<Shader>("DrunkScreen");
                if (!shader || !shader.isSupported)
                {
                    _missing = true;
                    Debug.LogWarning("[Drunk] Resources/DrunkScreen shader is missing or unsupported: no screen effect.");
                    return false;
                }

                _material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }

            _material.SetFloat(StrengthId, strength);
            _material.SetFloat(WaveId, wave);
            _material.SetFloat(SwirlId, swirl);
            _material.SetFloat(SwayId, sway);
            return true;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            var resources = frameData.Get<UniversalResourceData>();
            if (resources.isActiveTargetBackBuffer) return;

            TextureHandle source = resources.activeColorTexture;
            TextureDesc description = renderGraph.GetTextureDesc(source);
            description.name = "_DrunkColor";
            description.clearBuffer = false;
            description.msaaSamples = MSAASamples.None;
            TextureHandle target = renderGraph.CreateTexture(description);

            renderGraph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(source, target, _material, 0), "Drunk");
            resources.cameraColor = target;
        }

        public void Dispose()
        {
            if (_material) CoreUtils.Destroy(_material);
        }
    }
}
