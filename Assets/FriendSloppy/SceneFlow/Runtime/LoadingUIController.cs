using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace FriendSloppy.SceneFlow
{
    /// <summary>
    /// Loading screen driven by SceneTransitionPlan: ShowAsync covers the screen, HideAsync reveals
    /// the newly loaded scene. The canvas is forced to Screen Space - Overlay so it always draws on top
    /// of every camera and is never touched by any camera's post-processing.
    /// The optional fallback camera only clears the screen to black while no other camera exists;
    /// it is never tagged MainCamera, so Camera.main always belongs to the content scene.
    /// </summary>
    public class LoadingUIController : MonoBehaviour
    {
        [SerializeField] private Canvas canvas;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private int sortingOrder = 1000;
        [SerializeField] private Camera fallbackCamera;

        [Header("Content")]
        [SerializeField] private Slider progressBar;
        [SerializeField] private Image coverImage;
        [Tooltip("Speed the progress bar lerps towards the real progress.")]
        [SerializeField] private float progressLerpSpeed = 10f;
        [Tooltip("Loading screen stays fully covered at least this long (seconds), even if loading finishes sooner.")]
        [SerializeField] private float minLoadingDuration = 0.2f;

        [Header("Fade")]
        [SerializeField] private float fadeInDuration = 0.25f;
        [SerializeField] private float fadeOutDuration = 0.5f;
        [Tooltip("Optional. If set, fade-out plays this trigger and waits for the animation event OnFadeOutAnimationComplete.")]
        [SerializeField] private Animator animator;
        [SerializeField] private string fadeOutTrigger = "FadeOut";
        [Tooltip("Safety net if the animation event is missing, so a transition can never hang.")]
        [SerializeField] private float animatorTimeout = 5f;

        public UnityEvent loadingStart, loadingEnd;

        private UniTaskCompletionSource _fadeOutDone;
        private float _targetRatio, _displayRatio;
        private float _coveredAt;

        private void Awake()
        {
            if (canvas != null)
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = sortingOrder;
            }

            if (fallbackCamera != null)
            {
                // Renders first, draws nothing, just clears. Scene cameras (higher depth) draw over it.
                fallbackCamera.tag = "Untagged"; // never compete with the content scene for Camera.main
                fallbackCamera.depth = -100;
                fallbackCamera.clearFlags = CameraClearFlags.SolidColor;
                fallbackCamera.backgroundColor = Color.black;
                fallbackCamera.cullingMask = 0;
                var data = fallbackCamera.GetUniversalAdditionalCameraData();
                data.renderType = CameraRenderType.Base;
                data.renderPostProcessing = false;
            }

            // Animator is only enabled for fade-out, otherwise its default state would fight the code fade-in.
            if (animator != null) animator.enabled = false;

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = true; // swallow clicks to the scenes below while visible
            }
        }

        private void OnEnable()
        {
            if (SceneDirector.Instance != null)
                SceneDirector.Instance.CurrentProgress.OnProgressChanged += UpdateUI;
        }

        private void OnDisable()
        {
            if (SceneDirector.Instance != null)
                SceneDirector.Instance.CurrentProgress.OnProgressChanged -= UpdateUI;
        }

        private void UpdateUI(float ratio) => _targetRatio = ratio;

        private void Update()
        {
            // Unscaled time: the game may be paused (timeScale = 0) during a transition.
            _displayRatio = Mathf.Lerp(_displayRatio, _targetRatio, 1f - Mathf.Exp(-progressLerpSpeed * Time.unscaledDeltaTime));
            if (_targetRatio - _displayRatio < 0.001f) _displayRatio = _targetRatio;
            if (progressBar != null) progressBar.value = _displayRatio;

            // Fallback only while no other camera renders (old scene gone, new one not loaded yet).
            if (fallbackCamera != null)
                fallbackCamera.enabled = Camera.allCamerasCount == (fallbackCamera.enabled ? 1 : 0);
        }

        /// <summary>Fades the cover in. Completes only when the screen is fully covered.</summary>
        public async UniTask ShowAsync(Sprite cover = null)
        {
            if (coverImage != null)
            {
                coverImage.enabled = cover != null;
                if (cover != null) coverImage.sprite = cover;
            }

            _targetRatio = _displayRatio = 0f;
            if (progressBar != null) progressBar.value = 0f;
            loadingStart.Invoke();
            await FadeAsync(0f, 1f, fadeInDuration);
            _coveredAt = Time.unscaledTime;
        }

        /// <summary>Waits until the bar is full and minLoadingDuration has passed, then fades the cover out.</summary>
        public async UniTask HideAsync()
        {
            await UniTask.WaitUntil(
                () => _displayRatio >= 1f && Time.unscaledTime - _coveredAt >= minLoadingDuration,
                PlayerLoopTiming.Update, destroyCancellationToken);

            loadingEnd.Invoke();

            if (animator == null)
            {
                await FadeAsync(1f, 0f, fadeOutDuration);
                return;
            }

            _fadeOutDone = new UniTaskCompletionSource();
            animator.enabled = true;
            animator.SetTrigger(fadeOutTrigger);

            var timedOut = await _fadeOutDone.Task
                .TimeoutWithoutException(TimeSpan.FromSeconds(animatorTimeout), DelayType.UnscaledDeltaTime);
            if (timedOut)
                Debug.LogWarning($"[Loading] '{fadeOutTrigger}' animation never called OnFadeOutAnimationComplete; continuing.", this);
        }

        // CALLED BY ANIMATION EVENT at the end of the FadeOut clip
        public void OnFadeOutAnimationComplete() => _fadeOutDone?.TrySetResult();

        private async UniTask FadeAsync(float from, float to, float duration)
        {
            if (canvasGroup == null) return;

            // Unscaled time: the game may be paused (timeScale = 0) during a transition.
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                canvasGroup.alpha = Mathf.Lerp(from, to, t / duration);
                await UniTask.Yield(PlayerLoopTiming.Update, destroyCancellationToken);
            }
            canvasGroup.alpha = to;
        }
    }
}
