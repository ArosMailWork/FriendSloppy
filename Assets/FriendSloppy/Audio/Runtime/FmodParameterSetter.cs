using System;

namespace FriendSloppy.Audio
{
    /// <summary>One FMOD event parameter assignment (name + value).</summary>
    [Serializable]
    public struct FmodParameterSetter
    {
        public string Name;
        public float Value;
    }
}
