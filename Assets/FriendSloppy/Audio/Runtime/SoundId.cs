// A sound picked by name from the SoundLibrary. Use it as a serialized field type: the Inspector shows a dropdown
// of library names (Audio/Editor/SoundIdDrawer). Empty name = "no sound" (silent, no error). Resolve with SoundLibrary.Default.
using System;
using FMODUnity;
using UnityEngine;

namespace FriendSloppy.Audio
{
    [Serializable]
    public struct SoundId
    {
        public string name;

        public bool IsEmpty => string.IsNullOrEmpty(name);

        /// <summary>Stable network id (same hash the SoundLibrary uses).</summary>
        public int Id => IsEmpty ? 0 : SoundLibrary.GetId(name);

        /// <summary>Resolves through <see cref="SoundLibrary.Default"/>. False if empty, no library, or name missing (warn handled by caller).</summary>
        public bool TryResolve(out EventReference eventRef)
        {
            eventRef = default;
            SoundLibrary library = SoundLibrary.Default;
            return !IsEmpty && library != null && library.TryGet(name, out eventRef) && !eventRef.IsNull;
        }
    }
}
