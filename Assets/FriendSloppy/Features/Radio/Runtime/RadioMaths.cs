// Pure maths of the radio: where in the loop everyone should be, and how loud it is. Used by Radio and its tests.
using System;
using System.Collections.Generic;
using FriendSloppy.Audio;
using FriendSloppy.Voice;

namespace FriendSloppy.Features.Radio
{
    public static class RadioMaths
    {
        /// <summary>Seconds into the loop at network time <paramref name="now"/> for music switched on at <paramref name="since"/>.</summary>
        public static double LoopPosition(double now, double since, double length)
        {
            if (length <= 0) return 0;
            double position = (now - since) % length;
            return position < 0 ? position + length : position;
        }

        /// <summary>Distance between two loop positions (s), the short way round the seam.</summary>
        public static double Drift(double a, double b, double length)
        {
            double difference = Math.Abs(a - b);
            return Math.Min(difference, length - difference);
        }

        /// <summary>Volume at this distance: the voice curve x the radio's own trim x the player's volume setting.</summary>
        public static float Gain(float distance, float trim, float setting) => VoiceSpatial.DistanceGain(distance) * trim * setting;

        /// <summary>The "Music" volume setting, else "SFX", else 1 (those buses exist only once FMOD banks have them).
        /// Master is not included: the radio plays on the master group, so it already applies there.</summary>
        public static float SettingVolume(List<DynamicAudioManager.BusConfig> buses)
        {
            DynamicAudioManager.BusConfig bus = Find(buses, "Music") ?? Find(buses, "SFX");
            if (bus == null) return 1f;
            return bus.Muted ? 0f : bus.Volume;
        }

        // A plain loop: this runs every frame and must not allocate.
        private static DynamicAudioManager.BusConfig Find(List<DynamicAudioManager.BusConfig> buses, string name)
        {
            for (int i = 0; i < buses.Count; i++)
            {
                if (buses[i].FriendlyName == name) return buses[i];
            }

            return null;
        }
    }
}
