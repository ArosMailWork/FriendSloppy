// Pure talk-mode state: which mode is active + the voice key -> "does the user want the mic open?".
// New mode = new VoiceInputMode value (append at the end) + one case in IsOpen.
namespace FriendSloppy.Voice
{
    public sealed class TalkGate
    {
        VoiceInputMode mode;
        bool keyHeld;
        bool latched; // flipped by every key press: Toggle = open, VoiceActivation = muted

        /// <summary>Changing the mode closes a toggled mic and unmutes an open one.</summary>
        public VoiceInputMode Mode
        {
            get => mode;
            set
            {
                if (mode == value) return;
                mode = value;
                latched = false;
            }
        }

        public bool KeyHeld
        {
            get => keyHeld;
            set
            {
                if (value && !keyHeld) latched = !latched;
                keyHeld = value;
            }
        }

        public bool IsOpen =>
            mode == VoiceInputMode.PushToTalk ? keyHeld :
            mode == VoiceInputMode.Toggle ? latched : !latched;
    }
}
