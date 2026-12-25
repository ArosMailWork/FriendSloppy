// Sample helper (FPS test scene only): gives the local player the scene camera through PlayerFeatureHost.SetViewCamera,
// hides the local player's own body mesh from that camera, and draws a small controls cheat sheet.
// Replace by LocalManager/LocalPlayerBinder in the real game; nothing in the game depends on this file.
using FriendSloppy.PlayerFeatures;
using UnityEngine;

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
            "1/2 or scroll = select slot (that item is in your hand) | Q = throw | LMB use held item (bat: swing, hits stagger players)\n" +
            "Swap stone: LMB = throw it at someone, LMB again = trade places, Q = call it back";

        private static readonly GUIContent HelpContent = new GUIContent(Help);
        private const float HelpMargin = 10f;      // distance from the screen edges and from the mic icon
        private const float HelpMaxWidth = 900f;   // wraps beyond this
        private const float MicIconTop = 80f;      // VoiceHudIcon margin.y + size
        private static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f); // same as the game canvases

        private void OnEnable() => PlayerFeatureHost.LocalPlayerReady += OnLocalPlayerReady;

        private void OnDisable() => PlayerFeatureHost.LocalPlayerReady -= OnLocalPlayerReady;

        private void OnLocalPlayerReady(PlayerFeatureHost host)
        {
            _hasLocalPlayer = true;
            host.SetViewCamera(viewCamera);
        }

        private void OnGUI()
        {
            if (!_hasLocalPlayer) return;

            _helpStyle ??= new GUIStyle(GUI.skin.label) { wordWrap = true };
            // Lay out in reference pixels and scale like the canvases (Expand), so it matches the HUD on every screen.
            float scale = Mathf.Min(Screen.width / ReferenceResolution.x, Screen.height / ReferenceResolution.y);
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Mathf.Min(HelpMaxWidth, Screen.width / scale - 2f * HelpMargin);
            float height = _helpStyle.CalcHeight(HelpContent, width);
            float y = Mathf.Max(0f, Screen.height / scale - MicIconTop - HelpMargin - height); // stay above the mic icon
            GUI.Label(new Rect(HelpMargin, y, width, height), HelpContent, _helpStyle);
            GUI.matrix = previous;
        }
    }
}
