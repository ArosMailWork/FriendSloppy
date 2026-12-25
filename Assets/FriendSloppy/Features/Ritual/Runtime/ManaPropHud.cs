// Ritual feature: "Mana 11/15" under the crosshair for the prop the local player drags; a fresh loss shows red with "-3", also
// just after the prop was released or thrown. Put on a HUD canvas and assign the text (RitualBuilder.AddHud does).
using FriendSloppy.Features.Grab;
using TMPro;
using UnityEngine;

namespace FriendSloppy.Features.Ritual
{
    public class ManaPropHud : MonoBehaviour
    {
        [SerializeField] private RitualSettings settings;
        [SerializeField] private TMP_Text text;

        private ManaValue _value; // of the prop held now or last

        private void OnEnable()
        {
            _value = null;
            text.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            PlayerGrabber grabber = PlayerGrabber.Local;
            Grabbable held = grabber ? grabber.HeldProp : null;
            if (held) held.TryGetComponent(out _value);

            RitualSettings look = RitualSettings.Or(settings);
            bool lost = _value && _value.LastLoss > 0 && Time.unscaledTime - _value.LastLossTime < look.lossFlashSeconds;
            bool show = _value && (held || lost);
            text.gameObject.SetActive(show);
            if (!show) return;

            string label = $"Mana {_value.Current}/{_value.mana}";
            text.text = lost ? $"{label}  -{_value.LastLoss}" : label;
            text.color = lost ? look.failureColor : look.timerColor;
        }
    }
}
