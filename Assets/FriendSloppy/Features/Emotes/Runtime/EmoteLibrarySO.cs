// Ordered list of emotes = the wheel slots (slot 0 at the top, clockwise). Create via Assets > Create > FriendSloppy > Emotes > Library.
// Extend: add an EmoteSO to the list. The order must be identical on every client (the list index is what goes over the network).
using System.Collections.Generic;
using UnityEngine;

namespace FriendSloppy.Features.Emotes
{
    [CreateAssetMenu(menuName = "FriendSloppy/Emotes/Library", fileName = "EmoteLibrary")]
    public class EmoteLibrarySO : ScriptableObject
    {
        public List<EmoteSO> emotes = new List<EmoteSO>();

        public int Count => emotes.Count;
        public EmoteSO Get(int index) => index >= 0 && index < emotes.Count ? emotes[index] : null;
    }
}
