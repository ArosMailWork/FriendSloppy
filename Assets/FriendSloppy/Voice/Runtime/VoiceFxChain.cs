using System.Collections.Generic;
using UnityEngine;

namespace FriendSloppy.Voice
{
    /// <summary>Creates the FMOD DSPs of a preset and plugs them into one speaker's channel.</summary>
    public sealed class VoiceFxChain
    {
        readonly List<FMOD.DSP> active = new List<FMOD.DSP>();
        FMOD.Channel channel;

        public bool HasEffects => active.Count > 0;

        /// <summary>Replaces whatever is currently applied. preset == null or empty = clean voice.</summary>
        public void Apply(FMOD.Channel target, VoiceFxPreset preset)
        {
            Clear();
            channel = target;
            if (preset == null || !channel.hasHandle()) return;

            FMOD.System core = FMODUnity.RuntimeManager.CoreSystem;
            foreach (VoiceFxDsp def in preset.dsps)
            {
                if (core.createDSPByType(def.type, out FMOD.DSP dsp) != FMOD.RESULT.OK) continue;
                foreach (VoiceFxParam p in def.parameters) dsp.setParameterFloat(p.index, p.value);
                // HEAD = output end of the channel chain, so entries added later are processed later.
                if (channel.addDSP(FMOD.CHANNELCONTROL_DSP_INDEX.HEAD, dsp) == FMOD.RESULT.OK) active.Add(dsp);
                else dsp.release();
            }
        }

        public void Clear()
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                FMOD.DSP dsp = active[i];
                if (channel.hasHandle()) channel.removeDSP(dsp);
                dsp.release();
            }
            active.Clear();
        }
    }
}
