using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace SpellTech.SceneSwitcherV2
{
    public class SceneSwitcherTagManagerWindowV2 : EditorWindow
    {
        private ListView list;
        private TextField input;
        private ColorField colorInput; // New Color Field

        private Button addBtn;
        private Button renameBtn;
        private Button deleteBtn;
        private Button updateColorBtn; // New Button to update color of existing tag

        private System.Action onChanged;

        public static void Show(System.Action onChanged)
        {
            var w = GetWindow<SceneSwitcherTagManagerWindowV2>(true, "Tag Manager");
            w.minSize = new Vector2(340, 400);
            w.onChanged = onChanged;
            w.Refresh();
        }

        public void CreateGUI()
        {
            var root = rootVisualElement;
            root.style.paddingLeft = 10;
            root.style.paddingRight = 10;
            root.style.paddingTop = 10;
            root.style.paddingBottom = 10;

            var title = new Label("Global Tags & Colors");
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.marginBottom = 6;
            root.Add(title);

            list = new ListView
            {
                selectionType = SelectionType.Single,
                fixedItemHeight = 24
            };
            list.style.flexGrow = 1;
            list.style.borderBottomWidth = 1;
            list.style.borderBottomColor = new Color(0.2f,0.2f,0.2f,1);
            list.style.marginBottom = 10;

            list.makeItem = () =>
            {
                var row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row;
                row.style.alignItems = Align.Center;

                var colorBox = new VisualElement { name = "tag-color-box" };
                colorBox.style.width = 12;
                colorBox.style.height = 12;
                colorBox.style.marginRight = 8;

                var label = new Label { name = "tag-name" };
                label.style.flexGrow = 1;
                
                row.Add(colorBox);
                row.Add(label);

                return row;
            };

            list.bindItem = (el, i) =>
            {
                var tag = (string)list.itemsSource[i];
                el.Q<Label>("tag-name").text = tag;
                el.Q<VisualElement>("tag-color-box").style.backgroundColor = 
                    SceneSwitcherTagManagerV2.GetTagColor(tag);
            };

            list.selectionChanged += OnSelectionChanged;
            root.Add(list);

            // Inputs
            root.Add(new Label("Tag Name:"));
            input = new TextField();
            root.Add(input);

            root.Add(new Label("Tag Color:") { style = { marginTop = 5 }});
            colorInput = new ColorField();
            colorInput.value = Color.white;
            root.Add(colorInput);

            // Buttons
            var btnRow = new VisualElement();
            btnRow.style.flexDirection = FlexDirection.Row;
            btnRow.style.marginTop = 12;

            addBtn = new Button(AddTag) { text = "Add New" };
            renameBtn = new Button(RenameSelected) { text = "Rename" };
            updateColorBtn = new Button(UpdateColorOnly) { text = "Set Color" };
            
            addBtn.style.flexGrow = 1;
            renameBtn.style.flexGrow = 1;
            updateColorBtn.style.flexGrow = 1;

            btnRow.Add(addBtn);
            btnRow.Add(renameBtn);
            btnRow.Add(updateColorBtn);
            root.Add(btnRow);

            deleteBtn = new Button(DeleteSelected) { text = "Delete Selected Tag" };
            deleteBtn.style.marginTop = 5;
            deleteBtn.style.backgroundColor = new Color(0.4f, 0.1f, 0.1f, 1f); 
            root.Add(deleteBtn);

            Refresh();
        }

        private void OnSelectionChanged(System.Collections.IEnumerable selection)
        {
            if (list.selectedIndex >= 0)
            {
                string tag = (string)list.itemsSource[list.selectedIndex];
                input.value = tag;
                colorInput.value = SceneSwitcherTagManagerV2.GetTagColor(tag);
                UpdateButtons(true);
            }
            else
            {
                UpdateButtons(false);
            }
        }

        private void UpdateButtons(bool hasSelection)
        {
            renameBtn?.SetEnabled(hasSelection);
            deleteBtn?.SetEnabled(hasSelection);
            updateColorBtn?.SetEnabled(hasSelection);
        }

        private void Refresh()
        {
            if (list == null) return;

            var tags = SceneSwitcherTagManagerV2.GetGlobalTags();
            tags.Remove(SceneSwitcherTagManagerV2.Untagged);

            list.itemsSource = tags;
            list.Rebuild();
            UpdateButtons(list.selectedIndex >= 0);
        }

        private void AddTag()
        {
            var tag = input.value?.Trim();
            if (string.IsNullOrEmpty(tag)) return;

            SceneSwitcherTagManagerV2.AddGlobalTag(tag, colorInput.value);
            input.value = "";
            colorInput.value = Color.white;

            onChanged?.Invoke();
            Refresh();
        }

        private void UpdateColorOnly()
        {
            if (list.selectedIndex < 0) return;
            var tag = (string)list.itemsSource[list.selectedIndex];
            
            SceneSwitcherTagManagerV2.SetTagColor(tag, colorInput.value);
            
            onChanged?.Invoke();
            list.Rebuild(); // Refresh UI color box
        }

        private void RenameSelected()
        {
            if (list.selectedIndex < 0) return;

            var oldTag = (string)list.itemsSource[list.selectedIndex];
            var newTag = input.value?.Trim();
            if (string.IsNullOrEmpty(newTag)) return;

            // Rename handles color moving internally
            if (SceneSwitcherTagManagerV2.RenameGlobalTag(oldTag, newTag))
            {
                // Also ensure new color is applied if user changed it during rename
                SceneSwitcherTagManagerV2.SetTagColor(newTag, colorInput.value);
                
                input.value = "";
                onChanged?.Invoke();
                Refresh();
            }
        }

        private void DeleteSelected()
        {
            if (list.selectedIndex < 0) return;
            var tag = (string)list.itemsSource[list.selectedIndex];

            if (!EditorUtility.DisplayDialog(
                    "Delete Tag",
                    $"Delete tag '{tag}'?", "Delete", "Cancel"))
                return;

            if (SceneSwitcherTagManagerV2.RemoveGlobalTag(tag))
            {
                onChanged?.Invoke();
                Refresh();
            }
        }
    }
}