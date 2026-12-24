// Gives the ProximityVoice HUD icon the name of the current voice key binding (follows rebinds). Delete this file to hide the key cap.
using FriendSloppy.Input;
using ProximityVoice.Icons;
using UnityEngine;

namespace FriendSloppy.App
{
    internal static class VoiceKeyLabel
    {
        private const string VoiceAction = "PushToTalk"; // input action whose key is shown (binding 0)

        private static string _path, _name;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            _path = _name = null;
            VoiceHudIcon.KeyLabel = Label;
        }

        private static string Label()
        {
            InputReader reader = InputReader.Instance;
            string path = reader != null ? reader.GetBindingEffectivePath(VoiceAction, 0) : string.Empty;
            if (path != _path) // ask for the display name only after a rebind
            {
                _path = path;
                _name = string.IsNullOrEmpty(path) ? string.Empty : reader.GetBindingDisplayName(VoiceAction, 0);
            }
            return _name;
        }
    }
}
