// Graphics tab: render scale, anti-aliasing (camera: Off/FXAA/SMAA), MSAA, shadow distance.
// Works on a RUNTIME COPY of the active URP asset (the asset on disk is never touched; the original is restored on quit).
// Delete this file to remove the group.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace FriendSloppy.Settings
{
    public static class GraphicsSettingsGroup
    {
        private static UniversalRenderPipelineAsset _copy;
        private static RenderPipelineAsset _originalQuality; // may be null (= project default pipeline was used)
        private static readonly string[] AaNames = { "Off", "FXAA", "SMAA" };
        private static readonly int[] MsaaSamples = { 1, 2, 4, 8 };
        private static readonly string[] MsaaNames = { "Off", "2x", "4x", "8x" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _copy = null; _originalQuality = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void Install()
        {
            RenderPipelineAsset active = QualitySettings.renderPipeline != null
                ? QualitySettings.renderPipeline : UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline;
            if (!(active is UniversalRenderPipelineAsset urp)) return;

            _originalQuality = QualitySettings.renderPipeline;
            _copy = Object.Instantiate(urp);
            _copy.name = urp.name + " (runtime copy)";
            QualitySettings.renderPipeline = _copy;
            Application.quitting += Restore;
            SceneManager.sceneLoaded += (_, __) => ApplyAntiAliasing();

            string c = SettingCategories.Graphics;
            SettingsService.Register(new SettingDef
            {
                Id = "graphics.renderScale", Category = c, Label = "Render scale", Order = 0, Type = SettingType.Slider,
                Default = Mathf.Clamp(urp.renderScale, 0.5f, 1.5f), Min = 0.5f, Max = 1.5f, Step = 0.05f, Format = SettingDef.Percent,
                Apply = v => { if (_copy) _copy.renderScale = v; },
            });
            SettingsService.Register(new SettingDef
            {
                Id = "graphics.aa", Category = c, Label = "Anti-aliasing", Order = 1, Type = SettingType.Choice,
                Options = AaNames, Default = 1f, Apply = _ => ApplyAntiAliasing(),
            });
            SettingsService.Register(new SettingDef
            {
                Id = "graphics.msaa", Category = c, Label = "MSAA", Order = 2, Type = SettingType.Choice,
                Options = MsaaNames, Default = Mathf.Max(0, System.Array.IndexOf(MsaaSamples, urp.msaaSampleCount)),
                Apply = v => { if (_copy) _copy.msaaSampleCount = MsaaSamples[Mathf.Clamp((int)v, 0, MsaaSamples.Length - 1)]; },
            });
            SettingsService.Register(new SettingDef
            {
                Id = "graphics.shadowDistance", Category = c, Label = "Shadow distance", Tooltip = "0 turns shadows off.", Order = 3,
                Type = SettingType.Slider, Default = Mathf.Clamp(urp.shadowDistance, 0f, 150f), Min = 0f, Max = 150f, Step = 5f,
                Format = v => v <= 0f ? "Off" : Mathf.RoundToInt(v) + " m",
                Apply = v => { if (_copy) _copy.shadowDistance = v; },
            });
        }

        private static void ApplyAntiAliasing()
        {
            int mode = Mathf.Clamp((int)SettingsService.Get("graphics.aa"), 0, 2);
            AntialiasingMode value = mode == 1 ? AntialiasingMode.FastApproximateAntialiasing
                : mode == 2 ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.None;

            foreach (Camera cam in Camera.allCameras)
            {
                if (cam.cameraType != CameraType.Game) continue;
                cam.GetUniversalAdditionalCameraData().antialiasing = value;
            }
        }

        private static void Restore()
        {
            Application.quitting -= Restore;
            if (_copy == null) return;

            QualitySettings.renderPipeline = _originalQuality;
            Object.Destroy(_copy);
            _copy = null;
        }
    }
}
