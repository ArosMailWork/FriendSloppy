// Grab feature - HUD under the crosshair: "Too heavy" hint for the local player (the throw charge is the ThrowChargeHud module). Reads PlayerGrabber.Local each frame.
// Put on the HUD canvas and assign the text (see the FPS test builder); delete the component to drop the HUD.
using TMPro;
using UnityEngine;

namespace FriendSloppy.Features.Grab
{
    public class GrabHud : MonoBehaviour
    {
        [Tooltip("Text shown while the held prop is too heavy for the current holders.")]
        [SerializeField] private TMP_Text tooHeavyText;

        private void Update()
        {
            PlayerGrabber grabber = PlayerGrabber.Local;
            bool holding = grabber != null && grabber.IsHolding;

            if (tooHeavyText != null) tooHeavyText.gameObject.SetActive(holding && grabber.HeldProp.IsTooHeavy);
        }
    }
}
