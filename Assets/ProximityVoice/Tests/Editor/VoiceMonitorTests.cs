// "Hear my voice" must not play on the group the echo canceller listens to, or the canceller removes the live voice.
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ProximityVoice.Tests
{
    public class VoiceMonitorTests
    {
        const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

        static bool OwnVoice(object playback) =>
            (bool)typeof(FmodVoicePlayback).GetField("ownVoice", Private).GetValue(playback);

        [Test]
        public void HearSelfStaysOutOfTheEchoReference()
        {
            var go = new GameObject("voice");
            var manager = go.AddComponent<VoiceChatManager>();
            try
            {
                manager.HearSelf = true;
                Assert.IsTrue(OwnVoice(typeof(VoiceChatManager).GetField("self", Private).GetValue(manager)));
                using var remote = new FmodVoicePlayback();
                Assert.IsFalse(OwnVoice(remote), "other players stay in the echo reference");
            }
            finally
            {
                manager.HearSelf = false;
                Object.DestroyImmediate(go);
            }
        }
    }
}
