// Shows/hides the crosshair object following HudSettings.ShowCrosshair (Gameplay > Crosshair setting). Put it on any always-active object of the HUD.
using FriendSloppy.Settings;
using UnityEngine;

namespace FriendSloppy.UI.Settings
{
    public class CrosshairBinding : MonoBehaviour
    {
        [SerializeField] private GameObject crosshair;

        private void OnEnable()
        {
            HudSettings.ShowCrosshairChanged += Apply;
            Apply(HudSettings.ShowCrosshair);
        }

        private void OnDisable() => HudSettings.ShowCrosshairChanged -= Apply;

        private void Apply(bool show)
        {
            if (crosshair != null) crosshair.SetActive(show);
        }
    }
}
