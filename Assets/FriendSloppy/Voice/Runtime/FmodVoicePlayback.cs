using System;
using System.Runtime.InteropServices;
using FMOD;
using FMODUnity;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace FriendSloppy.Voice
{
    /// <summary>
    /// Plays ONE remote speaker through FMOD Core: jitter buffer -> decoder -> ring buffer -> FMOD user stream
    /// sound (pcmreadcallback) on the shared "Voice" channel group -> optional DSP chain.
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
                int got = self.ring.Read(self.callbackScratch, wanted);
                if (got < wanted) Array.Clear(self.callbackScratch, got, wanted - got); // underrun = silence
                Marshal.Copy(self.callbackScratch, 0, data, wanted);
            }
            catch (Exception) { /* never let managed exceptions cross into native FMOD */ }
            return RESULT.OK;
        }

        // ---- instance ---------------------------------------------------------------------------------------------
        readonly PcmRingBuffer ring = new PcmRingBuffer(1 << 16); // ~1.3 s
        readonly JitterBuffer jitter;
        readonly IVoiceCodec codec;
        readonly VoiceFxChain fx = new VoiceFxChain();
        readonly float[] decodeScratch = new float[5760];
        float[] callbackScratch = new float[2048];

        GCHandle selfHandle;
        Sound sound;
        Channel channel;
        bool started, globalMode, disposed;
        float minDistance = 2f, maxDistance = 40f;
        Vector3 lastPos;
        bool hasLastPos;
        VoiceFxPreset pendingFx;

        public bool IsSpeaking { get; private set; }

        public FmodVoicePlayback(IVoiceCodec codec, float jitterSeconds)
        {
            this.codec = codec;
            jitter = new JitterBuffer(jitterSeconds);
        }

        public void SetDistances(float min, float max) { minDistance = min; maxDistance = max; }

        /// <summary>Queue a packet. The segment is copied.</summary>
        public void PushPacket(ushort sequence, ArraySegment<byte> payload)
            => jitter.Push(sequence, payload, Time.unscaledTime);

        public void SetFx(VoiceFxPreset preset)
        {
            pendingFx = preset;
            if (channel.hasHandle()) fx.Apply(channel, preset);
        }

        /// <summary>Call every frame from Update.</summary>
        public void Tick(Transform source, float volume, bool global)
        {
            if (disposed) return;
            float now = Time.unscaledTime;

            RefillRing(now);
            IsSpeaking = jitter.Active && now - jitter.LastPushTime < 0.25f;

            if (!started)
            {
                // Start lazily on the first audible data so idle speakers cost no FMOD channel.
                if (!IsSpeaking || !IsFmodReady) return;
                if (!StartStream()) return;
            }

            if (globalMode != global)
            {
                globalMode = global;
                channel.setMode(MODE.LOOP_NORMAL | (global ? MODE._2D : MODE._3D));
            }

            channel.setVolume(volume);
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

        void RefillRing(float now)
        {
            // keep ~2 frames queued in the ring; the jitter buffer holds the rest
            int guard = 8;
            while (ring.Count < VoiceFormat.FrameSamples * 2 && guard-- > 0)
            {
                JitterPop r = jitter.Pop(now, out byte[] payload, out int len);
                if (r == JitterPop.Wait) break;
                int n = codec.Decode(r == JitterPop.Ready ? payload : null, len, decodeScratch);
                if (n > 0) ring.Write(decodeScratch, 0, n);
            }
        }

        bool StartStream()
        {
            FMOD.System core = RuntimeManager.CoreSystem;
            ChannelGroup group = VoiceGroup;
            if (!group.hasHandle()) return false;

            selfHandle = GCHandle.Alloc(this);
            var info = new CREATESOUNDEXINFO
            {
                cbsize = Marshal.SizeOf(typeof(CREATESOUNDEXINFO)),
                length = (uint)(VoiceFormat.SampleRate * sizeof(float) * 10), // nominal length of the endless stream
                numchannels = 1,
                defaultfrequency = VoiceFormat.SampleRate,
                format = SOUND_FORMAT.PCMFLOAT,
                decodebuffersize = (uint)VoiceFormat.FrameSamples,
                userdata = GCHandle.ToIntPtr(selfHandle),
                pcmreadcallback = PcmReadDelegate,
            };

            MODE mode = MODE.OPENUSER | MODE.LOOP_NORMAL | MODE.CREATESTREAM | MODE._3D;
            RESULT res = core.createSound(IntPtr.Zero, mode, ref info, out sound);
            if (res != RESULT.OK)
            {
                Debug.LogError($"[Voice] createSound failed: {res}");
                selfHandle.Free();
                return false;
            }

            res = core.playSound(sound, group, true, out channel);
            if (res != RESULT.OK)
            {
                Debug.LogError($"[Voice] playSound failed: {res}");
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

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            fx.Clear();
            if (started)
            {
                channel.stop();
                sound.release(); // blocks until the mixer is done with the callback
                selfHandle.Free();
            }
            codec?.Dispose();
        }
    }
}
