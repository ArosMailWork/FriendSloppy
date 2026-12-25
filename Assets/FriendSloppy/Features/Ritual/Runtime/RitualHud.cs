// Ritual feature: small overlay with the timer, mana, side circles, the "ready" hint and the result. Read-only; put it on a HUD canvas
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
        [SerializeField] private TMP_Text readyText;
        [SerializeField] private TMP_Text resultText;

        private bool _wasRunning;
        private float _resultUntil;

        private void OnEnable()
        {
            _wasRunning = false;
            _resultUntil = 0f;
            panel.SetActive(false);
            readyText.gameObject.SetActive(false);
            resultText.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            RitualManager manager = RitualManager.Instance;
            bool running = manager && manager.Running;
            panel.SetActive(running);
            bool ready = running && manager.Ready;
            bool sacrifice = running && manager.Stage == RitualStage.Sacrifice;
            readyText.gameObject.SetActive(ready || sacrifice);
            if (sacrifice)
            {
                int left = manager.SacrificesLeft;
                string text = $"Bring {left} living {(left == 1 ? "being" : "beings")} to the circle";
                float self = SacrificablePlayer.LocalProgress;
                if (self > 0f) text += $"\nSacrificing yourself... {Mathf.RoundToInt(self * 100f)}%";
                else if (SacrificablePlayer.LocalCanOffer) text += "\nHold [E] to sacrifice yourself";
                readyText.text = text;
                readyText.color = manager.Settings.sacrificeColor;
            }
            else if (ready)
            {
                float held = ManaCircleFinish.LocalProgress;
                string action = held > 0f ? $"Finishing... {Mathf.RoundToInt(held * 100f)}%" : "Ready! Hold [E] at the mana circle to finish";
                readyText.text = $"{action}\nSurplus +{manager.Surplus}";
                readyText.color = manager.Settings.successColor;
            }

            if (running)
            {
                RitualSettings settings = manager.Settings;
                double left = manager.TimeLeft;
                timerText.text = RitualRules.FormatTime(left);
                timerText.color = left <= settings.warningSeconds ? settings.warningColor : settings.timerColor;
                manaText.text = $"Mana {manager.Mana} / {manager.ManaQuota}";
                sidesText.text = $"Side circles {manager.SideCirclesDone} / {manager.SideCirclesTotal}\nSacrifices needed: {manager.SacrificesLeft}";
            }
            else if (_wasRunning && manager)
            {
                // Seen running and now over: a late joiner of a finished round gets no result.
                RitualSettings settings = manager.Settings;
                resultText.text = manager.Succeeded
                    ? $"RITUAL COMPLETE\n<size=45%>Mana {manager.Mana} / {manager.ManaQuota}   Surplus {manager.Surplus}\nTeam money +${manager.SurplusMoney}</size>"
                    : "RITUAL FAILED\n<size=45%>No money earned</size>";
                resultText.color = manager.Succeeded ? settings.successColor : settings.failureColor;
                _resultUntil = Time.unscaledTime + settings.resultSeconds;
            }

            _wasRunning = running;
            resultText.gameObject.SetActive(!running && Time.unscaledTime < _resultUntil);
        }
    }
}
