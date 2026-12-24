// Screen tab: resolution, fullscreen mode (both NeedsConfirm), vsync, FPS cap. Not applied inside the Editor (Game view owns the size).
// A window too big for the desktop is shrunk and moved back on screen, else its edges (and the HUD there) are cut off.
// Delete this file to remove the group.
using System.Collections.Generic;
using UnityEngine;

namespace FriendSloppy.Settings
{
    public static class ScreenSettingsGroup
    {
        private static readonly List<Vector2Int> Sizes = new List<Vector2Int>();
        private static readonly string[] Modes = { "Windowed", "Borderless", "Exclusive fullscreen" };
        private static readonly FullScreenMode[] ModeValues =
            { FullScreenMode.Windowed, FullScreenMode.FullScreenWindow, FullScreenMode.ExclusiveFullScreen };
        // Frame-rate caps offered in the UI; the last entry means "no cap".
        private static readonly int[] FpsCaps = { 30, 60, 120, 144, 240, -1 };
        private static readonly string[] FpsLabels = { "30", "60", "120", "144", "240", "Unlimited" };
        // Room for the window's borders and title bar, in pixels at 100 % Windows scaling (Unity does not report it).
        private static readonly Vector2Int WindowFrame = new Vector2Int(16, 40);

        private static bool _ready; // false while registering, so the first Apply does not run with half-loaded values

        private const string ResolutionId = "screen.resolution";
        private const string ModeId = "screen.mode";

        private static Vector3Int _seen;       // last checked width, height, mode
        private static bool _moveOnScreen;     // a shrunk window still has to be placed inside the desktop

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void Install()
        {
            _ready = false;
            BuildSizes();
            string c = SettingCategories.Screen;

            SettingsService.Register(new SettingDef
            {
                Id = ResolutionId, Category = c, Label = "Resolution", Order = 0, Type = SettingType.Choice,
                OptionsProvider = () => Sizes.ConvertAll(s => $"{s.x} x {s.y}").ToArray(),
                Default = CurrentSizeIndex(), NeedsConfirm = true, Apply = _ => ApplyScreen(),
            });
            SettingsService.Register(new SettingDef
            {
                Id = ModeId, Category = c, Label = "Window mode", Order = 1, Type = SettingType.Choice,
                Options = Modes, Default = CurrentModeIndex(), NeedsConfirm = true, Apply = _ => ApplyScreen(),
            });
            _ready = true;
            ApplyScreen();
            if (!Application.isEditor)
            {
                _seen = default;
                _moveOnScreen = false;
                SettingsRunner.Ensure();
                SettingsRunner.Tick -= KeepWindowOnScreen;
                SettingsRunner.Tick += KeepWindowOnScreen;
            }

            SettingsService.Register(new SettingDef
            {
                Id = "screen.vsync", Category = c, Label = "VSync", Order = 2, Type = SettingType.Toggle,
                Default = QualitySettings.vSyncCount > 0 ? 1f : 0f, Apply = v => QualitySettings.vSyncCount = v >= 0.5f ? 1 : 0,
            });
            SettingsService.Register(new SettingDef
            {
                Id = "screen.fpsCap", Category = c, Label = "FPS limit", Tooltip = "Ignored while VSync is on.", Order = 3,
                Type = SettingType.Choice, Options = FpsLabels, Default = FpsCaps.Length - 1,
                Apply = v => Application.targetFrameRate = FpsCaps[Mathf.Clamp((int)v, 0, FpsCaps.Length - 1)],
            });
        }

        private static void BuildSizes()
        {
            Sizes.Clear();
            foreach (Resolution r in Screen.resolutions)
            {
                var size = new Vector2Int(r.width, r.height);
                if (!Sizes.Contains(size)) Sizes.Add(size);
            }

            if (Sizes.Count == 0) Sizes.Add(new Vector2Int(Screen.width, Screen.height));
            Sizes.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        }

        private static int CurrentSizeIndex()
        {
            int index = Sizes.IndexOf(new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height));
            return index >= 0 ? index : Sizes.Count - 1;
        }

        private static int CurrentModeIndex()
        {
            int index = System.Array.IndexOf(ModeValues, Screen.fullScreenMode);
            return index >= 0 ? index : 1;
        }

        private static void ApplyScreen()
        {
            if (!_ready || Application.isEditor || Sizes.Count == 0) return;

            Vector2Int size = Sizes[Mathf.Clamp((int)SettingsService.Get(ResolutionId), 0, Sizes.Count - 1)];
            FullScreenMode mode = ModeValues[Mathf.Clamp((int)SettingsService.Get(ModeId), 0, ModeValues.Length - 1)];
            Screen.SetResolution(size.x, size.y, mode);
        }

        /// <summary>Largest part of `wanted` whose window, frame included, still fits the desktop work area.</summary>
        public static Vector2Int FitWindow(Vector2Int wanted, Vector2Int workArea, Vector2Int frame) =>
            Vector2Int.Min(wanted, workArea - frame);

        // Watches the real window, so it covers the menu, the mode Unity restored at start-up and Alt+Enter alike.
        private static void KeepWindowOnScreen()
        {
            var now = new Vector3Int(Screen.width, Screen.height, (int)Screen.fullScreenMode);
            if (now == _seen) return; // the display query below allocates
            _seen = now;
            if (Screen.fullScreenMode != FullScreenMode.Windowed) { _moveOnScreen = false; return; }

            DisplayInfo display = Screen.mainWindowDisplayInfo;
            float scale = Screen.dpi > 0f ? Screen.dpi / 96f : 1f;
            var frame = new Vector2Int(Mathf.CeilToInt(WindowFrame.x * scale), Mathf.CeilToInt(WindowFrame.y * scale));
            var size = new Vector2Int(Screen.width, Screen.height);
            Vector2Int fit = FitWindow(size, display.workArea.size, frame);
            if (fit != size)
            {
                _moveOnScreen = true;
                Screen.SetResolution(fit.x, fit.y, FullScreenMode.Windowed); // takes effect next frame: checked again then
            }
            else if (_moveOnScreen)
            {
                _moveOnScreen = false;
                Screen.MoveMainWindowTo(display, display.workArea.position + (display.workArea.size - size - frame) / 2);
            }
        }
    }
}
