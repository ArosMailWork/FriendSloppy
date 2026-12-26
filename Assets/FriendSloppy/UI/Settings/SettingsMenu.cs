// Settings screen built AT RUNTIME from SettingsService: one tab per category with settings (SettingCategories.Order), one row per
// SettingDef (by Order), widget chosen by SettingType. NEW SETTING = NEW SettingDef, NO UI WORK. New widget kind = one Build*Row method + a case in BuildRow.
// Values apply live; PlayerPrefs are flushed on Close. NeedsConfirm settings get a 10 s keep/revert dialog. Opened/closed by EscapeMenu.
using System;
using System.Collections.Generic;
using System.Linq;
using FriendSloppy.Input;
using FriendSloppy.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FriendSloppy.UI.Settings
{
    [RequireComponent(typeof(MenuStyle), typeof(ConfirmDialog))]
    public class SettingsMenu : MonoBehaviour
    {
        private const float RowHeight = 60f;
        private const float ConfirmSeconds = 10f; // keep/revert countdown for NeedsConfirm settings
        private const string BindingMap = "Player";

        private MenuStyle _style;
        private ConfirmDialog _confirm;
        private FadePanel _overlay;
        private RectTransform _tabs, _content;
        private ScrollRect _scroll;
        private TMP_Text _title;
        private string _tab;
        private bool _dirty, _rebinding;
        private Action _onClosed;
        private readonly List<string> _tabIds = new List<string>();     // categories the tab buttons were built for
        private readonly List<Button> _tabButtons = new List<Button>(); // same order as _tabIds
        private readonly Dictionary<object, GameObject> _rows = new Dictionary<object, GameObject>(); // by SettingDef, or section name
        private readonly List<object> _wanted = new List<object>();
        private readonly List<Action> _keyRefreshers = new List<Action>(); // re-evaluate conflicts after any rebind
        private readonly List<Action> _valueRefreshers = new List<Action>(); // re-read the shown values

        public bool IsOpen => _overlay != null && _overlay.Shown;
        public bool IsRebinding => _rebinding;

        private void Awake()
        {
            _style = GetComponent<MenuStyle>();
            _confirm = GetComponent<ConfirmDialog>();
            BuildFrame();
        }

        private void OnEnable()
        {
            SettingsService.Registered += MarkDirty; // e.g. audio buses arrive late
            SettingsService.Changed += RefreshValues; // one row can change others (graphics "Quality")
        }

        private void OnDisable()
        {
            SettingsService.Registered -= MarkDirty;
            SettingsService.Changed -= RefreshValues;
            if (IsOpen) ResetLiveChecks(); // scene left while the menu was open
        }

        private void MarkDirty() => _dirty = true;

        private void RefreshValues(SettingDef _)
        {
            foreach (Action refresh in _valueRefreshers) refresh();
        }

        private void LateUpdate()
        {
            if (!_dirty || !IsOpen) return;

            // Rows came or went while open: keep the others, so scroll position and a dragged slider survive.
            _dirty = false;
            RefreshTabs();
            SyncRows();
        }

        public void Open(Action onClosed)
        {
            _onClosed = onClosed;
            Rebuild(); // also re-reads Choice option providers
            _overlay.Show(true);
        }

        public void Close()
        {
            if (!IsOpen) return;

            ResetLiveChecks();
            SettingsService.Save();
            _overlay.Show(false);
            Action callback = _onClosed;
            _onClosed = null;
            callback?.Invoke();
        }

        private static void ResetLiveChecks()
        {
            foreach (SettingDef def in SettingsService.All.Where(d => d.ResetOnClose).ToList())
                SettingsService.Set(def.Id, def.Default, false);
        }

        // ------------------------------------------------------------------ frame

        private void BuildFrame()
        {
            _overlay = UiKit.Overlay(transform, "SettingsMenu");
            var panel = UiKit.Box(_overlay.transform, "Panel", UiKit.Panel);
            UiKit.Center(panel.rectTransform, new Vector2(1320f, 800f));

            _title = UiKit.Label(panel.transform, "SETTINGS", _style.boldFont, 46f, UiKit.TextColor);
            UiKit.Place(_title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(40f, -100f), new Vector2(-40f, -20f));

            _tabs = UiKit.NewRect("Tabs", panel.transform);
            UiKit.Place(_tabs, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(40f, 110f), new Vector2(290f, -110f));
            var tabLayout = UiKit.Layout<VerticalLayoutGroup>(_tabs.gameObject, 8f);
            tabLayout.childAlignment = TextAnchor.UpperCenter;
            tabLayout.childForceExpandWidth = true;

            RectTransform viewport = UiKit.NewRect("Viewport", panel.transform);
            UiKit.Place(viewport, Vector2.zero, Vector2.one, new Vector2(320f, 110f), new Vector2(-40f, -110f));
            viewport.gameObject.AddComponent<RectMask2D>();
            _content = UiKit.NewRect("Content", viewport);
            _content.anchorMin = new Vector2(0f, 1f); _content.anchorMax = new Vector2(1f, 1f); _content.pivot = new Vector2(0.5f, 1f);
            _content.sizeDelta = Vector2.zero;
            var rows = UiKit.Layout<VerticalLayoutGroup>(_content.gameObject, 6f);
            rows.childForceExpandWidth = true;
            _content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _scroll = panel.gameObject.AddComponent<ScrollRect>();
            _scroll.viewport = viewport; _scroll.content = _content;
            _scroll.horizontal = false; _scroll.scrollSensitivity = 40f;
            _scroll.movementType = ScrollRect.MovementType.Clamped;

            RectTransform footer = UiKit.NewRect("Footer", panel.transform);
            UiKit.Place(footer, Vector2.zero, new Vector2(1f, 0f), new Vector2(40f, 30f), new Vector2(-40f, 94f));
            var footerLayout = UiKit.Layout<HorizontalLayoutGroup>(footer.gameObject, 16f);
            footerLayout.childAlignment = TextAnchor.MiddleRight;
            UiKit.Size(UiKit.MakeButton(footer, "Reset tab", _style.boldFont, 26f, UiKit.Danger, OnResetTab, out _), 220f, 64f);
            UiKit.Size(UiKit.MakeButton(footer, "Back", _style.boldFont, 26f, UiKit.ButtonColor, Close, out _), 220f, 64f);
        }

        private void OnResetTab()
        {
            string tab = _tab;
            _confirm.Show($"Reset all {tab} settings to default?", "Reset", "Cancel", () =>
            {
                SettingsService.ResetCategory(tab);
                Rebuild();
            }, null);
        }

        // ------------------------------------------------------------------ tabs + rows

        private void Rebuild()
        {
            _dirty = false;
            _keyRefreshers.Clear();
            _valueRefreshers.Clear();
            _rows.Clear();
            Clear(_content);
            RefreshTabs();
            SyncRows();

            LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
            _scroll.StopMovement();
            _content.anchoredPosition = Vector2.zero; // top (pivot is top), independent of the layout state
        }

        private void RefreshTabs()
        {
            List<string> tabs = SettingCategories.Order.Where(c => SettingsService.InCategory(c).Any()).ToList();
            if (_tab == null || !tabs.Contains(_tab)) _tab = tabs.FirstOrDefault();

            if (!tabs.SequenceEqual(_tabIds)) BuildTabs(tabs); // keep the buttons otherwise: recreating them flickers
            for (int i = 0; i < _tabButtons.Count; i++)
                UiKit.Tint(_tabButtons[i], _tabIds[i] == _tab ? UiKit.Accent : UiKit.ButtonColor);
        }

        /// <summary>Makes the rows match the registry: removes stale ones, builds missing ones, fixes the order.</summary>
        private void SyncRows()
        {
            _wanted.Clear();
            string section = null;
            foreach (SettingDef def in SettingsService.InCategory(_tab))
            {
                if (def.Section != null && def.Section != section) _wanted.Add(def.Section);
                section = def.Section;
                _wanted.Add(def);
            }

            foreach (object key in _rows.Keys.Where(k => !_wanted.Contains(k)).ToList())
            {
                Discard(_rows[key]);
                _rows.Remove(key);
            }

            int index = 0;
            foreach (object key in _wanted)
            {
                if (!_rows.TryGetValue(key, out GameObject row))
                    _rows[key] = row = key is SettingDef def ? BuildRow(def) : BuildSection((string)key);
                // Destroyed rows stay children until the end of the frame; they are inactive and do not affect layout.
                row.transform.SetSiblingIndex(index++);
            }
        }

        private GameObject BuildSection(string title)
        {
            TMP_Text text = UiKit.Label(_content, title, _style.boldFont, 30f, UiKit.Muted, TextAlignmentOptions.BottomLeft);
            UiKit.Size(text, -1f, 48f);
            return text.gameObject;
        }

        private void BuildTabs(List<string> tabs)
        {
            Clear(_tabs);
            _tabButtons.Clear();
            _tabIds.Clear();
            _tabIds.AddRange(tabs);
            foreach (string tab in tabs)
            {
                string captured = tab;
                Button b = UiKit.MakeButton(_tabs, tab, _style.boldFont, 26f, UiKit.ButtonColor, () => { _tab = captured; Rebuild(); }, out TMP_Text label);
                label.alignment = TextAlignmentOptions.MidlineLeft;
                label.margin = new Vector4(20f, 0f, 0f, 0f);
                UiKit.Size(b, -1f, 60f);
                _tabButtons.Add(b);
            }
        }

        private static void Clear(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--) Discard(parent.GetChild(i).gameObject);
        }

        private static void Discard(GameObject go)
        {
            go.SetActive(false); // hide at once, Destroy happens at end of frame
            Destroy(go);
        }

        private GameObject BuildRow(SettingDef def)
        {
            RectTransform row = UiKit.NewRect(def.Id, _content);
            row.gameObject.AddComponent<Image>().color = UiKit.Row;
            var layout = UiKit.Layout<HorizontalLayoutGroup>(row.gameObject, 16f);
            layout.padding = new RectOffset(20, 20, 6, 6);
            layout.childAlignment = TextAnchor.MiddleCenter;
            UiKit.Size(row, -1f, RowHeight);

            TMP_Text label = UiKit.Label(row, def.Label, _style.mediumFont, 28f, UiKit.TextColor);
            UiKit.Size(label, 300f, -1f, 1f);

            switch (def.Type)
            {
                case SettingType.Slider:
                    if (def.SetMuted != null) BuildMutableSlider(row, label, def);
                    else BuildSlider(row, def);
                    break;
                case SettingType.Toggle: BuildToggle(row, def); break;
                case SettingType.Choice: BuildChoice(row, def); break;
                case SettingType.KeyBind: BuildKeyBind(row, def); break;
                case SettingType.Meter: BuildMeter(row, def); break;
            }

            return row.gameObject;
        }

        // ------------------------------------------------------------------ widgets

        private void BuildMeter(Transform row, SettingDef def)
        {
            MeterBar bar = MeterBar.Create(row, def);
            UiKit.Size(bar, 360f, 22f);
            UiKit.Size(UiKit.NewRect("Spacer", row), 100f, -1f); // lines the bar up with the sliders
        }

        /// <summary>Slider + mute button; while muted the name and value are dimmed and the button turns red.</summary>
        private void BuildMutableSlider(Transform row, TMP_Text label, SettingDef def)
        {
            label.textWrappingMode = TextWrappingModes.NoWrap; // long player names end with "..."
            CanvasGroup slider = BuildSlider(row, def, 300f).gameObject.AddComponent<CanvasGroup>();
            Button mute = UiKit.MakeButton(row, "Mute", _style.boldFont, 24f, UiKit.ButtonColor, null, out TMP_Text text);
            UiKit.Size(mute, 130f, 48f);

            void Show()
            {
                bool muted = def.IsMuted();
                text.text = muted ? "Muted" : "Mute";
                UiKit.Tint(mute, muted ? UiKit.Danger : UiKit.ButtonColor);
                label.color = muted ? UiKit.Muted : UiKit.TextColor;
                slider.alpha = muted ? 0.35f : 1f;
            }

            mute.onClick.AddListener(() => { def.SetMuted(!def.IsMuted()); Show(); });
            Show();
        }

        private Slider BuildSlider(Transform row, SettingDef def, float width = 360f)
        {
            Slider slider = UiKit.MakeSlider(row, def.Min, def.Max);
            UiKit.Size(slider, width, 36f);
            TMP_Text value = UiKit.Label(row, "", _style.mediumFont, 26f, UiKit.Muted, TextAlignmentOptions.MidlineRight);
            UiKit.Size(value, 100f, -1f);

            void Show(float v)
            {
                if (slider == null) return; // its row was replaced

                slider.SetValueWithoutNotify(v);
                value.text = def.Format != null ? def.Format(v) : v.ToString("0.##");
            }

            Show(SettingsService.Get(def.Id));
            _valueRefreshers.Add(() => Show(SettingsService.Get(def.Id)));
            slider.onValueChanged.AddListener(v =>
            {
                Change(def, v);
                Show(SettingsService.Get(def.Id));
            });
            return slider;
        }

        private void BuildToggle(Transform row, SettingDef def)
        {
            Toggle toggle = UiKit.MakeToggle(row);
            UiKit.Size(toggle, 44f, 44f);
            toggle.SetIsOnWithoutNotify(SettingsService.Get(def.Id) >= 0.5f);
            toggle.onValueChanged.AddListener(on => Change(def, on ? 1f : 0f));
            _valueRefreshers.Add(() =>
            {
                if (toggle != null) toggle.SetIsOnWithoutNotify(SettingsService.Get(def.Id) >= 0.5f);
            });
        }

        private void BuildChoice(Transform row, SettingDef def)
        {
            string[] options = def.GetOptions() ?? new string[0];
            Button left = UiKit.MakeButton(row, "<", _style.boldFont, 28f, UiKit.ButtonColor, null, out _);
            TMP_Text value = UiKit.Label(row, "", _style.mediumFont, 26f, UiKit.TextColor, TextAlignmentOptions.Center);
            Button right = UiKit.MakeButton(row, ">", _style.boldFont, 28f, UiKit.ButtonColor, null, out _);
            UiKit.Size(left, 48f, 48f);
            UiKit.Size(value, 360f, 48f);
            value.textWrappingMode = TextWrappingModes.NoWrap; // long device names shrink, then end with "..."
            value.enableAutoSizing = true;
            value.fontSizeMin = 18f;
            value.fontSizeMax = 26f;
            UiKit.Size(right, 48f, 48f);

            void Show()
            {
                if (value == null) return; // its row was replaced

                value.text = options.Length == 0 ? "-" : options[Mathf.Clamp(Mathf.RoundToInt(SettingsService.Get(def.Id)), 0, options.Length - 1)];
            }

            void Step(int dir)
            {
                if (options.Length == 0) return;

                int count = def.LastOptionIsStatus ? options.Length - 1 : options.Length;
                int current = Mathf.RoundToInt(SettingsService.Get(def.Id));
                // From the status option: right starts at the first, left at the last real one.
                if (current >= count) current = dir > 0 ? -1 : count;
                int index = (current + dir + count) % count;
                Change(def, index);
                Show();
            }

            left.onClick.AddListener(() => Step(-1));
            right.onClick.AddListener(() => Step(1));
            Show();
            _valueRefreshers.Add(Show);
        }

        private void BuildKeyBind(Transform row, SettingDef def)
        {
            InputReader reader = InputReader.Instance;
            TMP_Text warning = UiKit.Label(row, "", _style.mediumFont, 20f, UiKit.Warning, TextAlignmentOptions.MidlineRight);
            UiKit.Size(warning, 260f, -1f);
            Button key = UiKit.MakeButton(row, "", _style.boldFont, 24f, UiKit.ButtonColor, null, out TMP_Text keyLabel);
            UiKit.Size(key, 220f, 48f);
            Button reset = UiKit.MakeButton(row, "Reset", _style.mediumFont, 22f, UiKit.ButtonColor, null, out _);
            UiKit.Size(reset, 90f, 48f);

            void Refresh()
            {
                if (keyLabel == null) return; // its row was replaced

                keyLabel.text = reader != null ? reader.GetBindingDisplayName(def.ActionName, def.BindingIndex) : "Unassigned";
                string other = FindConflict(def);
                warning.text = other != null ? "Also used by " + other : "";
            }

            void RefreshAll() { foreach (Action refresh in _keyRefreshers.ToList()) refresh(); }

            key.onClick.AddListener(() =>
            {
                if (_rebinding || reader == null) return;

                _rebinding = true;
                keyLabel.text = "Press a key...";
                void Done() { _rebinding = false; RefreshAll(); }
                if (!reader.StartInteractiveRebind(def.ActionName, def.BindingIndex, _ => Done(), Done)) Done();
            });
            reset.onClick.AddListener(() =>
            {
                if (_rebinding) return;

                SettingsService.Reset(def.Id);
                SettingsService.Save();
                RefreshAll();
            });

            _keyRefreshers.Add(Refresh);
            Refresh();
        }

        /// <summary>Label of another Controls key row bound to the same control path, or null.</summary>
        private static string FindConflict(SettingDef def)
        {
            InputReader reader = InputReader.Instance;
            if (reader == null) return null;

            string path = reader.GetBindingEffectivePath(def.ActionName, def.BindingIndex);
            if (string.IsNullOrEmpty(path)) return null;

            foreach (SettingDef other in SettingsService.InCategory(def.Category))
            {
                if (other == def || other.Type != SettingType.KeyBind) continue;
                if (reader.GetBindingEffectivePath(other.ActionName, other.BindingIndex) == path) return other.Label;
            }

            return null;
        }

        // ------------------------------------------------------------------ changing values

        /// <summary>Sets a value live; NeedsConfirm settings open a keep/revert countdown that restores <c>previous</c> on No / timeout.</summary>
        private void Change(SettingDef def, float value)
        {
            float previous = SettingsService.Get(def.Id);
            SettingsService.Set(def.Id, value, false);
            if (!def.NeedsConfirm || Mathf.Approximately(previous, SettingsService.Get(def.Id))) return;

            _confirm.Show("Keep these settings?", "Keep", "Revert", () => SettingsService.Save(), () =>
            {
                SettingsService.Set(def.Id, previous, false);
                if (IsOpen) Rebuild(); // rows show the restored value
            }, ConfirmSeconds);
        }
    }
}
