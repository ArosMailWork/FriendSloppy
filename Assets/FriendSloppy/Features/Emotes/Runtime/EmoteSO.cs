// One emote: a name, an optional icon for the wheel and the hands clip to play. Create via Assets > Create > FriendSloppy > Emotes > Emote.
// Extend: make a new EmoteSO and add it to the EmoteLibrarySO (no code).
using UnityEngine;

namespace FriendSloppy.Features.Emotes
{
    [CreateAssetMenu(menuName = "FriendSloppy/Emotes/Emote", fileName = "Emote")]
    public class EmoteSO : ScriptableObject
    {
        public string displayName = "Emote"; // shown on the wheel
        public Sprite icon;                  // optional; the wheel shows the name when empty
        public AnimationClip clip;           // one-shot clip animating Hand_L / Hand_R (see hands.md)
    }
}
