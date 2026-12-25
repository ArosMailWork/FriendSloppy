// Ghost feature: what the server remembers between scenes: who is a ghost, per player key, for one host session.
using System.Collections.Generic;

namespace FriendSloppy.Features.Ghost
{
    public sealed class GhostStore<TKey>
    {
        private readonly HashSet<TKey> _ghosts = new HashSet<TKey>();
        private int _session;

        /// <summary>A new session number forgets everybody.</summary>
        public void BeginSession(int session)
        {
            if (session == _session) return;
            _session = session;
            _ghosts.Clear();
        }

        public bool Contains(TKey key) => _ghosts.Contains(key);

        public void Set(TKey key, bool ghost)
        {
            if (ghost) _ghosts.Add(key);
            else _ghosts.Remove(key);
        }

        public void Clear() => _ghosts.Clear();
    }
}
