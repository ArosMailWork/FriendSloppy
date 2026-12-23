// Grab feature - joint throw of a prop with several holders: each release is a vote, counted together inside a short window.
// Pure logic (no Unity objects, no network) used by Grabbable on the server; change the strength or averaging rule in TryResolve.
using System.Collections.Generic;
using UnityEngine;

namespace FriendSloppy.Features.Grab
{
    public sealed class ThrowVote
    {
        // Average look shorter than this = the voters look (almost) against each other: no throw.
        private const float MinAverageLook = 0.1f;

        private readonly List<(uint voter, Vector3 look, float charge)> _votes = new List<(uint, Vector3, float)>();
        private float _deadline;

        public bool IsOpen => _votes.Count > 0;

        public bool HasVoted(uint voter)
        {
            foreach (var vote in _votes) if (vote.voter == voter) return true;
            return false;
        }

        /// <summary>The first vote opens the window. False: already voted, or the window is over.</summary>
        public bool Add(uint voter, Vector3 look, float charge, float now, float window)
        {
            if (HasVoted(voter) || (IsOpen && now > _deadline)) return false;
            if (!IsOpen) _deadline = now + window;
            _votes.Add((voter, look.normalized, charge));
            return true;
        }

        /// <summary>A voter who stopped being a holder loses the vote.</summary>
        public void Remove(uint voter) => _votes.RemoveAll(vote => vote.voter == voter);

        public void Clear() => _votes.Clear();

        /// <summary>Time is up, or every holder has voted (voters are always holders).</summary>
        public bool IsDue(float now, int holderCount) => IsOpen && (now >= _deadline || _votes.Count >= holderCount);

        /// <summary>
        /// True if the VOTERS are strong enough together and do not pull against each other. direction = average of their looks,
        /// deliberately not re-normalized (diverging looks = weaker throw); charge = average charge.
        /// </summary>
        public bool TryResolve(float strengthPerPlayer, float mass, out Vector3 direction, out float charge)
        {
            direction = Vector3.zero;
            charge = 0f;
            int n = _votes.Count;
            if (n == 0 || mass > n * strengthPerPlayer) return false;

            foreach (var vote in _votes)
            {
                direction += vote.look;
                charge += vote.charge;
            }
            direction /= n;
            charge /= n;
            return direction.magnitude >= MinAverageLook;
        }
    }
}
