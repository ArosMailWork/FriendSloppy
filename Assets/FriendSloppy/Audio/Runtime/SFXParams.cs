using System;

namespace FriendSloppy.Audio
{
    /// <summary>FMOD parameter name/value pair used by <see cref="SFXManager"/> one-shots.</summary>
    [Serializable]
    public struct SFXParams
    {
        public SFXParams(string n, float v)
        {
            this.name = n;
            this.value = v;
        }

        public string name;
        public float value;
    }
}
