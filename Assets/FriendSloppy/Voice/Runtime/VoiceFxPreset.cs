using System;
using System.Collections.Generic;
using UnityEngine;

namespace FriendSloppy.Voice
{
    [Serializable]
    public struct VoiceFxParam
    {
        [Tooltip("Index inside the FMOD DSP parameter enum (e.g. FMOD.DSP_PITCHSHIFT.PITCH = 0).")]
        public int index;
        public float value;

        public VoiceFxParam(int index, float value) { this.index = index; this.value = value; }
    }

    [Serializable]
    public class VoiceFxDsp
    {
        public FMOD.DSP_TYPE type = FMOD.DSP_TYPE.PITCHSHIFT;
        public List<VoiceFxParam> parameters = new List<VoiceFxParam>();

        public VoiceFxDsp() { }
        public VoiceFxDsp(FMOD.DSP_TYPE type, params VoiceFxParam[] p)
        {
            this.type = type;
            parameters.AddRange(p);
        }
    }

    /// <summary>
    /// An ordered list of FMOD built-in DSPs with parameter values. The first entry is processed first.
    /// All clients must use the same preset list order (index is what is synchronised over the network).
    /// </summary>
    [CreateAssetMenu(menuName = "FriendSloppy/Voice FX Preset", fileName = "VoiceFxPreset")]
    public class VoiceFxPreset : ScriptableObject
    {
        public string displayName = "Default";
        public List<VoiceFxDsp> dsps = new List<VoiceFxDsp>();

        // ---- Built-in examples (parameter enums: FMOD.DSP_PITCHSHIFT, DSP_DISTORTION, DSP_ECHO, DSP_LOWPASS, ...) ----
        // Default  : no DSP.
        // Chipmunk : PITCHSHIFT pitch 1.6.
        // Deep     : PITCHSHIFT pitch 0.7.
        // Radio    : HIGHPASS 600 Hz -> LOWPASS 3400 Hz -> DISTORTION 0.35.
        // Wobble   : TREMOLO 5 Hz depth 0.9 -> FLANGE mix 50 / depth 0.6 / rate 1 Hz.
        // Drunk    : PITCHSHIFT 0.88 -> FLANGE (slow, deep sweep = wavering pitch) -> LOWPASS 3000 Hz (slurred) -> DISTORTION 0.12.
        // Robot    : ECHO delay 18 ms, feedback 55 %, dry 0 dB, wet -3 dB -> DISTORTION 0.2.
        public static VoiceFxPreset[] CreateBuiltIns()
        {
            return new[]
            {
                Make("Default"),
                Make("Chipmunk", new VoiceFxDsp(FMOD.DSP_TYPE.PITCHSHIFT,
                    new VoiceFxParam((int)FMOD.DSP_PITCHSHIFT.PITCH, 1.6f))),
                Make("Deep", new VoiceFxDsp(FMOD.DSP_TYPE.PITCHSHIFT,
                    new VoiceFxParam((int)FMOD.DSP_PITCHSHIFT.PITCH, 0.7f))),
                Make("Radio",
                    new VoiceFxDsp(FMOD.DSP_TYPE.HIGHPASS, new VoiceFxParam((int)FMOD.DSP_HIGHPASS.CUTOFF, 600f)),
                    new VoiceFxDsp(FMOD.DSP_TYPE.LOWPASS, new VoiceFxParam((int)FMOD.DSP_LOWPASS.CUTOFF, 3400f)),
                    new VoiceFxDsp(FMOD.DSP_TYPE.DISTORTION, new VoiceFxParam((int)FMOD.DSP_DISTORTION.LEVEL, 0.35f))),
                Make("Wobble",
                    new VoiceFxDsp(FMOD.DSP_TYPE.TREMOLO,
                        new VoiceFxParam((int)FMOD.DSP_TREMOLO.FREQUENCY, 5f),
                        new VoiceFxParam((int)FMOD.DSP_TREMOLO.DEPTH, 0.9f)),
                    new VoiceFxDsp(FMOD.DSP_TYPE.FLANGE,
                        new VoiceFxParam((int)FMOD.DSP_FLANGE.MIX, 50f),
                        new VoiceFxParam((int)FMOD.DSP_FLANGE.DEPTH, 0.6f),
                        new VoiceFxParam((int)FMOD.DSP_FLANGE.RATE, 1f))),
                Make("Robot",
                    new VoiceFxDsp(FMOD.DSP_TYPE.ECHO,
                        new VoiceFxParam((int)FMOD.DSP_ECHO.DELAY, 18f),
                        new VoiceFxParam((int)FMOD.DSP_ECHO.FEEDBACK, 55f),
                        new VoiceFxParam((int)FMOD.DSP_ECHO.DRYLEVEL, 0f),
                        new VoiceFxParam((int)FMOD.DSP_ECHO.WETLEVEL, -3f)),
                    new VoiceFxDsp(FMOD.DSP_TYPE.DISTORTION, new VoiceFxParam((int)FMOD.DSP_DISTORTION.LEVEL, 0.2f))),
                Make("Drunk",
                    new VoiceFxDsp(FMOD.DSP_TYPE.PITCHSHIFT, new VoiceFxParam((int)FMOD.DSP_PITCHSHIFT.PITCH, 0.88f)),
                    new VoiceFxDsp(FMOD.DSP_TYPE.FLANGE,
                        new VoiceFxParam((int)FMOD.DSP_FLANGE.MIX, 60f),
                        new VoiceFxParam((int)FMOD.DSP_FLANGE.DEPTH, 1f),
                        new VoiceFxParam((int)FMOD.DSP_FLANGE.RATE, 0.3f)),
                    new VoiceFxDsp(FMOD.DSP_TYPE.LOWPASS, new VoiceFxParam((int)FMOD.DSP_LOWPASS.CUTOFF, 3000f)),
                    new VoiceFxDsp(FMOD.DSP_TYPE.DISTORTION, new VoiceFxParam((int)FMOD.DSP_DISTORTION.LEVEL, 0.12f))),
            };
        }

        static VoiceFxPreset Make(string name, params VoiceFxDsp[] dsps)
        {
            var p = CreateInstance<VoiceFxPreset>();
            p.name = name;
            p.displayName = name;
            p.dsps.AddRange(dsps);
            return p;
        }
    }
}
