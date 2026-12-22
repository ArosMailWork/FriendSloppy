using System;
using System.Collections.Generic;
using FMODUnity;
using UnityEngine;

namespace FriendSloppy.Audio
{
    /// <summary>A named sound definition owned by an <see cref="FmodSoundManager"/>.</summary>
    [Serializable]
    public class FmodSoundEntry
    {
        [Tooltip("Unique friendly name used to call this sound from code or UnityEvents (e.g. 'Footstep').")]
        public string Name;

        [Tooltip("The FMOD Event to play for this sound.")]
        public EventReference FmodEvent;

        [Tooltip("When stopped via StopSound/OnDestroy: true = let the event fade out, false = cut immediately.")]
        public bool AllowFadeout = true;

        [Tooltip("When the manager is destroyed: true = stop the looping instance, false = just release it " +
                 "(it keeps playing until it ends by itself - do NOT disable this for looping events).")]
        public bool StopOnDestroy = true;

        [Tooltip("Apply the Parameters list below when this sound is played.")]
        public bool HasCustomParameters;

        public List<FmodParameterSetter> Parameters = new List<FmodParameterSetter>();
    }
}
