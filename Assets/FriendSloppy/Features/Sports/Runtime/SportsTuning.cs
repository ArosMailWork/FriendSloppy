// Sizes and physics numbers of the sports props, shared by SportsBuilder and the tests. Change here, then rebuild the scene.
namespace FriendSloppy.Features.Sports
{
    public static class SportsTuning
    {
        public const float RimHeight = 2.3f;         // floor to rim (m): twice the 1.15 m player
        public const float RimRadius = 0.32f;        // ring radius (m), a bit over twice the ball radius
        public const float RimTube = 0.025f;         // thickness radius of the rim (m)
        public const float BasketballRadius = 0.15f; // m
        public const float BasketballMass = 1.2f;    // kg; throw speed = force / (mass + 1): tap 2.3, full charge 9.1 m/s
        public const float BasketballBounce = 0.75f; // bounciness 0..1
        public const float BaseballRadius = 0.06f;   // m, bigger than a real one so it can be seen and hit
        public const float BaseballMass = 0.15f;     // kg: tap 4.3, full charge 17.4 m/s; far below the stagger threshold
        public const float BaseballBounce = 0.4f;    // bounciness 0..1
    }
}
