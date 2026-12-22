namespace FriendSloppy.Core
{
    /// <summary>
    /// Abstraction over a (possibly seeded and network-synchronised) random number source.
    /// Core only depends on this interface; the Networking module provides the implementation
    /// (SeededRandomManager) and registers it through <see cref="FathF.RandomSource"/>.
    /// </summary>
    public interface IRandomSource
    {
        /// <summary>Returns an int in [min, max) like UnityEngine.Random.Range(int, int).</summary>
        int Range(int min, int max);

        /// <summary>Returns a float in [min, max).</summary>
        float Range(float min, float max);
    }
}
