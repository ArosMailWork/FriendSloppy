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
