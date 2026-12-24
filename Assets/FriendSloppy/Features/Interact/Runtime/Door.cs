// Interact feature, sample interactable: a door that swings open/closed around a hinge. Press E toggles it on the server; the open flag is a
// SyncVar so every client (and late joiners) turns the hinge smoothly on its own. Extend: call ServerSetOpen/ServerToggle from code,
// or hook onToggled (all copies) for sounds. Prefab: NetworkIdentity + Door + a collider on this object (the player aims at it).
using FriendSloppy.Audio;
using Mirror;
using UnityEngine;
using UnityEngine.Events;

namespace FriendSloppy.Features.Interact
{
    public class Door : InteractableBase
    {
        [Header("Door")]
        [Tooltip("The part that swings. Empty = this object. Put the pivot (hinge) at the edge of the door.")]
        [SerializeField] private Transform hinge;
        [Tooltip("Hinge axis in the hinge's local space (Y = vertical hinge).")]
        [SerializeField] private Vector3 axis = Vector3.up;
        [Tooltip("Degrees the door turns when open (negative = swings the other way).")]
        [SerializeField] private float openAngle = 90f;
        [Tooltip("Degrees per second the door turns.")]
        [SerializeField] private float turnSpeed = 180f;
        [Tooltip("Server rejects a press from a player farther than this (meters).")]
        [SerializeField] private float maxUseDistance = 8f;
        [Tooltip("Open when the scene starts (server value; set it before the game starts).")]
        [SerializeField] private bool startOpen;

        [Header("Events")]
        [Tooltip("Invoked on every copy (server and clients) when the door starts opening (true) or closing (false). Use for sounds.")]
        public UnityEvent<bool> onToggled;

        [SyncVar] private bool _isOpen;

        private Quaternion _closedRotation;
        private float _angle;
        private bool _lastIsOpen;

        public bool IsOpen => _isOpen;

        protected override void OnAwake()
        {
            if (!hinge) hinge = transform;
            _closedRotation = hinge.localRotation;
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            _isOpen = startOpen;
            _lastIsOpen = _isOpen;
            _angle = _isOpen ? openAngle : 0f;
            ApplyAngle(); // also needed on a dedicated server (no OnStartClient there)
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            // SyncVar initial state is already applied here: start in the right pose (no swing for late joiners).
            _lastIsOpen = _isOpen;
            _angle = _isOpen ? openAngle : 0f;
            ApplyAngle();
        }

        private void Update()
        {
            if (_isOpen != _lastIsOpen)
            {
                _lastIsOpen = _isOpen;
                onToggled?.Invoke(_isOpen);
                if (_isOpen && isClient) GameSfx.Play(GameSfx.DoorOpen, hinge.position + Vector3.up);
            }

            float target = _isOpen ? openAngle : 0f;
            if (Mathf.Approximately(_angle, target)) return;

            _angle = Mathf.MoveTowards(_angle, target, turnSpeed * Time.deltaTime);
            ApplyAngle();
        }

        private void ApplyAngle() => hinge.localRotation = _closedRotation * Quaternion.AngleAxis(_angle, axis);

        [Server]
        public override void ServerOnInteract(PlayerInteract playerInteract)
        {
            if (!IsPlayerInRange(playerInteract, transform.position, maxUseDistance)) return;
            ServerToggle();
        }

        [Server]
        public void ServerToggle() => _isOpen = !_isOpen;

        [Server]
        public void ServerSetOpen(bool open) => _isOpen = open;
    }
}
