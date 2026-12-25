using System.Collections.Generic;
using UnityEngine;

namespace ProximityVoice
{
    /// <summary>Creates the FMOD DSPs of a preset and plugs them into one speaker's channel. A change can fade: the old
    /// effect glides out while the new one glides in (wet/dry mix). Call Tick every frame while fading.</summary>
    public sealed class VoiceFxChain
    {
        sealed class Layer
        {
            public VoiceFxPreset preset;
            public float weight, target, seconds;
            public readonly List<FMOD.DSP> dsps = new List<FMOD.DSP>();
        }

        readonly List<Layer> layers = new List<Layer>();
        FMOD.Channel channel;

        public bool HasEffects => layers.Count > 0;

        /// <summary>Changes the effect. preset == null or empty = clean voice. fadeSeconds 0 = switch at once.</summary>
        public void Apply(FMOD.Channel target, VoiceFxPreset preset, float fadeSeconds = 0f)
        {
            channel = target;
            if (preset != null && preset.dsps.Count == 0) preset = null;
            if (fadeSeconds <= 0f) Clear();

            Layer wanted = null;
            foreach (Layer layer in layers)
            {
                layer.target = 0f;
                layer.seconds = fadeSeconds;
                if (layer.preset == preset) wanted = layer; // still fading out: turn it around
            }

            if (preset == null) return;
            if (wanted == null)
            {
                wanted = new Layer { preset = preset, weight = fadeSeconds > 0f ? 0f : 1f, seconds = fadeSeconds };
                layers.Add(wanted);
                Create(wanted);
            }
            wanted.target = 1f;
        }

        /// <summary>The stream of this speaker (re)started: plug the current effects into its channel.</summary>
        public void Attach(FMOD.Channel target)
        {
            channel = target;
            foreach (Layer layer in layers)
                if (layer.dsps.Count == 0) Create(layer);
        }

        /// <summary>Advances the fades. Runs without a channel too, so a late stream start joins at the right point.</summary>
        public void Tick(float deltaTime)
        {
            for (int i = layers.Count - 1; i >= 0; i--)
            {
                Layer layer = layers[i];
                if (layer.weight != layer.target)
                {
                    layer.weight = VoiceFxFade.Step(layer.weight, layer.target, deltaTime, layer.seconds);
                    SetMix(layer);
                }
                else if (layer.target <= 0f) // one tick after reaching silence, so the mixer has ramped down
                {
                    Release(layer);
                    layers.RemoveAt(i);
                }
            }
        }

        public void Clear()
        {
            for (int i = layers.Count - 1; i >= 0; i--) Release(layers[i]);
            layers.Clear();
        }

        void Create(Layer layer)
        {
            if (!channel.hasHandle()) return;

            FMOD.System core = FMODUnity.RuntimeManager.CoreSystem;
            foreach (VoiceFxDsp def in layer.preset.dsps)
            {
                if (core.createDSPByType(def.type, out FMOD.DSP dsp) != FMOD.RESULT.OK) continue;
                foreach (VoiceFxParam p in def.parameters) dsp.setParameterFloat(p.index, p.value);
                VoiceFxFade.Mix(layer.weight, out float wet, out float dry);
                dsp.setWetDryMix(1f, wet, dry);
                // HEAD = output end of the channel chain, so entries added later are processed later.
                if (channel.addDSP(FMOD.CHANNELCONTROL_DSP_INDEX.HEAD, dsp) == FMOD.RESULT.OK) layer.dsps.Add(dsp);
                else dsp.release();
            }
        }

        static void SetMix(Layer layer)
        {
            VoiceFxFade.Mix(layer.weight, out float wet, out float dry);
            foreach (FMOD.DSP dsp in layer.dsps) dsp.setWetDryMix(1f, wet, dry);
        }

        void Release(Layer layer)
        {
            for (int i = layer.dsps.Count - 1; i >= 0; i--)
            {
                FMOD.DSP dsp = layer.dsps[i];
                if (channel.hasHandle()) channel.removeDSP(dsp);
                dsp.release();
            }
            layer.dsps.Clear();
        }
    }
}
