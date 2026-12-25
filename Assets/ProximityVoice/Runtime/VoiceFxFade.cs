// Pure maths of the voice effect fade: a layer's weight moves to its target, and the weight becomes the DSP wet/dry mix.
using UnityEngine;

namespace ProximityVoice
{
    public static class VoiceFxFade
    {
        /// <summary>Weight after <paramref name="deltaTime"/>; a full 0..1 glide takes <paramref name="seconds"/> (0 = at once).</summary>
        public static float Step(float weight, float target, float deltaTime, float seconds) =>
            seconds <= 0f ? target : Mathf.MoveTowards(weight, target, deltaTime / seconds);

        /// <summary>FMOD wet/dry levels of one DSP: weight 0 = voice untouched, 1 = full effect.</summary>
        public static void Mix(float weight, out float wet, out float dry)
        {
            wet = Mathf.Clamp01(weight);
            dry = 1f - wet;
        }
    }
}
