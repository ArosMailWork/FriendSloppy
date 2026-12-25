// Pure maths of the radio: where in the loop everyone should be, and how loud it is. Used by Radio and its tests.
using System;
using System.Collections.Generic;
using FriendSloppy.Audio;
using ProximityVoice;

namespace FriendSloppy.Features.Radio
{
    public static class RadioMaths
    {
        private const double Tolerance = 0.05; // s; smaller offsets are left alone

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

        /// <summary>Playback speed that eases a small offset away without an audible jump: 1 % faster when behind, slower when ahead.</summary>
        public static float CatchUpPitch(double position, double expected, double length)
        {
            double behind = (expected - position) % length;
            if (behind > length / 2) behind -= length;
            else if (behind < -length / 2) behind += length;
            return behind > Tolerance ? 1.01f : behind < -Tolerance ? 0.99f : 1f;
        }

        /// <summary>Ear levels and distance volume of the radio. <paramref name="carried"/> = the listener's own radio: it is
        /// less than 1 m from the ears (both nearly equal, full level), so it gets a fixed place at the right side instead.</summary>
        public static float Hear(bool carried, float side, float distance, float distanceGain, float carriedSide, float carriedVolume,
            out float left, out float right)
        {
            // FullDistance is beyond the near field, so the fixed side applies in full.
            VoiceSpatial.Ears(carried ? carriedSide : side, carried ? VoiceSpatial.FullDistance : distance, out left, out right);
            return carried ? carriedVolume : distanceGain;
        }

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
