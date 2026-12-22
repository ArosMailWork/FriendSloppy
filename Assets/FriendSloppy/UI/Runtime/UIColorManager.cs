using System;
using System.Collections.Generic;
using FriendSloppy.Lobby;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FriendSloppy.UI
{
    public class UIColorManager : MonoBehaviour
    {
        public enum Tone
        {
            ProfitGreen,
            LossRed,
            TicketYellow,
            White,
            Black,
            PlayerColor,
            GwyfMainColor,
            GwyfSecondaryColor,
            NPCColor
        }

        [Serializable]
        public class ColorGroup
        {
            public Tone tone;
            public bool useTransparency;
            public bool useEmission;
            public List<Image> images = new List<Image>();
            public List<TextMeshProUGUI> texts = new List<TextMeshProUGUI>();
            public List<TextMeshPro> textMeshPros = new List<TextMeshPro>();
            public List<MeshRenderer> meshRenderers = new List<MeshRenderer>();
            public List<SkinnedMeshRenderer> skinnedMeshRenderers = new List<SkinnedMeshRenderer>();
            public List<Material> decalMaterials = new List<Material>();
            public List<LineRenderer> lineRenderers = new List<LineRenderer>();
        }

        [SerializeField] private UIColorPalette palette;
        [SerializeField] private List<ColorGroup> colorGroups = new List<ColorGroup>();

        private LobbySettings lobbySettings;
        private Color _lastAppliedPlayerColor = new Color(0f, 0f, 0f, 0f);
        private readonly Dictionary<Renderer, Material> _runtimeMaterials = new Dictionary<Renderer, Material>();
        private readonly Dictionary<LineRenderer, Material> _runtimeLineMaterials = new Dictionary<LineRenderer, Material>();

        private void Awake()
        {
            if (lobbySettings == null)
            {
                lobbySettings = Resources.Load<LobbySettings>("LobbySettings");
            }

            if (palette == null)
            {
                palette = Resources.Load<UIColorPalette>("ColorSettings");
                if (palette == null)
                {
                    Debug.LogError("UIColorManager: Failed to load UIColorPalette from Resources/ColorSettings. Please ensure the ColorSettings asset exists in a Resources folder.");
                }
            }
        }

        private void OnEnable()
        {
            UIColorPalette.PaletteChanged += OnPaletteChanged;
            LobbySettings.SettingsChanged += OnLobbySettingsChanged;
            SteamIdComponent.SteamIdChanged += OnSteamIdChanged;
            ApplyColors();
        }

        private void OnDisable()
        {
            UIColorPalette.PaletteChanged -= OnPaletteChanged;
            LobbySettings.SettingsChanged -= OnLobbySettingsChanged;
            SteamIdComponent.SteamIdChanged -= OnSteamIdChanged;
        }

        private void OnSteamIdChanged(SteamIdComponent changed)
        {
            if (changed != null && changed.gameObject == gameObject)
            {
                ApplyColors();
            }
        }

        private void OnPaletteChanged(UIColorPalette changed)
        {
            if (changed == palette)
            {
                ApplyColors();
            }
        }

        private void OnLobbySettingsChanged(LobbySettings settings)
        {
            Color playerColor = GetPlayerColor();
            if (_lastAppliedPlayerColor != playerColor)
            {
                _lastAppliedPlayerColor = playerColor;
                ApplyColors();
            }
        }

        public void ApplyColors()
        {
            if (palette == null) return;

            Color playerColor = GetPlayerColor();

            foreach (ColorGroup group in colorGroups)
            {
                Color color = ResolveToneColor(group.tone, playerColor);
                if (group.useTransparency)
                {
                    color.a = 0.5f;
                }

                ApplyToImages(group.images, color);
                ApplyToTexts(group.texts, color);
                ApplyToTextMeshPros(group.textMeshPros, color);
                ApplyToMeshRenderers(group.meshRenderers, group, color, playerColor);
                ApplyToSkinnedMeshRenderers(group.skinnedMeshRenderers, group, color);
                ApplyToDecalMaterials(group.decalMaterials, group, color, playerColor);
                ApplyToLineRenderers(group.lineRenderers, group, color, playerColor);
            }
        }

        private Color ResolveToneColor(Tone tone, Color playerColor) => tone switch
        {
            Tone.ProfitGreen => palette.profitGreen,
            Tone.LossRed => palette.lossRed,
            Tone.TicketYellow => palette.ticketYellow,
            Tone.White => palette.white,
            Tone.Black => palette.black,
            Tone.PlayerColor => playerColor,
            Tone.GwyfMainColor => palette.gwyfMainColor,
            Tone.GwyfSecondaryColor => palette.gwyfSecondaryColor,
            Tone.NPCColor => palette.NPCColor,
            _ => palette.profitGreen
        };

        private static void ApplyToImages(List<Image> images, Color color)
        {
            foreach (Image image in images)
            {
                if (image)
                {
                    image.color = color;
                }
            }
        }

        private static void ApplyToTexts(List<TextMeshProUGUI> texts, Color color)
        {
            foreach (TextMeshProUGUI text in texts)
            {
                if (text)
                {
                    text.color = color;
                }
            }
        }

        private static void ApplyToTextMeshPros(List<TextMeshPro> textMeshPros, Color color)
        {
            foreach (TextMeshPro text in textMeshPros)
            {
                if (text)
                {
                    text.color = color;
                }
            }
        }

        private void ApplyToMeshRenderers(List<MeshRenderer> renderers, ColorGroup group, Color color, Color playerColor)
        {
            foreach (MeshRenderer renderer in renderers)
            {
                if (!renderer) continue;

                if (!Application.isPlaying)
                {
                    Material shared = renderer.sharedMaterial;
                    if (shared != null)
                    {
                        shared.color = new Color(color.r, color.g, color.b, shared.color.a);
                    }

                    continue;
                }

                Material sharedMaterial = renderer.sharedMaterial;
                if (sharedMaterial == null) continue;

                if (!_runtimeMaterials.TryGetValue(renderer, out Material material))
                {
                    material = new Material(sharedMaterial);
                    _runtimeMaterials[renderer] = material;
                    renderer.material = material;
                }

                material.color = new Color(color.r, color.g, color.b, material.color.a);
                ApplyEmission(material, group.useEmission, playerColor);
            }
        }

        private void ApplyToSkinnedMeshRenderers(List<SkinnedMeshRenderer> renderers, ColorGroup group, Color color)
        {
            foreach (SkinnedMeshRenderer renderer in renderers)
            {
                if (!renderer) continue;

                if (!Application.isPlaying)
                {
                    Material shared = renderer.sharedMaterial;
                    if (shared != null)
                    {
                        shared.color = new Color(color.r, color.g, color.b, shared.color.a);
                    }

                    continue;
                }

                Material sharedMaterial = renderer.sharedMaterial;
                if (sharedMaterial == null) continue;

                if (!_runtimeMaterials.TryGetValue(renderer, out Material material))
                {
                    material = new Material(sharedMaterial);
                    _runtimeMaterials[renderer] = material;
                    renderer.material = material;
                }

                material.color = new Color(color.r, color.g, color.b, material.color.a);
            }
        }

        private static void ApplyToDecalMaterials(List<Material> materials, ColorGroup group, Color color, Color playerColor)
        {
            foreach (Material material in materials)
            {
                if (!material) continue;

                material.SetColor("_Tint", color);
                ApplyEmission(material, group.useEmission, playerColor);
            }
        }

        private void ApplyToLineRenderers(List<LineRenderer> renderers, ColorGroup group, Color color, Color playerColor)
        {
            foreach (LineRenderer renderer in renderers)
            {
                if (!renderer) continue;

                if (!Application.isPlaying)
                {
                    renderer.sharedMaterial.color = new Color(color.r, color.g, color.b, renderer.sharedMaterial.color.a);
                    continue;
                }

                if (!_runtimeLineMaterials.TryGetValue(renderer, out Material material))
                {
                    Material sharedMaterial = renderer.sharedMaterial;
                    if (sharedMaterial == null) continue;

                    material = new Material(sharedMaterial);
                    _runtimeLineMaterials[renderer] = material;
                    renderer.material = material;
                }

                material.color = new Color(color.r, color.g, color.b, material.color.a);
                ApplyEmission(material, group.useEmission, playerColor);
            }
        }

        private static void ApplyEmission(Material material, bool useEmission, Color playerColor)
        {
            if (!material.HasProperty("_EmissionColor")) return;

            if (useEmission)
            {
                material.SetColor("_EmissionColor", playerColor);
                material.EnableKeyword("_EMISSION");
            }
            else
            {
                material.DisableKeyword("_EMISSION");
            }
        }

        private Color GetPlayerColor()
        {
            if (lobbySettings == null) return palette.playerColor;

            if (TryGetComponent(out SteamIdComponent steamIdComponent))
            {
                PlayerInfo info = lobbySettings.GetPlayerBySteamId(steamIdComponent.SteamId);
                return info != null ? info.playerColor : palette.playerColor;
            }

            return palette.playerColor;
        }
    }
}
