// Player appearance (player root): server-authoritative colour + outfit, owner requests through Commands, visuals built
// on every copy, own look saved locally. Public API: Look, LookChanged, SetColor, Equip, Unequip, Preview, CancelPreview.
// New items/colours are data only (CosmeticCatalog). Docs: .claude/features/cosmetics.md
using System;
using System.Collections.Generic;
using FriendSloppy.PlayerFeatures;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.Cosmetics
{
    [DefaultExecutionOrder(100)] // after the controller has turned the ViewPoint
    public class PlayerCosmetics : NetworkBehaviour, IPlayerFeature, IHandTint
    {
        [SerializeField] private CosmeticCatalog catalog;
        [SerializeField] private Renderer[] tintedRenderers; // body meshes painted with the player colour
        [SerializeField] private Transform bodyAnchor;
        [SerializeField] private Transform headAnchor;       // copies the ViewPoint rotation
        [SerializeField] private Transform viewPoint;
        [SerializeField] private Transform leftHand;
        [SerializeField] private Transform rightHand;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); // URP Lit
        private static readonly int ColorId = Shader.PropertyToID("_Color");         // toon / built-in

        [SyncVar(hook = nameof(OnLookSynced))] private CosmeticLook _look;

        private readonly string[] _preview = new string[CosmeticLook.SlotCount]; // local only; null = no preview
        private readonly string[] _shownIds = new string[CosmeticLook.SlotCount];
        private readonly List<GameObject>[] _shown = new List<GameObject>[CosmeticLook.SlotCount];
        private MaterialPropertyBlock _block;
        private CosmeticLook? _wanted; // owner only: what is saved (the server may not have confirmed it yet)

        // Crouching (root space, metres): clothes are squeezed between these two heights.
        private const float TorsoBottom = -0.25f; // hems below this stay where they are
        private const float NeckHeight = 0.23f;   // collar line: moves down as far as the head
        private IBodyCrouch _crouch;
        private Vector3 _headStand;
        private float _appliedDrop;
        private bool _outfitChanged;

        public CosmeticCatalog Catalog => catalog;

        private void Awake()
        {
            _crouch = GetComponent<IBodyCrouch>();
            if (headAnchor != null) _headStand = headAnchor.localPosition;
        }

        private static CosmeticLook? s_firstLook; // this machine's default look, for this run of the game

        // Domain reload is disabled in Play mode.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => s_firstLook = null;

        /// <summary>The synced look (previews not included).</summary>
        public CosmeticLook Look => _look;

        /// <summary>Raised on every copy when the synced look changed.</summary>
        public event Action LookChanged;

        public event Action HandTintChanged;

        public bool TryGetHandColor(out Color color)
        {
            color = _look.color;
            return _look.HasColor;
        }

        // ------------------------------------------------------------------ unlocks

        /// <summary>Set by whoever sells outfits; null = everything is free. Try-on (preview) is always allowed.</summary>
        public static Func<string, bool> UnlockRule;
        public static event Action UnlocksChanged;
        public static bool IsUnlocked(string id) => string.IsNullOrEmpty(id) || UnlockRule == null || UnlockRule(id);
        public static void NotifyUnlocksChanged() => UnlocksChanged?.Invoke();

        // ------------------------------------------------------------------ owner API

        /// <summary>Owner only. False if not the owner or the colour is not in the palette.</summary>
        public bool SetColor(Color32 color)
        {
            if (!isLocalPlayer || !catalog.IsPaletteColor(color)) return false;

            Remember((_wanted ?? _look).WithColor(color));
            CmdSetColor(color);
            return true;
        }

        /// <summary>Owner only. Empty id = take the slot off. False if not the owner or the id does not fit the slot.</summary>
        public bool Equip(CosmeticSlot slot, string id)
        {
            if (!isLocalPlayer || !catalog.IsValid(slot, id) || !IsUnlocked(id)) return false;

            _preview[(int)slot] = null;
            Remember((_wanted ?? _look).With(slot, id));
            CmdEquip((int)slot, id ?? "");
            Apply();
            return true;
        }

        public bool Unequip(CosmeticSlot slot) => Equip(slot, "");

        /// <summary>Owner only, never synced or saved: show an item (empty id = the bare slot) until CancelPreview or Equip.</summary>
        public bool Preview(CosmeticSlot slot, string id)
        {
            if (!isLocalPlayer || !catalog.IsValid(slot, id)) return false;

            _preview[(int)slot] = id ?? "";
            Apply();
            return true;
        }

        public void CancelPreview()
        {
            Array.Clear(_preview, 0, _preview.Length);
            Apply();
        }

        private void Remember(CosmeticLook look)
        {
            _wanted = look;
            CosmeticSave.Save(look);
        }

        // ------------------------------------------------------------------ server

        public override void OnStartServer()
        {
            var used = new List<Color32>();
            foreach (NetworkIdentity identity in NetworkServer.spawned.Values)
                if (identity != netIdentity && identity.TryGetComponent(out PlayerCosmetics other)) used.Add(other._look.color);
            _look = catalog.DefaultLook(used);
        }

        [Command]
        private void CmdSetColor(Color32 color)
        {
            if (catalog.IsPaletteColor(color)) _look = _look.WithColor(color);
        }

        [Command]
        private void CmdEquip(int slot, string id)
        {
            if (catalog.IsValid((CosmeticSlot)slot, id) && IsUnlocked(id)) _look = _look.With((CosmeticSlot)slot, id);
        }

        [Command]
        private void CmdRestore(CosmeticLook look)
        {
            look = catalog.Sanitize(look, _look.color);
            for (int i = 0; i < CosmeticLook.SlotCount; i++) // a saved item this team has not bought stays off
                if (!IsUnlocked(look.Get((CosmeticSlot)i))) look = look.With((CosmeticSlot)i, "");
            _look = look;
        }

        // ------------------------------------------------------------------ all copies

        public void Init(PlayerContext context)
        {
            Apply();
            if (!context.IsLocal) return;
            if (!CosmeticSave.TryLoad(out CosmeticLook saved))
            {
                // Nothing chosen yet: keep the first default look when this player is spawned again (scene change).
                if (s_firstLook == null)
                {
                    if (_look.HasColor) s_firstLook = _look;
                    return;
                }

                saved = s_firstLook.Value;
            }

            _wanted = saved;
            CmdRestore(saved);
        }

        public void Shutdown()
        {
            _wanted = null;
            Array.Clear(_preview, 0, _preview.Length);
        }

        public override void OnStartClient() => Apply();

        private void OnLookSynced(CosmeticLook _, CosmeticLook __)
        {
            Apply();
            HandTintChanged?.Invoke();
            LookChanged?.Invoke();
        }

        private void LateUpdate()
        {
            if (headAnchor != null && viewPoint != null) headAnchor.rotation = viewPoint.rotation;

            float drop = _crouch?.CrouchDrop ?? 0f;
            if (drop == _appliedDrop && !_outfitChanged) return;

            _appliedDrop = drop;
            _outfitChanged = false;
            if (headAnchor != null) headAnchor.localPosition = _headStand + Vector3.down * drop;
            FitToBody(CosmeticSlot.Necklace, drop);
            FitToBody(CosmeticSlot.Clothes, drop);
        }

        // Shoes stay on the ground and are left alone. The necklace follows the neck rigidly. Clothes parts (direct children
        // of the item prefab) are squeezed with the torso; balls only move, so buttons stay round.
        private void FitToBody(CosmeticSlot slot, float drop)
        {
            List<GameObject> shown = _shown[(int)slot];
            CosmeticItem item = shown == null || shown.Count == 0 ? null : catalog.Find(_shownIds[(int)slot]);
            if (item == null || item.anchor != CosmeticAnchor.Body) return;

            Transform root = shown[0].transform, stand = item.prefab.transform;
            if (slot == CosmeticSlot.Necklace || root.childCount == 0)
            {
                root.localPosition = stand.localPosition + Vector3.down * drop;
                return;
            }

            for (int i = 0; i < stand.childCount && i < root.childCount; i++)
            {
                Transform part = root.GetChild(i), from = stand.GetChild(i);
                Mesh mesh = from.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
                Vector3 position = from.localPosition, scale = from.localScale;
                bool stretches = mesh != null && mesh.name != "Sphere" && Mathf.Abs((from.localRotation * Vector3.up).y) > 0.8f;
                float half = stretches ? mesh.bounds.extents.y * Mathf.Abs(scale.y) : 0f;

                CrouchShape.ShiftSpan(position.y, half, TorsoBottom, NeckHeight, drop, out float y, out float squeeze);
                if (half <= 0f) y = CrouchShape.Shift(position.y, TorsoBottom, NeckHeight, drop);
                position.y = y;
                scale.y *= squeeze;
                part.localPosition = position;
                part.localScale = scale;
            }
        }

        private void Apply()
        {
            if (!isClient || catalog == null) return;

            if (_look.HasColor) Tint(_look.color);
            for (int i = 0; i < CosmeticLook.SlotCount; i++)
            {
                string id = _preview[i] ?? _look.Get((CosmeticSlot)i);
                if (id == (_shownIds[i] ?? "")) continue;

                _shownIds[i] = id;
                Show(i, catalog.Find(id));
            }
        }

        private void Tint(Color color)
        {
            _block ??= new MaterialPropertyBlock();
            foreach (Renderer r in tintedRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_block);
                _block.SetColor(BaseColorId, color);
                _block.SetColor(ColorId, color);
                r.SetPropertyBlock(_block);
            }
        }

        private void Show(int slot, CosmeticItem item)
        {
            List<GameObject> shown = _shown[slot] ??= new List<GameObject>();
            foreach (GameObject go in shown)
            {
                go.SetActive(false); // Destroy is deferred: do not draw old and new in the same frame
                Destroy(go);
            }
            shown.Clear();
            _outfitChanged = true;
            if (item == null || item.prefab == null) return;

            if (item.anchor == CosmeticAnchor.Hands)
            {
                Spawn(item.prefab, leftHand, shown);
                Spawn(item.prefab, rightHand, shown);
            }
            else Spawn(item.prefab, item.anchor == CosmeticAnchor.Head ? headAnchor : bodyAnchor, shown);
        }

        private static void Spawn(GameObject prefab, Transform parent, List<GameObject> shown)
        {
            if (parent == null) return;

            GameObject go = Instantiate(prefab, parent, false);
            // Cancel the parent's scale (hands are scaled spheres): only the item is scaled, never the hand.
            Vector3 s = parent.lossyScale;
            go.transform.localScale = Vector3.Scale(prefab.transform.localScale, new Vector3(1f / s.x, 1f / s.y, 1f / s.z));
            shown.Add(go);
        }
    }
}
