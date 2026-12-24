// Impact sound for any loose networked rigidbody (prop or item): the server detects the hit, every client plays GameSfx.ItemImpact,
// louder and a bit higher the faster the hit. Add the component to a prop; an item with its own ItemSounds impact sound stays on that one.
using FriendSloppy.Audio;
using FriendSloppy.Features.HandItems;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.ItemSounds
{
    [RequireComponent(typeof(Rigidbody))]
    public class PropImpactSound : NetworkBehaviour
    {
        [SerializeField] private float minSpeed = 1.5f;  // closing speed below this is silent (resting, rolling)
        [SerializeField] private float maxSpeed = 9f;    // full volume from here
        [SerializeField] private float cooldown = 0.2f;  // seconds between sounds of this object

        private const float SpawnQuietTime = 0.5f; // ignore settling contacts right after spawn

        private Item _item;
        private ItemSounds _itemSounds;
        private float _next;

        private void Awake()
        {
            _item = GetComponent<Item>();
            _itemSounds = GetComponent<ItemSounds>();
        }

        public override void OnStartServer() => _next = Time.time + SpawnQuietTime;

        private void OnCollisionEnter(Collision collision)
        {
            if (!isServer || !enabled || Time.time < _next || collision.contactCount == 0) return;
            if (_item != null && _item.GetIsBeingHeld()) return;
            if (_itemSounds != null && _itemSounds.HasImpactSound) return;

            // Speed along the contact normal only: sliding and rolling contacts stay quiet.
            float speed = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, collision.GetContact(0).normal));
            if (speed < minSpeed) return;

            _next = Time.time + cooldown;
            RpcImpact(speed);
        }

        [ClientRpc(channel = Channels.Unreliable)]
        private void RpcImpact(float speed)
        {
            GameSfx.Impact(speed, minSpeed, maxSpeed, out float volume, out float pitch);
            GameSfx.Play(GameSfx.ItemImpact, transform.position, volume, pitch);
        }
    }
}
