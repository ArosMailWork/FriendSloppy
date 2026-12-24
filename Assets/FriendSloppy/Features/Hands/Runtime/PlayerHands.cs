// Hands feature: two floating round hands under the ViewPoint, animated by an Animator for gestures only; locomotion motion is procedural (HandMotion, sibling component).
// Extend: call PlayGesture(clip) from another feature (e.g. Emotes). It never claims the hands lock; callers decide.
using System;
using FriendSloppy.PlayerFeatures;
using UnityEngine;

namespace FriendSloppy.Features.Hands
{
    [RequireComponent(typeof(Animator))]
    public class PlayerHands : MonoBehaviour, IPlayerFeature, IHandSwing, IHandReach
    {
        [Header("References")]
        [SerializeField] private Transform leftHand;  // Hand_L
        [SerializeField] private Transform rightHand; // Hand_R
        [SerializeField] private Renderer[] handRenderers; // renderers tinted by IHandTint
        [SerializeField] private AnimationClip placeholderClip; // clip inside the controller's Gesture state that PlayGesture swaps

        private const string GestureTrigger = "Gesture";
        private const string StopTrigger = "StopGesture";
        private const string GestureState = "Gesture";
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); // URP Lit
        private static readonly int ColorId = Shader.PropertyToID("_Color");         // built-in fallback

        private PlayerContext _ctx;
        private IHandTint _tint;
        private Animator _animator;
        private HandMotion _motion;
        private AnimatorOverrideController _override;
        private MaterialPropertyBlock _block;
        private bool _seenGesture;     // the Gesture state was entered since PlayGesture
        private float _gestureTimeout; // Time.time after which the gesture counts as finished even if never seen (animator off/culled)

        public Vector3 SwingRestPosition { get; private set; }
        public Transform LeftHand => leftHand;
        public Transform RightHand => rightHand;
        public bool IsGesturePlaying { get; private set; }
        public event Action GestureFinished;

        public void Init(PlayerContext context)
        {
            _ctx = context;
            SwingRestPosition = rightHand.localPosition; // authored pose, before any motion layer runs
            _animator = GetComponent<Animator>();

            // The override controller lets PlayGesture swap the placeholder clip without touching the shared controller asset.
            if (_animator.runtimeAnimatorController != null && placeholderClip != null)
            {
                _override = new AnimatorOverrideController(_animator.runtimeAnimatorController);
                _animator.runtimeAnimatorController = _override;
            }

            _tint = _ctx.Get<IHandTint>();
            if (_tint != null) _tint.HandTintChanged += RefreshTint;

            _motion = GetComponent<HandMotion>(); // optional: absent = no procedural motion
            if (_motion != null) _motion.Init(this, _ctx.Root.transform);
            RefreshTint();
        }

        public void Shutdown()
        {
            StopGesture();
            if (_tint != null) _tint.HandTintChanged -= RefreshTint;
            _tint = null;
            _ctx = null;
        }

        /// <summary>Applies the player's IHandTint colour (if any) to the hand renderers. Runs again on HandTintChanged.</summary>
        public void RefreshTint()
        {
            if (_ctx == null || handRenderers == null) return;

            if (_tint == null || !_tint.TryGetHandColor(out Color color)) return;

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

        public bool SetSwingOffset(Vector3 position, Quaternion rotation)
        {
            if (!enabled || _motion == null) return false;

            _motion.SetSwingOffset(position, rotation);
            return true;
        }

        public bool Reach(Vector3 worldPoint, Vector3 normal, bool leftHand)
        {
            if (!enabled || _motion == null || IsGesturePlaying || (!leftHand && _motion.RightHandSwinging)) return false;

            _motion.StartReach(worldPoint, normal, leftHand);
            return true;
        }

        /// <summary>Plays the clip once on the hands (restarts if one is playing). Returns false when clip is null or the feature is off.</summary>
        public bool PlayGesture(AnimationClip clip)
        {
            if (clip == null || !enabled || _override == null) return false;

            if (_motion != null) _motion.StopReach(); // a gesture wins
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

            // Stagger and grabbing win over a press reach.
            if (_motion != null && _motion.IsReaching &&
                (_ctx.IsActionBlocked || (_ctx.HandsBusy && !(_ctx.HandsOwner is IRightHandClaim)))) _motion.StopReach();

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
