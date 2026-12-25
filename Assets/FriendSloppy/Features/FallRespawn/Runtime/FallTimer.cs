// FallRespawn pure rule (covered by EditMode tests): fires after being below the kill height for an unbroken stretch of time.
namespace FriendSloppy.Features.FallRespawn
{
    public struct FallTimer
    {
        private float _seconds;

        /// <summary>True once <paramref name="delay"/> seconds were spent below without a break; then it starts over.</summary>
        public bool Step(bool below, float deltaTime, float delay)
        {
            _seconds = below ? _seconds + deltaTime : 0f;
            if (!below || _seconds < delay) return false;

            _seconds = 0f;
            return true;
        }
    }
}
