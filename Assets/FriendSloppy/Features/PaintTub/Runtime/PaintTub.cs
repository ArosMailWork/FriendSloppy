// Tub full of paint: the server keeps which palette colour is in it (synced, so late joiners see it); every player dyes
// only themselves by standing or jumping in (PlayerCosmetics.SetColor). Put PaintColorButton children next to it to
// change the colour. Local space: pivot on the floor, centre of the basin. Docs: .claude/features/paint-tub.md
using FriendSloppy.Features.Cosmetics;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.PaintTub
{
    public class PaintTub : NetworkBehaviour
    {
        [SerializeField] private CosmeticCatalog catalog;     // palette = the colours the tub can hold
        [SerializeField] private Renderer paint;              // surface painted with the current colour, no collider
        [SerializeField] private ParticleSystem splash;       // played where someone gets dyed
        [SerializeField] private Vector2 innerSize = new Vector2(2f, 1.6f); // inside of the basin (x, z), meters
        [SerializeField] private float paintHeight = 0.25f;   // feet at or below this count as in the paint
        [SerializeField] private float colorChangeTime = 0.4f; // seconds of the colour blend

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); // URP Lit
        private static readonly int ColorId = Shader.PropertyToID("_Color");         // toon / built-in
        private const float SplashReach = 4f; // server: a splash is only accepted this close to the tub

        [SyncVar] private int _colorIndex;

        private MaterialPropertyBlock _block;
        private Color _shown, _from, _target;
        private float _blend = 1f;
        private bool _hasShown;
        private Color32? _requested; // local player: colour already asked for, so no repeated Commands

        public CosmeticCatalog Catalog => catalog;

        public Color32 PaintColor => catalog.palette[Mathf.Clamp(_colorIndex, 0, catalog.palette.Count - 1)];

        [Server]
        public void ServerSetColor(int index)
        {
            if (index >= 0 && index < catalog.palette.Count) _colorIndex = index;
        }

        public override void OnStartClient()
        {
            _hasShown = false; // first frame snaps to the synced colour
            _requested = null;
        }

        private void Update()
        {
            if (!isClient || catalog == null || catalog.palette.Count == 0) return;

            Blend(PaintColor);
            DyeLocalPlayer(PaintColor);
        }

        private void Blend(Color color)
        {
            if (!_hasShown)
            {
                _hasShown = true;
                _shown = _from = _target = color;
                _blend = 1f;
                Show(color);
                return;
            }

            if (color != _target)
            {
                _from = _shown;
                _target = color;
                _blend = 0f;
            }

            if (_blend >= 1f) return;

            _blend = Mathf.Clamp01(_blend + Time.deltaTime / Mathf.Max(colorChangeTime, 0.01f));
            _shown = Color.Lerp(_from, _target, _blend);
            Show(_shown);
        }

        private void Show(Color color)
        {
            if (paint == null) return;

            _block ??= new MaterialPropertyBlock();
            paint.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, color);
            _block.SetColor(ColorId, color);
            paint.SetPropertyBlock(_block);
        }

        private void DyeLocalPlayer(Color32 color)
        {
            NetworkIdentity player = NetworkClient.localPlayer;
            if (player == null || !player.TryGetComponent(out PlayerCosmetics cosmetics) ||
                !player.TryGetComponent(out Collider body) || !IsInPaint(body))
            {
                _requested = null;
                return;
            }

            if (_requested.HasValue && CosmeticCatalog.Same(_requested.Value, color)) return;
            if (CosmeticCatalog.Same(cosmetics.Look.color, color) && !_requested.HasValue) return;
            if (!cosmetics.SetColor(color)) return;

            _requested = color;
            CmdSplash();
        }

        private bool IsInPaint(Collider body)
        {
            Bounds bounds = body.bounds;
            var feet = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            return PaintLogic.IsInPaint(transform.InverseTransformPoint(feet), innerSize, paintHeight);
        }

        [Command(requiresAuthority = false)]
        private void CmdSplash(NetworkConnectionToClient sender = null)
        {
            if (sender?.identity == null) return;

            Vector3 at = sender.identity.transform.position;
            if ((at - transform.position).sqrMagnitude <= SplashReach * SplashReach) RpcSplash(at, PaintColor);
        }

        [ClientRpc]
        private void RpcSplash(Vector3 at, Color32 color)
        {
            if (splash == null) return;

            splash.transform.position = new Vector3(at.x, transform.position.y + paintHeight, at.z);
            ParticleSystem.MainModule main = splash.main;
            main.startColor = (Color)color;
            splash.Play();
        }
    }
}
