// Pure timing of a content change: the doors shut, the content is swapped while they are shut, the doors open again.
// Request() at any moment is enough: an opening door turns back, and the swap shows whatever was chosen last.
using System;

namespace FriendSloppy.Features.Wardrobe
{
    public class WardrobeTransition
    {
        public const float CloseTime = 0.25f; // seconds from open to shut
        public const float ShutTime = 0.1f;   // seconds the doors stay shut after the swap
        public const float OpenTime = 0.25f;  // seconds from shut to open

        private bool _pending; // the content still has to be swapped
        private float _hold;   // seconds left to stay shut

        public float Openness { get; private set; } = 1f; // 1 = open, 0 = shut
        public bool IsOpen => !_pending && Openness >= 1f;

        public void Request() => _pending = true;

        /// <summary>Advances the animation. True = the doors are shut and the content must be swapped now.</summary>
        public bool Tick(float deltaTime)
        {
            if (_pending)
            {
                Openness = Math.Max(0f, Openness - deltaTime / CloseTime);
                if (Openness > 0f) return false;

                _pending = false;
                _hold = ShutTime;
                return true;
            }

            if (_hold > 0f) _hold -= deltaTime;
            else Openness = Math.Min(1f, Openness + deltaTime / OpenTime);
            return false;
        }

        /// <summary>Jump to the open state. True = a swap was still due and must be done by the caller.</summary>
        public bool Finish()
        {
            bool due = _pending;
            _pending = false;
            _hold = 0f;
            Openness = 1f;
            return due;
        }
    }
}
