// Graphics tab: quality preset (QualityPresets), render scale, anti-aliasing (camera: Off/FXAA/SMAA), MSAA,
// shadow distance, lamp shadows (read by scenes through LampShadows).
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
        private static readonly string[] LampShadowNames = { "Off", "1 lamp", "2 lamps", "4 lamps" }; // LampShadowCounts

        /// <summary>How many lamps may cast shadows (0 when the settings are not installed).</summary>
        public static int LampShadows => QualityPresets.LampShadowCounts[
            Mathf.Clamp((int)SettingsService.Get("graphics.lampShadows"), 0, QualityPresets.LampShadowCounts.Length - 1)];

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
            float[] high = QualityPresets.Presets[QualityPresets.Default]; // a new player starts on High
            SettingsService.Register(new SettingDef
            {
                Id = "graphics.renderScale", Category = c, Label = "Render scale", Order = 1, Type = SettingType.Slider,
                Default = high[0], Min = 0.5f, Max = 1.5f, Step = 0.05f, Format = SettingDef.Percent,
                Apply = v => { if (_copy) _copy.renderScale = v; },
            });
            SettingsService.Register(new SettingDef
            {
                Id = "graphics.aa", Category = c, Label = "Anti-aliasing", Order = 2, Type = SettingType.Choice,
                Options = AaNames, Default = high[1], Apply = _ => ApplyAntiAliasing(),
            });
            SettingsService.Register(new SettingDef
            {
                Id = "graphics.msaa", Category = c, Label = "MSAA", Order = 3, Type = SettingType.Choice,
                Options = MsaaNames, Default = high[2],
                Apply = v => { if (_copy) _copy.msaaSampleCount = MsaaSamples[Mathf.Clamp((int)v, 0, MsaaSamples.Length - 1)]; },
            });
            SettingsService.Register(new SettingDef
            {
                Id = "graphics.shadowDistance", Category = c, Label = "Shadow distance", Tooltip = "0 turns shadows off.", Order = 4,
                Type = SettingType.Slider, Default = high[3], Min = 0f, Max = 150f, Step = 5f,
                Format = v => v <= 0f ? "Off" : Mathf.RoundToInt(v) + " m",
                Apply = v => { if (_copy) _copy.shadowDistance = v; },
            });
            SettingsService.Register(new SettingDef
            {
                Id = "graphics.lampShadows", Category = c, Label = "Lamp shadows", Tooltip = "How many nearby lamps cast shadows.",
                Order = 5, Type = SettingType.Choice, Options = LampShadowNames, Default = high[4],
                Apply = v => ApplyShadowAtlas((int)v),
            });
            // Registered last, first in the list. Never stored: it always shows what the rows below add up to.
            SettingsService.Register(new SettingDef
            {
                Id = "graphics.quality", Category = c, Label = "Quality", Order = 0, Type = SettingType.Choice,
                Options = QualityPresets.Names, LastOptionIsStatus = true, Default = QualityPresets.Default,
                SessionOnly = true, Load = () => QualityPresets.Match(SettingsService.Get),
                Apply = v => QualityPresets.Apply((int)v, SettingsService.Get, (id, value) => SettingsService.Set(id, value, false)),
            });
        }

        // Each shadowed lamp is a point light: 6 maps of 512 px. A 2048 atlas holds 16 maps (2 lamps), 4096 holds 64.
        private static void ApplyShadowAtlas(int option)
        {
            if (_copy == null) return;

            int lamps = QualityPresets.LampShadowCounts[Mathf.Clamp(option, 0, QualityPresets.LampShadowCounts.Length - 1)];
            _copy.additionalLightsShadowmapResolution = lamps > 2 ? 4096 : 2048;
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
