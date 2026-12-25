// MagicStones feature: lets the swap stone trade places with a grabbable prop (ISwapTarget) without the Grab module knowing.
using FriendSloppy.Features.Grab;
using FriendSloppy.PlayerFeatures;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.MagicStones
{
    public sealed class GrabbableSwapTarget : ISwapTarget
    {
        private readonly Grabbable _prop;

        public GrabbableSwapTarget(Grabbable prop) => _prop = prop;

        // Fixed and hinged things (doors) stay where they are built.
        public bool CanSwap => !_prop.GetComponent<Rigidbody>().isKinematic && !_prop.GetComponent<Joint>();

        public Vector3 SwapPosition
        {
            get
            {
                Bounds bounds = SwapPhysics.BoundsOf(_prop.transform);
                return new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            }
        }

        public void ServerSwapTo(Vector3 position)
        {
            _prop.ServerOnRoomReset(); // everybody lets go
            Transform t = _prop.transform;
            Vector3 pivot = position + (t.position - SwapPosition);
            var body = _prop.GetComponent<Rigidbody>();
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            body.position = pivot;
            t.position = pivot;
            if (_prop.TryGetComponent(out NetworkTransformBase sync)) sync.ServerTeleport(pivot, t.rotation);
        }
    }
}
