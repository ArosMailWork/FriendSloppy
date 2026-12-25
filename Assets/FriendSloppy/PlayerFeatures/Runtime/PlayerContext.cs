// Everything a feature may ask of its player: view point, body, camera, hands lock, action blockers, sibling lookup.
// Extend by adding a member here (keep existing ones stable); the controller never needs to know about features.
using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;

namespace FriendSloppy.PlayerFeatures
{
    public sealed class PlayerContext
    {
        private readonly HashSet<object> _blockers = new HashSet<object>();
        private readonly Dictionary<object, float> _speedMultipliers = new Dictionary<object, float>();
        private readonly HashSet<object> _lookBlockers = new HashSet<object>();
        private readonly Dictionary<object, (Vector3 away, float allowed)> _moveFades = new Dictionary<object, (Vector3, float)>();
        private readonly HashSet<object> _sprintBlockers = new HashSet<object>();
        private readonly Dictionary<object, float> _jumpMultipliers = new Dictionary<object, float>();
        private Camera _viewCamera;

        public GameObject Root { get; }
        public NetworkIdentity Identity { get; }
        public bool IsLocal => Identity.isLocalPlayer;
        public bool IsServer => Identity.isServer;
        /// <summary>Eye/camera pivot. Exists on all copies; pitch and yaw applied (remote copies get it synced).</summary>
        public Transform ViewPoint { get; }
        /// <summary>Player rigidbody (may be null).</summary>
        public Rigidbody Body { get; }
        /// <summary>Only for the local player, otherwise null.</summary>
        public Camera ViewCamera => IsLocal ? _viewCamera : null;
        public event Action<Camera> ViewCameraChanged;

        public object HandsOwner { get; private set; }
        public bool HandsBusy => HandsOwner != null;
        /// <summary>New owner, or null when released.</summary>
        public event Action<object> HandsChanged;

        public bool IsActionBlocked => _blockers.Count > 0;
        public event Action<bool> BlockedChanged;

        /// <summary>True while any source blocks mouse look (e.g. an open emote wheel). Read by the controller before applying look.</summary>
        public bool IsLookBlocked => _lookBlockers.Count > 0;

        /// <summary>Product of all speed multipliers set by features (1 = normal). Read by the controller.</summary>
        public float SpeedMultiplier { get; private set; } = 1f;

        /// <summary>Server only: raised when the player was knocked back or staggered; argument = player velocity after the hit (e.g. to drop held items).</summary>
        public event Action<Vector3> ServerKnockedBack;

        internal PlayerContext(GameObject root, NetworkIdentity identity, Transform viewPoint, Rigidbody body)
        {
            Root = root;
            Identity = identity;
            ViewPoint = viewPoint;
            Body = body;
        }

        /// <summary>True if the hands are free or already owned by <paramref name="owner"/>.</summary>
        public bool TryClaimHands(object owner)
        {
            if (owner == null) return false;
            if (HandsOwner == owner) return true;
            if (HandsOwner != null) return false;

            HandsOwner = owner;
            HandsChanged?.Invoke(owner);
            return true;
        }

        /// <summary>No-op if <paramref name="owner"/> does not hold the hands.</summary>
        public void ReleaseHands(object owner)
        {
            if (owner == null || HandsOwner != owner) return;

            HandsOwner = null;
            HandsChanged?.Invoke(null);
        }

        /// <summary>Ragdoll, menus... Features must not start actions while any source blocks.</summary>
        public void SetBlocked(object source, bool blocked)
        {
            if (source == null) return;

            bool before = IsActionBlocked;
            if (blocked) _blockers.Add(source);
            else _blockers.Remove(source);

            if (before != IsActionBlocked) BlockedChanged?.Invoke(IsActionBlocked);
        }

        /// <summary>Stops the camera from turning while any source blocks look. Does not unlock the cursor or affect movement.</summary>
        public void SetLookBlocked(object source, bool blocked)
        {
            if (source == null) return;

            if (blocked) _lookBlockers.Add(source);
            else _lookBlockers.Remove(source);
        }

        /// <summary>Slow down (&lt;1) or speed up (&gt;1) movement; 1 removes this source's effect. Local player only matters.</summary>
        public void SetSpeedMultiplier(object source, float multiplier)
        {
            if (source == null) return;

            if (Mathf.Approximately(multiplier, 1f)) _speedMultipliers.Remove(source);
            else _speedMultipliers[source] = multiplier;

            float total = 1f;
            foreach (float value in _speedMultipliers.Values) total *= value;
            SpeedMultiplier = total;
        }

        /// <summary>True while any source forbids sprinting (e.g. a very heavy load).</summary>
        public bool IsSprintBlocked => _sprintBlockers.Count > 0;

        public void SetSprintBlocked(object source, bool blocked)
        {
            if (source == null) return;

            if (blocked) _sprintBlockers.Add(source);
            else _sprintBlockers.Remove(source);
        }

        /// <summary>Product of all jump multipliers (1 = normal).</summary>
        public float JumpMultiplier { get; private set; } = 1f;

        public void SetJumpMultiplier(object source, float multiplier)
        {
            if (source == null) return;

            if (Mathf.Approximately(multiplier, 1f)) _jumpMultipliers.Remove(source);
            else _jumpMultipliers[source] = multiplier;

            float total = 1f;
            foreach (float value in _jumpMultipliers.Values) total *= value;
            JumpMultiplier = total;
        }

        /// <summary>
        /// Leaves only <paramref name="allowed"/> (0..1) of the movement in the horizontal direction <paramref name="away"/>
        /// (normalized); 1 removes this source's effect. Local player only matters.
        /// </summary>
        public void SetMoveFade(object source, Vector3 away, float allowed)
        {
            if (source == null) return;

            if (allowed >= 1f) _moveFades.Remove(source);
            else _moveFades[source] = (away, allowed);
        }

        /// <summary>The wanted velocity with every move fade applied.</summary>
        public Vector3 LimitMove(Vector3 velocity)
        {
            foreach ((Vector3 away, float allowed) in _moveFades.Values) velocity = MoveFade.Limit(velocity, away, allowed);
            return velocity;
        }

        /// <summary>Called on the server after a knockback or on entering stagger.</summary>
        public void RaiseServerKnockedBack(Vector3 velocity) => ServerKnockedBack?.Invoke(velocity);

        /// <summary>Finds another feature/component on the player (root + children, inactive too). Null if absent.</summary>
        public T Get<T>() where T : class => Root.GetComponentInChildren<T>(true);

        internal void SetViewCamera(Camera camera)
        {
            if (_viewCamera == camera) return;

            _viewCamera = camera;
            if (IsLocal) ViewCameraChanged?.Invoke(camera);
        }
    }
}
