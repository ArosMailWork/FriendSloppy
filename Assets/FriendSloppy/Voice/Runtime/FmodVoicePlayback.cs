using System;
using System.Runtime.InteropServices;
using FMOD;
using FMODUnity;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace FriendSloppy.Voice
{
    /// <summary>
    /// Plays ONE remote speaker through FMOD Core: decoded PCM (fed from UniVoice) -> ring buffer -> FMOD user
    /// stream sound (pcmreadcallback) on the shared "Voice" channel group -> optional DSP chain.
    /// Everything except the PCM read callback runs on the Unity main thread.
    /// </summary>
    public sealed class FmodVoicePlayback : IDisposable
    {
        // ---- shared "Voice" channel group ----------------------------------------------------------------------
        static ChannelGroup voiceGroup;
        static float groupVolume = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { voiceGroup = default; groupVolume = 1f; }

        public static bool IsFmodReady => RuntimeManager.IsInitialized;

        /// <summary>The FMOD channel group that all voices play on. Route it / add DSPs to it for global effects.</summary>
        public static ChannelGroup VoiceGroup
        {
            get
            {
                if (!voiceGroup.hasHandle() && IsFmodReady)
                {
                    RuntimeManager.CoreSystem.createChannelGroup("Voice", out voiceGroup);
                    voiceGroup.setVolume(groupVolume);
                }
                return voiceGroup;
            }
        }

        public static void SetGroupVolume(float volume)
        {
            groupVolume = volume;
            if (voiceGroup.hasHandle()) voiceGroup.setVolume(volume);
        }

        /// <summary>Releases the shared group (call when the manager is destroyed).</summary>
        public static void ReleaseGroup()
        {
            if (voiceGroup.hasHandle()) voiceGroup.release();
            voiceGroup = default;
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
                PcmRingBuffer ring = self.ring;
                // Pre-buffer: stay silent until enough audio is queued (absorbs network jitter), and again after an underrun.
                if (!self.primed && ring.Count >= self.prebufferSamples) self.primed = true;
                int got = self.primed ? ring.Read(self.callbackScratch, wanted) : 0;
                if (got < wanted)
                {
                    Array.Clear(self.callbackScratch, got, wanted - got); // underrun = silence
                    self.primed = false;
                }
                Marshal.Copy(self.callbackScratch, 0, data, wanted);
            }
            catch (Exception) { /* never let managed exceptions cross into native FMOD */ }
            return RESULT.OK;
        }

        // Full volume up to the min distance, natural (inverse) fading after it, silent from the max distance on.
        const MODE Rolloff = MODE._3D_INVERSETAPEREDROLLOFF;

        // ---- instance ---------------------------------------------------------------------------------------------
        readonly VoiceFxChain fx = new VoiceFxChain();
        readonly float prebufferSeconds, maxBufferedSeconds;
        PcmRingBuffer ring = new PcmRingBuffer(1 << 17); // replaced when the stream is restarted
        float[] callbackScratch = new float[2048];
        float[] monoScratch = new float[2048];

        GCHandle selfHandle;
        Sound sound;
        Channel channel;
        bool started, globalMode, disposed;
        int streamFrequency, prebufferSamples;
        volatile bool primed; // touched by the FMOD thread while the stream runs
        float lastFeedTime = -999f;
        float minDistance = 2f, maxDistance = 40f;
        Vector3 lastPos;
        bool hasLastPos;
        VoiceFxPreset pendingFx;

        /// <summary>True once the FMOD stream of this speaker has started.</summary>
        public bool IsPlaying => started;

        /// <summary>True while audio arrived within the last 250 ms.</summary>
        public bool IsSpeaking { get; private set; }

        public FmodVoicePlayback(float prebufferSeconds, float maxBufferedSeconds)
        {
            this.prebufferSeconds = prebufferSeconds;
            this.maxBufferedSeconds = maxBufferedSeconds;
        }

        public void SetDistances(float min, float max)
        {
            minDistance = min; maxDistance = max;
            if (started) channel.set3DMinMaxDistance(min, max);
        }

        /// <summary>Main thread. Queue decoded interleaved PCM (any channel count, it is mixed down to mono).</summary>
        public void Feed(float[] interleaved, int frequency, int channels)
        {
            if (disposed || frequency <= 0 || channels <= 0 || interleaved == null) return;
            int frames = interleaved.Length / channels;
            if (frames == 0) return;

            if (started && frequency != streamFrequency) StopStream(); // sender changed its sample rate
            streamFrequency = frequency;
            lastFeedTime = Time.unscaledTime;

            if (monoScratch.Length < frames) monoScratch = new float[frames];
            if (channels == 1) Array.Copy(interleaved, monoScratch, frames);
            else
            {
                for (int i = 0; i < frames; i++)
                {
                    float sum = 0f;
                    for (int c = 0; c < channels; c++) sum += interleaved[i * channels + c];
                    monoScratch[i] = sum / channels;
                }
            }

            // Cap the queue so clock drift can never build up latency: drop what does not fit.
            int cap = Mathf.Max(1, (int)(maxBufferedSeconds * frequency));
            if (ring.Count + frames > cap) return;
            ring.Write(monoScratch, 0, frames);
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

            if (!started)
            {
                // Start lazily on the first audible data so idle speakers cost no FMOD channel.
                if (!IsSpeaking || !IsFmodReady) return;
                if (!StartStream()) return;
            }

            if (globalMode != global)
            {
                globalMode = global;
                channel.setMode(MODE.LOOP_NORMAL | (global ? MODE._2D : MODE._3D | Rolloff));
            }

            channel.setVolume(!global && source == null ? 0f : volume);
            if (!global && source != null)
            {
                Vector3 pos = source.position;
                Vector3 vel = hasLastPos && Time.deltaTime > 0f ? (pos - lastPos) / Time.deltaTime : Vector3.zero;
                lastPos = pos; hasLastPos = true;
                VECTOR p = pos.ToFMODVector();
                VECTOR v = vel.ToFMODVector();
                channel.set3DAttributes(ref p, ref v);
            }
        }

        bool StartStream()
        {
            FMOD.System core = RuntimeManager.CoreSystem;
            ChannelGroup group = VoiceGroup;
            if (!group.hasHandle()) return false;

            prebufferSamples = Mathf.Max(1, (int)(prebufferSeconds * streamFrequency));
            primed = false;

            selfHandle = GCHandle.Alloc(this);
            var info = new CREATESOUNDEXINFO
            {
                cbsize = Marshal.SizeOf(typeof(CREATESOUNDEXINFO)),
                length = (uint)(streamFrequency * sizeof(float) * 10), // nominal length of the endless stream
                numchannels = 1,
                defaultfrequency = streamFrequency,
                format = SOUND_FORMAT.PCMFLOAT,
                decodebuffersize = (uint)Mathf.Max(64, streamFrequency / 50), // 20 ms
                userdata = GCHandle.ToIntPtr(selfHandle),
                pcmreadcallback = PcmReadDelegate,
            };

            MODE mode = MODE.OPENUSER | MODE.LOOP_NORMAL | MODE.CREATESTREAM | MODE._3D | Rolloff;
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

            globalMode = false;
            channel.set3DMinMaxDistance(minDistance, maxDistance);
            if (pendingFx != null) fx.Apply(channel, pendingFx);
            channel.setPaused(false);
            started = true;
            return true;
        }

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
            hasLastPos = false;
            ring = new PcmRingBuffer(1 << 17); // old samples have the old sample rate; the callback is gone, safe to swap
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            StopStream();
        }
    }
}
