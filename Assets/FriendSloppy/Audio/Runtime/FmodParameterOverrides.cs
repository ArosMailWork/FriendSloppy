using System;
using System.Collections.Generic;
using FMODUnity;
using UnityEngine;

namespace FriendSloppy.Audio
{
    /// <summary>An FMOD event plus the parameter values to apply when it is played.</summary>
    [Serializable]
    public struct FmodParameterOverrides
    {
        [Tooltip("The FMOD Event to play.")]
        public EventReference FmodEvent;

        [Tooltip("The list of parameter values to apply.")]
        public List<FmodParameterSetter> Parameters;
    }
}
