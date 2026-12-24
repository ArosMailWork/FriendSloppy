// Interact feature, sample interactable: a push button. Press E -> server runs onPressed (and toggles the linked Door), every client
// plays a small push-in animation and runs onPressedClient. Extend: wire more UnityEvents in the Inspector, or derive and override
// ServerOnInteract. Prefab: NetworkIdentity + PressButton + a collider on this object.
using System.Collections;
using Mirror;
using UnityEngine;
using UnityEngine.Events;

namespace FriendSloppy.Features.Interact
{
    public class PressButton : InteractableBase
    {
        [Header("Button")]
        [Tooltip("Optional door toggled by every valid press.")]
        [SerializeField] private Door linkedDoor;
        [Tooltip("Seconds the server ignores presses after one (stops spamming).")]
        [SerializeField] private float cooldown = 0.5f;
        [Tooltip("Server rejects a press from a player farther than this (meters).")]
        [SerializeField] private float maxUseDistance = 8f;

        [Header("Feedback (clients)")]
        [Tooltip("Part that moves in when pressed. Empty = this object.")]
        [SerializeField] private Transform visual;
        [Tooltip("How far (meters, local space) the visual moves along its local -Z when pressed.")]
        [SerializeField] private float pressDepth = 0.02f;
        [Tooltip("Seconds of the push-in and of the way back.")]
        [SerializeField] private float pressTime = 0.1f;

        [Header("Events")]
        [Tooltip("Server only: invoked once per valid press. Put gameplay here (spawn, score, power...).")]
        public UnityEvent onPressed;
        [Tooltip("Every client (and the host): invoked on each press. Put sounds / lights here.")]
        public UnityEvent onPressedClient;

        private float _nextPressTime;
        private Vector3 _restLocalPosition;
        private Coroutine _pressRoutine;

        public override bool ClicksOnPress => true;

        protected override void OnAwake()
        {
            if (!visual) visual = transform;
            _restLocalPosition = visual.localPosition;
        }

        [Server]
        public override void ServerOnInteract(PlayerInteract playerInteract)
        {
            if (Time.time < _nextPressTime) return;
            if (!IsPlayerInRange(playerInteract, transform.position, maxUseDistance)) return;

            _nextPressTime = Time.time + cooldown;
            base.ServerOnInteract(playerInteract); // sends RpcOnInteract to all clients
            onPressed?.Invoke();
            if (linkedDoor != null) linkedDoor.ServerToggle();
        }

        public override void RpcOnInteract(PlayerInteract playerInteract)
        {
            if (_pressRoutine != null) StopCoroutine(_pressRoutine);
            _pressRoutine = StartCoroutine(PressAnimation());
            onPressedClient?.Invoke();
        }

        private IEnumerator PressAnimation()
        {
            Vector3 pressed = _restLocalPosition + Vector3.back * pressDepth;
            yield return MoveVisual(_restLocalPosition, pressed);
            yield return MoveVisual(pressed, _restLocalPosition);
            _pressRoutine = null;
        }

        private IEnumerator MoveVisual(Vector3 from, Vector3 to)
        {
            for (float t = 0f; t < pressTime; t += Time.deltaTime)
            {
                visual.localPosition = Vector3.Lerp(from, to, t / pressTime);
                yield return null;
            }

            visual.localPosition = to;
        }
    }
}
