// VoiceIcons: small microphone icon floating above a player's head while that player's voice is heard (billboard, not shown on yourself).
// White mic, filled from the bottom by how loud that player talks (like VoiceHudIcon).
// Put it on the player prefab next to VoicePlayer. Extend: swap `sprite` for your own art, change colour / height in the Inspector.
using FriendSloppy.Voice;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.VoiceIcons
{
    [RequireComponent(typeof(VoicePlayer))]
    public class VoiceSpeakingIcon : MonoBehaviour
    {
        [Tooltip("Own art. Empty = the built-in microphone.")]
        [SerializeField] private Sprite sprite;
        [SerializeField] private Color color = new Color(0.35f, 1f, 0.45f, 1f); // loudness fill
        [SerializeField] private Color bodyColor = Color.white;                  // mic behind the fill
        [Tooltip("Height of the icon above the player's pivot (m).")]
        [SerializeField] private float height = 2.2f;
        [Tooltip("Icon height in the world (m).")]
        [SerializeField] private float worldSize = 0.35f;

        private VoicePlayer _player;
        private NetworkIdentity _identity;
        private SpriteRenderer _renderer, _fill;
        private Sprite[] _slices; // built once, so filling allocates nothing per frame

        private void Awake()
        {
            _player = GetComponent<VoicePlayer>();
            _identity = GetComponent<NetworkIdentity>();

            var go = new GameObject("VoiceIcon");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, height, 0f);
            _renderer = NewRenderer(go, bodyColor, 100);
            _renderer.sprite = sprite != null ? sprite : VoiceIconSprites.Mic;
            float spriteHeight = _renderer.sprite.bounds.size.y;
            go.transform.localScale = Vector3.one * (worldSize / Mathf.Max(0.0001f, spriteHeight));

            var fill = new GameObject("Level");
            fill.transform.SetParent(go.transform, false);
            _fill = NewRenderer(fill, color, 101);
            _slices = VoiceIconSprites.BottomSlices(_renderer.sprite);
        }

        private void OnDestroy()
        {
            if (_slices == null) return;
            foreach (Sprite slice in _slices)
            {
                if (slice != null) Destroy(slice);
            }
        }

        private void LateUpdate()
        {
            bool show = !_identity.isLocalPlayer && _player.IsSpeaking;
            if (_renderer.enabled != show) _renderer.enabled = _fill.enabled = show;
            if (!show) return;

            float amount = VoiceIconSprites.FillAmount(_player.VoiceLevel, sprite == null);
            _fill.sprite = _slices[Mathf.RoundToInt(amount * (_slices.Length - 1))];

            Camera cam = Camera.main;
            if (cam != null) _renderer.transform.rotation = cam.transform.rotation; // billboard
        }

        private static SpriteRenderer NewRenderer(GameObject go, Color tint, int order)
        {
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.color = tint;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortingOrder = order;
            renderer.enabled = false;
            return renderer;
        }
    }
}
