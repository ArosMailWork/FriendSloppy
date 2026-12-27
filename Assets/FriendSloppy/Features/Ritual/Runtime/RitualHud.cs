// Ritual feature: the round's HUD - countdown (top centre), mana and checklist (top right), the "ready" hint and the result.
// Read-only; put it on a HUD canvas and assign the parts (RitualBuilder.AddHud does). Texts change only when their value
// does. Extend: a new step goes into RitualRules.Checklist, not here.
using System.Collections.Generic;
using FriendSloppy.Input;
using TMPro;
using UnityEngine;

namespace FriendSloppy.Features.Ritual
{
    public class RitualHud : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text manaText;
        [SerializeField] private RectTransform checklist;
        [SerializeField] private RitualChecklistRow rowTemplate;
        [SerializeField] private TMP_Text readyText;
        [SerializeField] private TMP_Text resultText;

        private readonly List<RitualChecklistRow> _rows = new List<RitualChecklistRow>();
        private bool _wasRunning;
        private float _resultUntil;
        private float _open;          // 0..1, how far the checklist has slid open
        private float _listHeight;    // height of the fully open checklist

        // What the texts currently show.
        private int _shownSeconds;
        private (int, int, int, int, int, int) _shownNumbers;
        private (bool, int, int, bool) _shownHint;

        private void OnEnable()
        {
            _wasRunning = false;
            _resultUntil = 0f;
            Forget();
            panel.SetActive(false);
            readyText.gameObject.SetActive(false);
            resultText.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            RitualManager manager = RitualManager.Instance;
            bool running = manager && manager.Running;
            panel.SetActive(running);
            bool sacrifice = running && manager.Stage == RitualStage.Sacrifice;
            bool ready = running && manager.Ready;
            readyText.gameObject.SetActive(ready || sacrifice);
            if (ready || sacrifice) ShowHint(manager, sacrifice);

            if (running)
            {
                ShowRound(manager);
                Slide(manager.Settings.checklistOpenSeconds);
            }
            else
            {
                Forget(); // the next round starts closed and redraws everything
                if (_wasRunning && manager) ShowResult(manager);
            }

            _wasRunning = running;
            resultText.gameObject.SetActive(!running && Time.unscaledTime < _resultUntil);
        }

        private void Forget()
        {
            _open = 0f;
            _shownSeconds = -1;
            _shownNumbers = (-1, -1, -1, -1, -1, -1);
            _shownHint = (false, -1, -1, false);
        }

        private void ShowRound(RitualManager manager)
        {
            RitualSettings settings = manager.Settings;
            double left = manager.TimeLeft;
            int seconds = Mathf.CeilToInt((float)left);
            if (seconds != _shownSeconds)
            {
                _shownSeconds = seconds;
                timerText.text = RitualRules.FormatTime(seconds);
                timerText.color = left <= settings.warningSeconds ? settings.warningColor : settings.timerColor;
            }

            var numbers = (manager.Mana, manager.ManaQuota, manager.SideCirclesDone, manager.SideCirclesTotal,
                manager.SacrificesLeft, manager.SacrificesNeeded);
            if (numbers == _shownNumbers) return;
            _shownNumbers = numbers;

            string collected = ColorUtility.ToHtmlStringRGB(settings.successColor);
            string quota = ColorUtility.ToHtmlStringRGB(manager.Mana >= manager.ManaQuota ? settings.successColor : settings.failureColor);
            manaText.text = $"<color=#{collected}>{manager.Mana}</color><size=45%> <color=#{quota}>/ {manager.ManaQuota}</color></size>";
            ShowChecklist(manager.Checklist(), settings);
        }

        // Rows are copies of the template, stacked from the top; hidden steps take no space.
        private void ShowChecklist(ChecklistRow[] steps, RitualSettings settings)
        {
            var template = (RectTransform)rowTemplate.transform;
            float padding = -template.anchoredPosition.y;
            float rowHeight = template.sizeDelta.y;

            while (_rows.Count < steps.Length) _rows.Add(Instantiate(rowTemplate, template.parent));

            int shown = 0;
            for (int i = 0; i < _rows.Count; i++)
            {
                bool visible = i < steps.Length && steps[i].State != ChecklistState.Hidden;
                _rows[i].gameObject.SetActive(visible);
                if (!visible) continue;

                _rows[i].Show(steps[i], settings);
                ((RectTransform)_rows[i].transform).anchoredPosition = new Vector2(0f, -(padding + shown * rowHeight));
                shown++;
            }

            _listHeight = 2f * padding + shown * rowHeight;
        }

        private void Slide(float seconds)
        {
            // Stays closed under the loading screen (input layer Cutscene), else nobody sees it open.
            float step = InputEvents.ActiveLayer == InputLayer.Cutscene ? 0f : Time.unscaledDeltaTime;
            _open = seconds > 0f ? Mathf.Min(1f, _open + step / seconds) : 1f;
            var size = new Vector2(checklist.sizeDelta.x, _listHeight * Mathf.SmoothStep(0f, 1f, _open));
            if (checklist.sizeDelta != size) checklist.sizeDelta = size;
        }

        private void ShowHint(RitualManager manager, bool sacrifice)
        {
            float held = sacrifice ? SacrificablePlayer.LocalProgress : ManaCircleFinish.LocalProgress;
            var hint = (sacrifice, sacrifice ? manager.SacrificesLeft : manager.Surplus,
                held > 0f ? Mathf.RoundToInt(held * 100f) : -1, sacrifice && SacrificablePlayer.LocalCanOffer);
            if (hint == _shownHint) return;
            _shownHint = hint;

            (_, int count, int percent, bool canOffer) = hint;
            if (sacrifice)
            {
                string text = $"Bring {count} living {(count == 1 ? "being" : "beings")} to the circle";
                if (percent >= 0) text += $"\nSacrificing yourself... {percent}%";
                else if (canOffer) text += "\nHold [E] to sacrifice yourself";
                readyText.text = text;
                readyText.color = manager.Settings.sacrificeColor;
            }
            else
            {
                string action = percent >= 0 ? $"Finishing... {percent}%" : "Ready! Hold [E] at the mana circle to finish";
                readyText.text = $"{action}\nSurplus +{count}";
                readyText.color = manager.Settings.successColor;
            }
        }

        // Seen running and now over: a late joiner of a finished round gets no result.
        private void ShowResult(RitualManager manager)
        {
            RitualSettings settings = manager.Settings;
            resultText.text = manager.Succeeded
                ? $"RITUAL COMPLETE\n<size=45%>Mana {manager.Mana} / {manager.ManaQuota}   Surplus {manager.Surplus}\nTeam money +${manager.SurplusMoney}</size>"
                : "RITUAL FAILED\n<size=45%>No money earned</size>";
            resultText.color = manager.Succeeded ? settings.successColor : settings.failureColor;
            _resultUntil = Time.unscaledTime + settings.resultSeconds;
        }
    }
}
