// Instruments, sound: plays a note at a point through FMOD (samples synthesized on first use, one per note), with the distance
// volume, the SFX slider and a cap on simultaneous notes. Local only: Instrument calls it on every copy.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using FMOD;
using FMODUnity;
using FriendSloppy.Audio;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace FriendSloppy.Features.Instruments
{
    public enum InstrumentSound { Piano, Harp }

    public static class InstrumentAudio
    {
        private const int MaxVoices = 24;              // oldest note is cut beyond this
        private const float ReferenceDistance = 1.5f;  // full volume up to here (m)
        private const float NoFmodRolloff = 10000f;    // FMOD only pans; the distance volume is InstrumentMaths.Rolloff

        private static readonly Dictionary<(InstrumentSound, int), (Sound sound, float pitch)> Loaded =
            new Dictionary<(InstrumentSound, int), (Sound, float)>();
        private static readonly List<Channel> Voices = new List<Channel>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Loaded.Clear(); // handles died with the previous FMOD system
            Voices.Clear();
        }

        public static void Play(InstrumentSound kind, int midi, Vector3 position, float volume, float range)
        {
            var core = RuntimeManager.CoreSystem;
            core.get3DListenerAttributes(0, out VECTOR ear, out _, out _, out _);
            // Set once at the start: notes are short.
            volume *= InstrumentMaths.Rolloff(Vector3.Distance(position, new Vector3(ear.x, ear.y, ear.z)), ReferenceDistance, range);
            DynamicAudioManager audio = DynamicAudioManager.Instance; // asking for a missing bus logs an error
            if (audio != null && audio.BusNames.Contains("SFX")) volume *= Mathf.Max(0f, audio.GetBusVolume("SFX"));
            if (volume <= 0f || !TryLoad(kind, midi, out var entry)) return;

            Voices.RemoveAll(v => v.isPlaying(out bool playing) != RESULT.OK || !playing);
            if (Voices.Count >= MaxVoices)
            {
                Voices[0].stop();
                Voices.RemoveAt(0);
            }

            core.getMasterChannelGroup(out ChannelGroup master); // the Master volume slider applies here
            if (core.playSound(entry.sound, master, true, out Channel channel) != RESULT.OK) return;

            VECTOR pos = position.ToFMODVector();
            VECTOR still = default;
            channel.set3DAttributes(ref pos, ref still);
            channel.setVolume(volume);
            channel.setPitch(entry.pitch);
            channel.setPaused(false);
            Voices.Add(channel);
        }

        private static bool TryLoad(InstrumentSound kind, int midi, out (Sound sound, float pitch) entry)
        {
            if (Loaded.TryGetValue((kind, midi), out entry)) return entry.sound.hasHandle();

            float frequency = InstrumentMaths.Frequency(midi), actual = frequency;
            float[] samples = kind == InstrumentSound.Harp
                ? InstrumentMaths.HarpSample(frequency, 2f, out actual)
                : InstrumentMaths.PianoSample(frequency, 1.6f);

            var bytes = new byte[samples.Length * sizeof(float)];
            Buffer.BlockCopy(samples, 0, bytes, 0, bytes.Length);
            var info = new CREATESOUNDEXINFO
            {
                cbsize = Marshal.SizeOf<CREATESOUNDEXINFO>(), length = (uint)bytes.Length,
                numchannels = 1, defaultfrequency = InstrumentMaths.SampleRate, format = SOUND_FORMAT.PCMFLOAT
            };
            RESULT result = RuntimeManager.CoreSystem.createSound(bytes,
                MODE.OPENMEMORY | MODE.OPENRAW | MODE.CREATESAMPLE | MODE._3D, ref info, out Sound sound);
            if (result == RESULT.OK) sound.set3DMinMaxDistance(NoFmodRolloff, NoFmodRolloff + 1f);
            else
            {
                Debug.LogWarning($"InstrumentAudio: cannot create the {kind} note {midi} ({result}).");
                sound = default;
            }

            entry = (sound, frequency / actual);
            Loaded[(kind, midi)] = entry; // a failure is cached too: one warning only
            return sound.hasHandle();
        }
    }
}
