// Ritual feature: "Blue vase   Mana 11/15" under the crosshair for the prop the local player looks at (grab aim, walls block it)
// or drags; a fresh loss shows red with "-3", also just after the prop was released or thrown. Put on a HUD canvas and assign the
// text (RitualBuilder.AddHud does). Range and colors: RitualSettings.
using FriendSloppy.Features.Grab;
using TMPro;
using UnityEngine;

namespace FriendSloppy.Features.Ritual
{
    public class ManaPropHud : MonoBehaviour
    {
        [SerializeField] private RitualSettings settings;
        [SerializeField] private TMP_Text text;

        private ManaValue _dragged; // held now or last
        private ManaValue _shown;   // what the text currently says
        private int _shownCurrent, _shownLoss;
        private string _shownName;

        private void OnEnable()
        {
            _dragged = _shown = null;
            text.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            RitualSettings look = RitualSettings.Or(settings);
            PlayerGrabber grabber = PlayerGrabber.Local;
            Grabbable held = grabber ? grabber.HeldProp : null;

            ManaValue value = null;
            if (held)
            {
                held.TryGetComponent(out _dragged);
                value = _dragged;
            }
            else
            {
                if (grabber && grabber.TryAim(look.manaLookRange, out RaycastHit hit)) value = hit.collider.GetComponentInParent<ManaValue>();
                if (!value && Loss(_dragged, look) > 0) value = _dragged;
            }

            text.gameObject.SetActive(value);
            if (!value) return;

            int loss = Loss(value, look);
            if (value == _shown && value.Current == _shownCurrent && loss == _shownLoss) return;

            if (value != _shown) _shownName = value.name.Replace("(Clone)", "");
            _shown = value;
            _shownCurrent = value.Current;
            _shownLoss = loss;

            string label = $"{_shownName}   Mana {value.Current}/{value.mana}";
            text.text = loss > 0 ? $"{label}  -{loss}" : label;
            text.color = loss > 0 ? look.failureColor : look.timerColor;
        }

        // The loss still flashing on this prop, else 0.
        private static int Loss(ManaValue value, RitualSettings look) =>
            value && Time.unscaledTime - value.LastLossTime < look.lossFlashSeconds ? value.LastLoss : 0;
    }
}
