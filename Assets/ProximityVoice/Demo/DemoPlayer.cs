// Demo only: a capsule player. W/S walk, A/D turn, the camera follows. Works with either Unity input backend.
using Mirror;
using UnityEngine;

namespace ProximityVoice.Demo
{
    [RequireComponent(typeof(CharacterController))]
    public class DemoPlayer : NetworkBehaviour
    {
        private const float WalkSpeed = 6f;   // m/s
        private const float TurnSpeed = 120f; // degrees/s
        private static readonly Vector3 CameraOffset = new Vector3(0f, 3f, -5f);

        private CharacterController _controller;

        private void Awake() => _controller = GetComponent<CharacterController>();

        private void Update()
        {
            if (!isLocalPlayer) return;
            float turn = (Held("d") ? 1f : 0f) - (Held("a") ? 1f : 0f);
            float walk = (Held("w") ? 1f : 0f) - (Held("s") ? 1f : 0f);
            transform.Rotate(0f, turn * TurnSpeed * Time.deltaTime, 0f);
            _controller.SimpleMove(transform.forward * (walk * WalkSpeed));
        }

        private void LateUpdate()
        {
            Camera cam = Camera.main;
            if (!isLocalPlayer || cam == null) return;
            cam.transform.position = transform.position + transform.rotation * CameraOffset;
            cam.transform.rotation = transform.rotation * Quaternion.Euler(15f, 0f, 0f);
        }

        /// <summary>Is the letter key held down.</summary>
        public static bool Held(string key)
        {
#if ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            return keyboard != null && ((UnityEngine.InputSystem.Controls.ButtonControl)keyboard[key]).isPressed;
#else
            return Input.GetKey(key);
#endif
        }
    }
}
