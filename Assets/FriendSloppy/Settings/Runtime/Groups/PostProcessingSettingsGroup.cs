// Post Processing tab: toggles for Bloom, Motion blur, Vignette, Film grain, Depth of field, Chromatic aberration + Brightness.
// A persistent global Volume (high priority, runtime profile) sits on top of the scene volumes: "off" = the effect is forced to zero,
// "on" = our override is inactive so the scene's own values apply. Add an effect = one line in Effects. Delete this file to remove the group.
using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FriendSloppy.Settings
{
    public static class PostProcessingSettingsGroup
    {
        private sealed class Effect
        {
            public string Id, Label;
            public Func<VolumeProfile, VolumeComponent> Create; // adds the override that forces the effect off
        }

        private static readonly Effect[] Effects =
        {
            new Effect { Id = "bloom", Label = "Bloom", Create = p => { var e = p.Add<Bloom>(false); e.intensity.Override(0f); return e; } },
            new Effect { Id = "motionBlur", Label = "Motion blur", Create = p => { var e = p.Add<MotionBlur>(false); e.intensity.Override(0f); return e; } },
            new Effect { Id = "vignette", Label = "Vignette", Create = p => { var e = p.Add<Vignette>(false); e.intensity.Override(0f); return e; } },
            new Effect { Id = "filmGrain", Label = "Film grain", Create = p => { var e = p.Add<FilmGrain>(false); e.intensity.Override(0f); return e; } },
            new Effect { Id = "depthOfField", Label = "Depth of field", Create = p => { var e = p.Add<DepthOfField>(false); e.mode.Override(DepthOfFieldMode.Off); return e; } },
            new Effect { Id = "chromaticAberration", Label = "Chromatic aberration", Create = p => { var e = p.Add<ChromaticAberration>(false); e.intensity.Override(0f); return e; } },
        };

        private static VolumeProfile _profile;
        private static ColorAdjustments _colorAdjustments;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _profile = null; _colorAdjustments = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void Install()
        {
            var go = new GameObject("SettingsPostProcessVolume") { hideFlags = HideFlags.HideInHierarchy };
            UnityEngine.Object.DontDestroyOnLoad(go);
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1000f;
            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = _profile;
            _colorAdjustments = _profile.Add<ColorAdjustments>(false);
            _colorAdjustments.active = false;

            string c = SettingCategories.PostProcessing;
            int order = 0;
            foreach (Effect effect in Effects)
            {
                VolumeComponent forceOff = effect.Create(_profile);
                forceOff.active = false;
                SettingsService.Register(new SettingDef
                {
                    Id = "post." + effect.Id, Category = c, Label = effect.Label, Order = order++, Type = SettingType.Toggle,
                    Default = 1f, Apply = v => forceOff.active = v < 0.5f,
                });
            }

            SettingsService.Register(new SettingDef
            {
                Id = "post.brightness", Category = c, Label = "Brightness", Tooltip = "Exposure offset in stops; 0 = scene default.",
                Order = order, Type = SettingType.Slider, Default = 0f, Min = -2f, Max = 2f, Step = 0.1f,
                Format = v => v.ToString("+0.0;-0.0;0"),
                Apply = v =>
                {
                    _colorAdjustments.active = !Mathf.Approximately(v, 0f);
                    _colorAdjustments.postExposure.Override(v);
                },
            });
        }
    }
}
