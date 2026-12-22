// Sample helper (FPS test scene only): gives the local player the scene camera through PlayerFeatureHost.SetViewCamera,
// hides the local player's own body mesh from that camera, and draws a small controls cheat sheet.
// Replace by LocalManager/LocalPlayerBinder in the real game; nothing in the game depends on this file.
using FriendSloppy.PlayerFeatures;
using UnityEngine;
using UnityEngine.Rendering;

namespace FriendSloppy.Samples.FPSTest
{
    public class FPSTestCameraBinder : MonoBehaviour
    {
        [Tooltip("Camera that follows the local player's ViewPoint.")]
        [SerializeField] private Camera viewCamera;

        private bool _hasLocalPlayer;
        private GUIStyle _helpStyle; // created on the first OnGUI (GUI.skin is only available there)

        // Controls cheat sheet shown while playing. One line per row.
        private const string Help =
            "WASD move | Mouse look | Space jump | Shift sprint | Ctrl crouch\n" +
            "E interact (door / button / pick up ball) | Hold RMB grab props | Scroll = distance | hold Q while grabbing = charge throw (heavy props need several players) | MMB ping (hold = wheel, double tap = danger)\n" +
            "1/2/3 inventory slots | LMB use held item (bat: swing, hits stagger players)";

        private static readonly GUIContent HelpContent = new GUIContent(Help);
        private const float HelpMargin = 10f;      // distance from the screen edges and from the mic icon (pixels)
        private const float HelpMaxWidth = 900f;   // wraps beyond this
        private const float MicIconTop = 80f;      // VoiceHudIcon margin.y + size, in its reference pixels
        private const float MicReferenceWidth = 1920f; // VoiceHudIcon canvas scales with screen width

        private void OnEnable() => PlayerFeatureHost.LocalPlayerReady += OnLocalPlayerReady;

        private void OnDisable() => PlayerFeatureHost.LocalPlayerReady -= OnLocalPlayerReady;

        private void OnLocalPlayerReady(PlayerFeatureHost host)
        {
            _hasLocalPlayer = true;
            host.SetViewCamera(viewCamera);

            // The camera sits inside the capsule: keep only its shadow so the player does not see its own body.
            // Renderers under the ViewPoint (the floating hands) stay visible: they are the first-person view.
            foreach (Renderer r in host.GetComponentsInChildren<Renderer>(true))
            {
                if (r.transform.IsChildOf(host.Context.ViewPoint)) continue;
                r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            }
        }

        private void OnGUI()
        {
            if (!_hasLocalPlayer) return;

            _helpStyle ??= new GUIStyle(GUI.skin.label) { wordWrap = true };
            float width = Mathf.Min(HelpMaxWidth, Screen.width - 2f * HelpMargin);
            float height = _helpStyle.CalcHeight(HelpContent, width);
            float bottom = MicIconTop * Screen.width / MicReferenceWidth + HelpMargin; // stay above the mic icon
            float y = Mathf.Max(0f, Screen.height - bottom - height);
            GUI.Label(new Rect(HelpMargin, y, width, height), HelpContent, _helpStyle);
        }
    }
}
