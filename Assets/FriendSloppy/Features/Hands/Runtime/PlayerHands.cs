// Hands feature: two floating round hands under the ViewPoint, animated by an Animator (idle/walk blend + one-shot gesture clips).
// Extend: call PlayGesture(clip) from another feature (e.g. Emotes). It never claims the hands lock; callers decide.
using System;
using FriendSloppy.PlayerFeatures;
using UnityEngine;

namespace FriendSloppy.Features.Hands
{
    [RequireComponent(typeof(Animator))]
    public class PlayerHands : MonoBehaviour, IPlayerFeature
    {
        [Header("References")]
        [SerializeField] private Transform leftHand;  // Hand_L
        [SerializeField] private Transform rightHand; // Hand_R
        [SerializeField] private Renderer[] handRenderers; // renderers tinted by IHandTint
        [SerializeField] private AnimationClip placeholderClip; // clip inside the controller's Gesture state that PlayGesture swaps

        [Header("Locomotion")]
        [SerializeField] private float maxSpeed = 5f;      // horizontal speed (m/s) that counts as full walk (Speed = 1)
        [SerializeField] private float speedDamp = 0.1f;   // smoothing time of the Speed parameter (s)

        private const string SpeedParam = "Speed";
        private const string GestureTrigger = "Gesture";
        private const string StopTrigger = "StopGesture";
        private const string GestureState = "Gesture";
        private static readonly int SpeedId = Animator.StringToHash(SpeedParam);
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); // URP Lit
        private static readonly int ColorId = Shader.PropertyToID("_Color");         // built-in fallback

        private PlayerContext _ctx;
        private Animator _animator;
        private AnimatorOverrideController _override;
        private MaterialPropertyBlock _block;
        private Vector3 _lastPos;
        private bool _seenGesture;     // the Gesture state was entered since PlayGesture
        private float _gestureTimeout; // Time.time after which the gesture counts as finished even if never seen (animator off/culled)

        public Transform LeftHand => leftHand;
        public Transform RightHand => rightHand;
        public bool IsGesturePlaying { get; private set; }
        public event Action GestureFinished;

        public void Init(PlayerContext context)
        {
            _ctx = context;
            _animator = GetComponent<Animator>();
            _lastPos = _ctx.Root.transform.position;

            // The override controller lets PlayGesture swap the placeholder clip without touching the shared controller asset.
            if (_animator.runtimeAnimatorController != null && placeholderClip != null)
            {
                _override = new AnimatorOverrideController(_animator.runtimeAnimatorController);
                _animator.runtimeAnimatorController = _override;
            }

            RefreshTint();
        }

        public void Shutdown()
        {
            StopGesture();
            _ctx = null;
        }

        /// <summary>Applies the player's IHandTint colour (if any) to the hand renderers. Call again when the colour changes.</summary>
        public void RefreshTint()
        {
            if (_ctx == null || handRenderers == null) return;

            IHandTint tint = _ctx.Get<IHandTint>();
            if (tint == null || !tint.TryGetHandColor(out Color color)) return;

            _block ??= new MaterialPropertyBlock();
            foreach (Renderer r in handRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_block);
                _block.SetColor(BaseColorId, color);
                _block.SetColor(ColorId, color);
                r.SetPropertyBlock(_block);
            }
        }

        /// <summary>Plays the clip once on the hands (restarts if one is playing). Returns false when clip is null or the feature is off.</summary>
        public bool PlayGesture(AnimationClip clip)
        {
            if (clip == null || !enabled || _override == null) return false;

            _override[placeholderClip] = clip;
            _animator.ResetTrigger(StopTrigger);
            _animator.SetTrigger(GestureTrigger);
            IsGesturePlaying = true;
            _seenGesture = false;
            _gestureTimeout = Time.time + clip.length + 0.5f;
            return true;
        }

        /// <summary>Stops the current gesture and blends back to idle/walk. Does nothing when no gesture plays.</summary>
        public void StopGesture()
        {
            if (!IsGesturePlaying) return;

            _animator.ResetTrigger(GestureTrigger);
            _animator.SetTrigger(StopTrigger);
            Finish();
        }

        /// <summary>
        /// Pause/resume the Animator (e.g. while another script such as PlayerHandButtonAnimation moves the hand transforms,
        /// since the Animator rewrites them every frame). No effect while this component is disabled.
        /// </summary>
        public void SetAnimating(bool value)
        {
            if (_animator != null) _animator.enabled = value && enabled;
        }

        private void OnEnable()
        {
            if (_animator == null) return;

            _animator.enabled = true;
            foreach (Renderer r in handRenderers) if (r != null) r.enabled = true;
        }

        private void OnDisable()
        {
            if (_animator == null) return;

            StopGesture();
            _animator.enabled = false;
            foreach (Renderer r in handRenderers) if (r != null) r.enabled = false;
        }

        private void Update()
        {
            if (_ctx == null) return;

            // Speed from the root's position delta: remote copies are kinematic, their Rigidbody velocity is always zero.
            Vector3 pos = _ctx.Root.transform.position;
            Vector3 delta = pos - _lastPos;
            _lastPos = pos;
            delta.y = 0f;
            float speed = Time.deltaTime > 0f ? delta.magnitude / Time.deltaTime : 0f;
            _animator.SetFloat(SpeedId, Mathf.Clamp01(speed / Mathf.Max(0.01f, maxSpeed)), speedDamp, Time.deltaTime);

            if (!IsGesturePlaying) return;

            bool inGesture = _animator.GetCurrentAnimatorStateInfo(0).IsName(GestureState) ||
                             _animator.GetNextAnimatorStateInfo(0).IsName(GestureState);
            if (inGesture) _seenGesture = true;
            if (_seenGesture ? !inGesture : Time.time > _gestureTimeout) Finish();
        }

        private void Finish()
        {
            IsGesturePlaying = false;
            GestureFinished?.Invoke();
        }
    }
}
