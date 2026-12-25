// RoomReset feature: put on a room object. Networked physics objects inside the box when the server starts belong to the room;
// ResetRoom() (server, wired to a PressButton) puts them back at their start pose. Players are never touched.
// Extend: implement IRoomResettable on a component to let go of state (holders, timers) just before the object is moved.
using System.Collections;
using System.Collections.Generic;
using FriendSloppy.Features.HandItems;
using FriendSloppy.PlayerFeatures;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.RoomReset
{
    public class RoomReset : NetworkBehaviour
    {
        [Tooltip("Box centre, local to this object.")]
        [SerializeField] private Vector3 center;
        [Tooltip("Box size. Objects inside it at server start belong to this room.")]
        [SerializeField] private Vector3 size = new Vector3(10f, 6f, 10f);
        [Tooltip("Seconds the server ignores further resets after one.")]
        [SerializeField] private float cooldown = 3f;

        private struct Member
        {
            public Rigidbody Body;
            public Vector3 Position;
            public Quaternion Rotation;
            public bool Kinematic;
        }

        private readonly List<Member> _members = new List<Member>(); // server
        private Cooldown _cooldown;

        public override void OnStartServer()
        {
            _members.Clear();
            StartCoroutine(CaptureMembers());
        }

        // One frame later: every scene object has run its own OnStartServer (which may change its body mode).
        private IEnumerator CaptureMembers()
        {
            yield return null;
            foreach (NetworkIdentity identity in NetworkServer.spawned.Values)
            {
                if (!identity.TryGetComponent(out Rigidbody body) || !identity.TryGetComponent(out NetworkTransformBase _)) continue;
                if (identity.TryGetComponent(out PlayerFeatureHost _)) continue;
                if (identity.TryGetComponent(out IRoomResetExempt _)) continue;

                Transform t = identity.transform;
                if (!RoomVolume.Contains(transform.InverseTransformPoint(t.position), center, size)) continue;

                _members.Add(new Member { Body = body, Position = t.position, Rotation = t.rotation, Kinematic = body.isKinematic });
            }
        }

        /// <summary>Server: reset every object of this room. Ignored while disabled or cooling down.</summary>
        [Server]
        public void ResetRoom()
        {
            if (!enabled || !_cooldown.TryUse(Time.time, cooldown)) return;

            foreach (Member member in _members)
                if (member.Body) ResetMember(member); // destroyed objects are skipped
        }

        [Server]
        private static void ResetMember(Member member)
        {
            Rigidbody body = member.Body;
            foreach (IRoomResettable resettable in body.GetComponents<IRoomResettable>()) resettable.ServerOnRoomReset();

            if (body.TryGetComponent(out Item item)) TakeFromPlayer(item);

            if (!body.isKinematic) body.linearVelocity = body.angularVelocity = Vector3.zero;
            body.transform.SetPositionAndRotation(member.Position, member.Rotation);
            body.position = member.Position;
            body.rotation = member.Rotation;
            // Only ever re-freeze: an object that started dynamic may be kinematic now for its own reasons (sold-out shop good).
            if (member.Kinematic) body.isKinematic = true;
            else body.WakeUp();

            body.GetComponent<NetworkTransformBase>().ServerTeleport(member.Position, member.Rotation);
        }

        // Through the HandItems drop path, so hand, pocket slot and speed stay consistent on every copy.
        [Server]
        private static void TakeFromPlayer(Item item)
        {
            PlayerInventory inventory = item.GetComponentInParent<PlayerInventory>(true);
            if (!inventory) return;

            if (inventory.holdingItem == item) inventory.ServerDropHoldingItem();
            else inventory.ServerRemoveItemFromPocket(item);
        }

        private void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(center, size);
        }
    }
}
