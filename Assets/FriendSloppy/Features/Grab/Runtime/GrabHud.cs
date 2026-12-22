// Grab feature - HUD under the crosshair: throw charge bar + "Too heavy" hint for the local player. Reads PlayerGrabber.Local each frame.
// Put on the HUD canvas and assign the two children (see the FPS test builder); delete the component to drop the HUD.
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FriendSloppy.Features.Grab
{
    public class GrabHud : MonoBehaviour
    {
        [Tooltip("Root of the charge bar, shown only while the throw key is held.")]
        [SerializeField] private GameObject chargeRoot;
        [Tooltip("Filled image (Image Type = Filled) showing the throw charge.")]
        [SerializeField] private Image chargeFill;
        [Tooltip("Text shown while the held prop is too heavy for the current holders.")]
        [SerializeField] private TMP_Text tooHeavyText;

        private void Update()
        {
            PlayerGrabber grabber = PlayerGrabber.Local;
            bool holding = grabber != null && grabber.IsHolding;

            if (chargeRoot != null) chargeRoot.SetActive(holding && grabber.IsCharging);
            if (chargeFill != null && holding) chargeFill.fillAmount = grabber.Charge01;
            if (tooHeavyText != null) tooHeavyText.gameObject.SetActive(holding && grabber.HeldProp.IsTooHeavy);
        }
    }
}
