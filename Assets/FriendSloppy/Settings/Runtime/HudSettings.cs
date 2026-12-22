// HUD-related user settings read by HUD code (e.g. the crosshair). Set by GameplaySettingsGroup.
using System;

namespace FriendSloppy.Settings
{
    public static class HudSettings
    {
        private static bool _showCrosshair = true;

        public static bool ShowCrosshair
        {
            get => _showCrosshair;
            set { if (_showCrosshair == value) return; _showCrosshair = value; ShowCrosshairChanged?.Invoke(value); }
        }

        public static event Action<bool> ShowCrosshairChanged;
    }
}
