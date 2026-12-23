// Throw charge indicator around the crosshair for the local player: shows whichever IThrowCharge (held item, grabbed prop) is charging.
// Put on the HUD canvas and assign the arc (see the FPS test builder); delete the folder + those lines to drop it.
using FriendSloppy.PlayerFeatures;
using UnityEngine;

namespace FriendSloppy.Features.ThrowChargeHud
{
    public class ThrowChargeHud : MonoBehaviour
    {
        [SerializeField] private ChargeArcGraphic arc;

        [Tooltip("The throw key must be held this long before anything shows, so a tap does not flicker (s).")]
        [SerializeField] private float showDelay = 0.12f;
        [Tooltip("Fade in / fade out time (s).")]
        [SerializeField] private float fadeIn = 0.08f, fadeOut = 0.12f;
        [Tooltip("Fill colour at 0, half and full charge.")]
        [SerializeField] private Color lowColor = Color.white, midColor = new Color(1f, 0.9f, 0.25f), fullColor = new Color(1f, 0.55f, 0.1f);
        [Tooltip("Full charge pulse: radius growth (0.08 = 8 %) and beats per second.")]
        [SerializeField] private float pulseSize = 0.08f, pulseRate = 3f;

        private PlayerFeatureHost _host;
        private IThrowCharge[] _sources;
        private float _held, _alpha, _charge;

        private void OnEnable()
        {
            PlayerFeatureHost.LocalPlayerReady += OnLocalPlayer;
            if (arc) arc.enabled = false;
        }

        private void OnDisable()
        {
            PlayerFeatureHost.LocalPlayerReady -= OnLocalPlayer;
            _alpha = _held = 0f;
            if (arc) arc.enabled = false;
        }

        private void OnLocalPlayer(PlayerFeatureHost host)
        {
            _host = host;
            _sources = host.GetComponentsInChildren<IThrowCharge>(true);
        }

        private void Update()
        {
            if (!arc) return;

            IThrowCharge source = null;
            if (_host)
                foreach (IThrowCharge candidate in _sources)
                    if (candidate.IsCharging) { source = candidate; break; }

            _held = source != null ? _held + Time.unscaledDeltaTime : 0f;
            bool show = source != null && _held >= showDelay && source.Charge01 > 0f;
            if (show) _charge = source.Charge01; // kept while fading out

            _alpha = Mathf.MoveTowards(_alpha, show ? 1f : 0f, Time.unscaledDeltaTime / Mathf.Max(0.01f, show ? fadeIn : fadeOut));
            arc.enabled = _alpha > 0f;
            if (!arc.enabled) return;

            Color color = _charge < 0.5f ? Color.Lerp(lowColor, midColor, _charge * 2f) : Color.Lerp(midColor, fullColor, _charge * 2f - 1f);
            float pulse = show && _charge >= 1f ? 1f + pulseSize * (0.5f - 0.5f * Mathf.Cos(Time.unscaledTime * pulseRate * Mathf.PI * 2f)) : 1f;
            arc.canvasRenderer.SetAlpha(_alpha);
            arc.Show(_charge, color, pulse);
        }
    }
}
