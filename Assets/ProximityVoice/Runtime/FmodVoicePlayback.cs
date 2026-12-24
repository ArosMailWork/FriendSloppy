using System;
using System.Runtime.InteropServices;
using FMOD;
using FMODUnity;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace ProximityVoice
{
    /// <summary>
    /// Plays ONE remote speaker through FMOD Core: Opus packets (fed from UniVoice) -> jitter buffer -> FMOD user
    /// stream sound (pcmreadcallback) on the shared "Voice" channel group -> optional DSP chain.
    /// The one that plays your own voice back uses a group of its own, outside the echo canceller's reference.
    /// Everything except the PCM read callback runs on the Unity main thread.
    /// </summary>
    public sealed class FmodVoicePlayback : IDisposable
    {
        // ---- shared "Voice" channel group ----------------------------------------------------------------------
        // Stands in for volume 0 (-80 dB, not heard): at 0 FMOD makes the voice virtual and stops reading its stream,
        // which freezes the level meter of a far or turned-down speaker.
        const float InaudibleVolume = 0.0001f;

        static ChannelGroup voiceGroup;
        static ChannelGroup ownGroup; // hear-yourself: not tapped, or the echo canceller would remove your live voice
        static DSP limiter;
        static float groupVolume = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { voiceGroup = ownGroup = default; limiter = default; groupVolume = 1f; }

        public static bool IsFmodReady => RuntimeManager.IsInitialized;

        /// <summary>The FMOD channel group that all voices play on. Route it / add DSPs to it for global effects.</summary>
        public static ChannelGroup VoiceGroup
        {
            get
            {
                if (!voiceGroup.hasHandle() && IsFmodReady)
                {
                    RuntimeManager.CoreSystem.createChannelGroup("Voice", out voiceGroup);
                    voiceGroup.setVolume(Mathf.Clamp(groupVolume, InaudibleVolume, 1f));
                    AddLimiter();
                    VoiceReference.Attach(voiceGroup); // after the limiter: exactly what is played
                }
                return voiceGroup;
            }
        }

        // No group limiter: it holds one voice only, which the jitter buffer already limits.
        static ChannelGroup OwnGroup
        {
            get
            {
                if (!ownGroup.hasHandle() && IsFmodReady)
                {
                    RuntimeManager.CoreSystem.createChannelGroup("OwnVoice", out ownGroup);
                    ownGroup.setVolume(Mathf.Clamp(groupVolume, InaudibleVolume, 1f));
                }
                return ownGroup;
            }
        }

        public static void SetGroupVolume(float volume)
        {
            groupVolume = volume;
            if (voiceGroup.hasHandle()) voiceGroup.setVolume(Mathf.Clamp(volume, InaudibleVolume, 1f)); // above 1: see Place
            if (ownGroup.hasHandle()) ownGroup.setVolume(Mathf.Clamp(volume, InaudibleVolume, 1f));
        }

        // Several loud speakers at once must not clip. (One boosted voice is limited before it gets here.)
        static void AddLimiter()
        {
            if (RuntimeManager.CoreSystem.createDSPByType(DSP_TYPE.LIMITER, out limiter) != RESULT.OK) return;
            limiter.setParameterFloat((int)DSP_LIMITER.CEILING, -1f);
            voiceGroup.addDSP(CHANNELCONTROL_DSP_INDEX.HEAD, limiter);
        }

        /// <summary>Releases the shared groups (call when the manager is destroyed).</summary>
        public static void ReleaseGroup()
        {
            if (voiceGroup.hasHandle())
            {
                VoiceReference.Detach(voiceGroup);
                if (limiter.hasHandle()) { voiceGroup.removeDSP(limiter); limiter.release(); }
                voiceGroup.release();
            }
            limiter = default;
            voiceGroup = default;
            if (ownGroup.hasHandle()) ownGroup.release();
            ownGroup = default;
        }

        // ---- PCM read callback (FMOD mixer thread!) -------------------------------------------------------------
        // Static + kept in a static field so the native function pointer stays valid; the instance is found
        // through the sound's userdata (a GCHandle to 'this').
        static readonly SOUND_PCMREAD_CALLBACK PcmReadDelegate = PcmRead;

        [AOT.MonoPInvokeCallback(typeof(SOUND_PCMREAD_CALLBACK))]
        static RESULT PcmRead(IntPtr soundPtr, IntPtr data, uint dataLen)
        {
            try
            {
                var snd = new Sound(soundPtr);
                if (snd.getUserData(out IntPtr user) != RESULT.OK || user == IntPtr.Zero) return RESULT.OK;
                var self = GCHandle.FromIntPtr(user).Target as FmodVoicePlayback;
                if (self == null) return RESULT.OK;

                int wanted = (int)(dataLen / sizeof(float));
                if (self.callbackScratch.Length < wanted) self.callbackScratch = new float[wanted]; // rare, grows once
                self.jitter.Read(self.callbackScratch, wanted, DateTime.UtcNow.Ticks);
                self.blockLevel = Meter(self.callbackScratch, wanted, self.jitter.Gain);
                Marshal.Copy(self.callbackScratch, 0, data, wanted);
            }
            catch (Exception) { /* never let managed exceptions cross into native FMOD */ }
            return RESULT.OK;
        }

        // The meter shows the voice as it was sent, without the boost.
        static float Meter(float[] samples, int count, float boost)
        {
            float sum = 0f;
            for (int i = 0; i < count; i++) sum += samples[i] * samples[i];
            return MicLevelMeter.FromRms(Mathf.Sqrt(sum / count) / boost);
        }

        // ---- instance ---------------------------------------------------------------------------------------------
        const int StreamRate = VoiceCodec.SampleRate;
        readonly VoiceFxChain fx = new VoiceFxChain();
        readonly VoiceJitterBuffer jitter = new VoiceJitterBuffer();
        float[] callbackScratch = new float[2048];
        readonly bool ownVoice;

        public FmodVoicePlayback() { }
        internal FmodVoicePlayback(bool ownVoice) => this.ownVoice = ownVoice;

        GCHandle selfHandle;
        Sound sound;
        Channel channel;
        bool started, disposed;
        float lastFeedTime = -999f;
        volatile float blockLevel; // loudness of the last decoded block, written by the FMOD thread
        float fullLevelDistance = VoiceSpatial.FullDistance, maxDistance = VoiceSpatial.SilentDistance;
        AnimationCurve falloff = VoiceSpatial.DefaultFalloff();
        VoiceFxPreset pendingFx;

        /// <summary>True once the FMOD stream of this speaker has started.</summary>
        public bool IsPlaying => started;

        /// <summary>True while audio arrived within the last 250 ms.</summary>
        public bool IsSpeaking { get; private set; }

        /// <summary>Smoothed loudness 0..1 of the received voice, same scale as the mic meter. Measured before volume
        /// and distance, so it shows how loud the speaker talks.</summary>
        public float Level { get; private set; }

        public void SetDistances(float fullLevel, float max, AnimationCurve curve)
        {
            fullLevelDistance = fullLevel;
            maxDistance = max;
            falloff = curve;
        }

        /// <summary>Main thread. Queue one received Opus packet with the sender's media timestamp.</summary>
        public void Feed(long timestamp, byte[] packet)
        {
            if (disposed) return;
            lastFeedTime = Time.unscaledTime;
            jitter.Push(timestamp, packet, DateTime.UtcNow.Ticks);
        }

        public void SetFx(VoiceFxPreset preset)
        {
            pendingFx = preset;
            if (channel.hasHandle()) fx.Apply(channel, preset);
        }

        /// <summary>Call every frame from Update. source == null in 3D mode = position unknown yet (silent).</summary>
        public void Tick(Transform source, float volume, bool global)
        {
            if (disposed) return;
            IsSpeaking = Time.unscaledTime - lastFeedTime < 0.25f;
            Level = MicLevelMeter.Smooth(Level, IsSpeaking ? blockLevel : 0f, Time.unscaledDeltaTime);

            if (!started)
            {
                // Start lazily on the first audible data so idle speakers cost no FMOD channel.
                if (!IsSpeaking || !IsFmodReady) return;
                if (!StartStream()) return;
            }

            Place(source, volume, global);
        }

        // The stream is 2D: distance and direction are applied here (see VoiceSpatial), not by FMOD's panner, which
        // loses 3 dB straight ahead and puts a speaker at the side into one ear only.
        void Place(Transform source, float volume, bool global)
        {
            float left = 1f, right = 1f;
            if (!global)
            {
                if (source == null) volume = 0f;
                else
                {
                    RuntimeManager.CoreSystem.get3DListenerAttributes(0, out VECTOR p, out _, out VECTOR f, out VECTOR u);
                    Vector3 to = source.position - new Vector3(p.x, p.y, p.z);
                    float distance = to.magnitude;
                    Vector3 earRight = Vector3.Cross(new Vector3(u.x, u.y, u.z), new Vector3(f.x, f.y, f.z)).normalized;
                    VoiceSpatial.Ears(distance > 0f ? Vector3.Dot(to / distance, earRight) : 0f, distance, out left, out right);
                    volume *= VoiceSpatial.DistanceGain(distance, fullLevelDistance, maxDistance, falloff);
                }
            }
            channel.setMixLevelsOutput(left, right, 0f, 0f, 0f, 0f, 0f, 0f);
            // FMOD only turns down; what goes above 100 % is amplified and limited by the jitter buffer.
            volume *= Mathf.Max(groupVolume, 1f);
            jitter.Gain = Mathf.Max(volume, 1f);
            channel.setVolume(Mathf.Clamp(volume, InaudibleVolume, 1f));
        }

        bool StartStream()
        {
            FMOD.System core = RuntimeManager.CoreSystem;
            ChannelGroup group = ownVoice ? OwnGroup : VoiceGroup;
            if (!group.hasHandle()) return false;

            selfHandle = GCHandle.Alloc(this);
            var info = new CREATESOUNDEXINFO
            {
                cbsize = Marshal.SizeOf(typeof(CREATESOUNDEXINFO)),
                length = StreamRate * sizeof(float) * 10, // nominal length of the endless stream
                numchannels = 1,
                defaultfrequency = StreamRate,
                format = SOUND_FORMAT.PCMFLOAT,
                decodebuffersize = StreamBuffer(core),
                userdata = GCHandle.ToIntPtr(selfHandle),
                pcmreadcallback = PcmReadDelegate,
            };

            MODE mode = MODE.OPENUSER | MODE.LOOP_NORMAL | MODE.CREATESTREAM | MODE._2D;
            RESULT res = core.createSound(IntPtr.Zero, mode, ref info, out sound);
            if (res != RESULT.OK)
            {
                LogStreamError("createSound", res);
                selfHandle.Free();
                return false;
            }

            res = core.playSound(sound, group, true, out channel);
            if (res != RESULT.OK)
            {
                LogStreamError("playSound", res);
                sound.release();
                selfHandle.Free();
                return false;
            }

            channel.setVolume(InaudibleVolume); // Place() sets the real level before the first mix
            if (pendingFx != null) fx.Apply(channel, pendingFx);
            channel.setPaused(false);
            started = true;
            return true;
        }

        static uint StreamBuffer(FMOD.System core)
        {
            core.getDSPBufferSize(out uint block, out _);
            core.getSoftwareFormat(out int outputRate, out _, out _);
            return StreamBufferSamples(block, outputRate);
        }

        /// <summary>Decode buffer of a voice stream in samples: two mixer blocks, at least 2048. A buffer smaller than the
        /// block FMOD mixes (1024 by default) is read past its end, heard as crackle and break-up.</summary>
        public static uint StreamBufferSamples(uint mixerBlock, int outputRate) =>
            outputRate <= 0 ? 2048u : (uint)Math.Max(2048L, 2L * mixerBlock * StreamRate / outputRate);

        bool errorLogged; // StartStream is retried every frame: report a failure once

        void LogStreamError(string call, RESULT res)
        {
            if (!errorLogged) Debug.LogWarning($"[Voice] cannot play a voice: FMOD {call} failed ({res}).");
            errorLogged = true;
        }

        void StopStream()
        {
            if (!started) return;
            fx.Clear();
            channel.stop();
            sound.release(); // blocks until the mixer is done with the callback
            selfHandle.Free();
            started = false;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            StopStream();
        }
    }
}
