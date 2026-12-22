// VoiceIcons: small microphone icon floating above a player's head while that player's voice is heard (billboard, not shown on yourself).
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
        [SerializeField] private Color color = new Color(0.35f, 1f, 0.45f, 1f);
        [Tooltip("Height of the icon above the player's pivot (m).")]
        [SerializeField] private float height = 2.2f;
        [Tooltip("Icon height in the world (m).")]
        [SerializeField] private float worldSize = 0.35f;

        private VoicePlayer _player;
        private NetworkIdentity _identity;
        private SpriteRenderer _renderer;

        private void Awake()
        {
            _player = GetComponent<VoicePlayer>();
            _identity = GetComponent<NetworkIdentity>();

            var go = new GameObject("VoiceIcon");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, height, 0f);
            _renderer = go.AddComponent<SpriteRenderer>();
            _renderer.sprite = sprite != null ? sprite : VoiceIconSprites.Mic;
            _renderer.color = color;
            _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.sortingOrder = 100;
            float spriteHeight = _renderer.sprite.bounds.size.y;
            go.transform.localScale = Vector3.one * (worldSize / Mathf.Max(0.0001f, spriteHeight));
            _renderer.enabled = false;
        }

        private void LateUpdate()
        {
            bool show = !_identity.isLocalPlayer && _player.IsSpeaking;
            if (_renderer.enabled != show) _renderer.enabled = show;
            if (!show) return;

            Camera cam = Camera.main;
            if (cam != null) _renderer.transform.rotation = cam.transform.rotation; // billboard
        }
    }
}
