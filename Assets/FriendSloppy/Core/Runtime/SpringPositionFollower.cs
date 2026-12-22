using UnityEngine;

namespace FriendSloppy.Core
{
    public class SpringPositionFollower : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private float springStrength = 300f;
        [SerializeField] private float damping = 12f;
        [SerializeField] private float maxSpeed = 20f;
        [SerializeField] private float positionOffsetMultiplier = 0.2f;

        [Header("References")]
        [SerializeField] private Transform target;

        private Vector3 _positionState;
        private Vector3 _velocity;

        private void Awake() => _positionState = transform.position;

        private void OnEnable()
        {
            if (target) _positionState = target.position;
        }

        private void OnDisable()
        {
            transform.localPosition = Vector3.zero;
            _velocity = Vector3.zero;
        }

        private void LateUpdate() => SmoothMove();

        private void SmoothMove()
        {
            if (!target) return;

            Vector3 force = (target.position - _positionState) * springStrength;
            _velocity += force * Time.deltaTime;
            _velocity *= Mathf.Exp(-damping * Time.deltaTime);
            _velocity = Vector3.ClampMagnitude(_velocity, maxSpeed);

            _positionState += _velocity * Time.deltaTime;
            transform.position = Vector3.Lerp(target.position, _positionState, positionOffsetMultiplier);
        }
    }
}