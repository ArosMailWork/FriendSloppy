// Ritual feature: small overlay with the timer, mana, side circles and the result of the round. Read-only; put it on a HUD canvas
// and assign the texts (RitualBuilder.AddHud does). Extend: add a text and fill it in LateUpdate.
using TMPro;
using UnityEngine;

namespace FriendSloppy.Features.Ritual
{
    public class RitualHud : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text manaText;
        [SerializeField] private TMP_Text sidesText;
        [SerializeField] private TMP_Text resultText;

        private bool _wasRunning;
        private float _resultUntil;

        private void OnEnable()
        {
            _wasRunning = false;
            _resultUntil = 0f;
            panel.SetActive(false);
            resultText.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            RitualManager manager = RitualManager.Instance;
            bool running = manager && manager.Running;
            panel.SetActive(running);

            if (running)
            {
                RitualSettings settings = manager.Settings;
                double left = manager.TimeLeft;
                timerText.text = RitualRules.FormatTime(left);
                timerText.color = left <= settings.warningSeconds ? settings.warningColor : settings.timerColor;
                manaText.text = $"Mana {manager.Mana} / {manager.ManaQuota}";
                sidesText.text = $"Side circles {manager.SideCirclesDone} / {manager.SideCirclesTotal}";
            }
            else if (_wasRunning && manager)
            {
                // Seen running and now over: a late joiner of a finished round gets no result.
                RitualSettings settings = manager.Settings;
                resultText.text = manager.Succeeded ? "RITUAL COMPLETE" : "RITUAL FAILED";
                resultText.color = manager.Succeeded ? settings.successColor : settings.failureColor;
                _resultUntil = Time.unscaledTime + settings.resultSeconds;
            }

            _wasRunning = running;
            resultText.gameObject.SetActive(!running && Time.unscaledTime < _resultUntil);
        }
    }
}
