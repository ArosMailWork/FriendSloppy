// Put on an Item that is built with a kinematic Rigidbody (a bat standing in a rack): it stays put until the first drop,
// and a room reset freezes it again.
using FriendSloppy.Features.HandItems;
using FriendSloppy.PlayerFeatures;
using UnityEngine;

namespace FriendSloppy.Features.Sports
{
    [RequireComponent(typeof(Item))]
    public class RestUntilTaken : MonoBehaviour, IRoomResettable
    {
        public void ServerOnRoomReset()
        {
            if (!enabled) return;
            GetComponent<Item>().ServerDrop(); // no-op when nobody holds it
            GetComponent<Rigidbody>().isKinematic = true;
        }
    }
}
