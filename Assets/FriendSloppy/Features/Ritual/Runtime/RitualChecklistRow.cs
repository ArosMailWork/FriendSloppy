// Ritual feature: one row of the HUD checklist (highlight, tick box, label, progress). RitualHud copies the template row the
// builder made and fills it. Extend: add a field here and create it in RitualBuilder.Checklist.
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FriendSloppy.Features.Ritual
{
    public class RitualChecklistRow : MonoBehaviour
    {
        [SerializeField] private Graphic highlight;
        [SerializeField] private Graphic frame;
        [SerializeField] private GameObject tick;
        [SerializeField] private TMP_Text label;
        [SerializeField] private TMP_Text progress;

        public void Show(ChecklistRow row, RitualSettings look)
        {
            bool done = row.State == ChecklistState.Done;
            bool current = row.State == ChecklistState.Current;
            Color main = current ? look.timerColor : look.laterColor;

            highlight.enabled = current;
            tick.SetActive(done);
            frame.color = done ? look.successColor : main;
            label.text = row.Label;
            label.color = done ? look.doneLabelColor : main;
            progress.text = row.Progress;
            progress.color = done ? look.successColor : main;
        }
    }
}
