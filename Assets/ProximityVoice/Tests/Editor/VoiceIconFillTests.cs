using NUnit.Framework;
using ProximityVoice.Icons;
using UnityEngine;

namespace ProximityVoice.Tests
{
    public class VoiceIconFillTests
    {
        [Test]
        public void FillIsEmptyForRoomNoiseAndStaysOnTheDrawnMic()
        {
            Assert.AreEqual(0f, VoiceIconSprites.FillAmount(0.01f, true));
            Assert.AreEqual(VoiceIconSprites.MicTop, VoiceIconSprites.FillAmount(1f, true), 1e-5f);
            Assert.AreEqual(Mathf.Lerp(VoiceIconSprites.MicBottom, VoiceIconSprites.MicTop, 0.5f),
                VoiceIconSprites.FillAmount(0.5f, true), 1e-5f);
            Assert.AreEqual(0.5f, VoiceIconSprites.FillAmount(0.5f, false), 1e-5f); // own art: whole height
        }

        [Test]
        public void SlicesShareTheBottomEdgeOfTheFullSprite()
        {
            Sprite full = VoiceIconSprites.Mic;
            Sprite[] slices = VoiceIconSprites.BottomSlices(full);
            try
            {
                Assert.IsNull(slices[0]);
                Sprite half = slices[slices.Length / 2];
                Assert.AreEqual(full.bounds.min.y, half.bounds.min.y, 1e-5f);
                Assert.AreEqual(full.bounds.min.x, half.bounds.min.x, 1e-5f);
                Assert.AreEqual(full.bounds.size.y / 2f, half.bounds.size.y, 1e-5f);
                Assert.AreEqual(full.bounds.size.y, slices[slices.Length - 1].bounds.size.y, 1e-5f);
            }
            finally
            {
                foreach (Sprite slice in slices)
                {
                    if (slice != null) Object.DestroyImmediate(slice);
                }
            }
        }
    }
}
