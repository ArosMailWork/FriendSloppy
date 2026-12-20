using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using System;
using System.Reflection;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// Namespace cho Unity 6 Toolbar
#if UNITY_6000_3_OR_NEWER
using UnityEditor.Toolbars;
#endif

namespace SpellTech.SceneSwitcherV2
{
#if UNITY_6000_3_OR_NEWER

    // =========================================================
    // UNITY 6 IMPLEMENTATION
    // =========================================================

    public static class ToolbarSceneDropdown
    {

        [MainToolbarElement("SpellTech.SceneSwitcher/SceneDropdown", defaultDockPosition = MainToolbarDockPosition.Right)]
        public static MainToolbarElement CreateSceneDropdown()
        {
            var icon = EditorGUIUtility.IconContent("d_SceneAsset Icon").image as Texture2D;
            var content = new MainToolbarContent("Scenes", icon, "Quick Scene Switcher");
            return new MainToolbarDropdown(content, ShowSceneDropdown);
        }

        [MainToolbarElement("SpellTech.SceneSwitcher/ComboDropdown", defaultDockPosition = MainToolbarDockPosition.Right)]
        public static MainToolbarElement CreateComboDropdown()
        {
            var icon = EditorGUIUtility.IconContent("d_PreMatCube").image as Texture2D; // Icon hộp
            var content = new MainToolbarContent("Combos", icon, "Switch Scene Combos");
            return new MainToolbarDropdown(content, ShowComboDropdown);
        }
        [MainToolbarElement("SpellTech.SceneSwitcher/ComboManagerBtn", defaultDockPosition = MainToolbarDockPosition.Right)]
        public static MainToolbarElement CreateComboManagerBtn()
        {
             var icon = EditorGUIUtility.IconContent("d_Toolbar Plus").image as Texture2D;
             var content = new MainToolbarContent("", icon, "Manage Combos");
             return new MainToolbarButton(content, () => SceneSwitcherComboWindow.ShowWindow());
        }

        private static void ShowSceneDropdown(Rect rect)
        {
            UnityEditor.PopupWindow.Show(rect, new SceneSwitcherQuickPanelPopupContent());
        }

        private static void ShowComboDropdown(Rect rect)
        {
            UnityEditor.PopupWindow.Show(rect, new SceneComboPopupContent());
        }
    }

#else

    // =========================================================
    // LEGACY IMPLEMENTATION (Unity 2021 / 2022)
    // =========================================================

    [InitializeOnLoad]
    public static class ToolbarSceneDropdown
    {
        private static readonly Type _toolbarType = typeof(Editor).Assembly.GetType("UnityEditor.Toolbar");
        private static VisualElement sceneDropdownContainer;

        static ToolbarSceneDropdown()
        {
            EditorApplication.delayCall += InjectButton;
        }

        private static void InjectButton()
        {
            if (!SceneSwitcherSettings.IsToolbarShortcutEnabled) return;

            var toolbars = Resources.FindObjectsOfTypeAll(_toolbarType);
            if (toolbars.Length == 0) return;

            var toolbarRoot = (VisualElement)_toolbarType
                .GetField("m_Root", BindingFlags.NonPublic | BindingFlags.Instance)
                .GetValue(toolbars[0]);

            if (toolbarRoot == null) return;
            
            var playModeZone = toolbarRoot.Q(name: "ToolbarZonePlayMode");
            if (playModeZone == null) return;

            // Tránh inject trùng lặp
            if (toolbarRoot.Q("scene-switcher-toolbar-button-container") != null) return;

            string scriptFolder = GetScriptFolder();
            if (string.IsNullOrEmpty(scriptFolder)) return;

            // Load UXML
            string uxmlPath = Path.Combine(scriptFolder, "ToolbarButton.uxml");
            var visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(uxmlPath);
            if (visualTree == null) return;

            var buttonRoot = visualTree.CloneTree();
            sceneDropdownContainer = buttonRoot.Q<VisualElement>("scene-switcher-toolbar-button-container");
            if (sceneDropdownContainer != null)
            {
                sceneDropdownContainer.style.marginTop = 3f; 
            }
            
            
            var sceneLabelBtn = buttonRoot.Q<Label>("scene-switcher-toolbar-button");
            var comboLabelBtn = buttonRoot.Q<Label>("combo-switcher-toolbar-button"); 
            

            // Load USS
            string ussPath = Path.Combine(scriptFolder, "ToolbarButton.uss");
            var styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(ussPath);
            if (styleSheet != null) sceneDropdownContainer.styleSheets.Add(styleSheet);

            
            if (sceneLabelBtn != null)
            {   
                sceneLabelBtn.RegisterCallback<ClickEvent>(evt => 
                {   

                    ShowPopup(sceneLabelBtn, new SceneSwitcherQuickPanelPopupContent());

                });
            }

            if (comboLabelBtn != null)
                comboLabelBtn.RegisterCallback<ClickEvent>(evt => ShowPopup(comboLabelBtn, new SceneComboPopupContent()));



            playModeZone.parent.Insert(playModeZone.parent.IndexOf(playModeZone) + 1, sceneDropdownContainer);
        }

        private static string GetScriptFolder()
        {
            var guids = AssetDatabase.FindAssets("t:script ToolbarSceneDropdown");
            if (guids.Length > 0)
                return Path.GetDirectoryName(AssetDatabase.GUIDToAssetPath(guids[0]));
            return null;
        }

        private static void ShowPopup(VisualElement button, PopupWindowContent content)
        {
            var screenRect = GUIUtility.GUIToScreenRect(button.worldBound);
            UnityEditor.PopupWindow.Show(screenRect, content);
        }
    }

#endif

    // =========================================================
    // POPUP CONTENT (UI TOOLKIT) - used by both Unity 6 + legacy
    // =========================================================

    internal static class SceneSwitcherUiAssetsV2
    {
        private static string ResolveFolder()
        {
            string folder = SceneSwitcherToolWindowV2.scriptFolder;
            if (!string.IsNullOrEmpty(folder)) return folder;

            var guids = AssetDatabase.FindAssets("t:script SceneSwitcherToolV2");
            return guids != null && guids.Length > 0
                ? Path.GetDirectoryName(AssetDatabase.GUIDToAssetPath(guids[0]))
                : null;
        }

        public static bool TryLoad(out VisualTreeAsset uxml, out StyleSheet uss)
        {
            uxml = null;
            uss = null;

            string folder = ResolveFolder();
            if (string.IsNullOrEmpty(folder))
                return false;

            uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Path.Combine(folder, "SceneSwitcherToolV2.uxml"));
            uss = AssetDatabase.LoadAssetAtPath<StyleSheet>(Path.Combine(folder, "SceneSwitcherToolV2.uss"));
            return uxml != null && uss != null;
        }

        public static StyleSheet LoadStyleSheet()
        {
            return TryLoad(out _, out var uss) ? uss : null;
        }
    }

    internal sealed class SceneSwitcherQuickPanelPopupContent : PopupWindowContent
    {
        private static readonly Vector2 PopupSize = new Vector2(350f, 500f);

        public override Vector2 GetWindowSize() => PopupSize;

        // Required by PopupWindowContent
        public override void OnGUI(Rect rect) { }

        public override void OnOpen()
        {
            new SceneSwitcherQuickPanel(
                editorWindow.rootVisualElement,
                pinned: false,
                close: editorWindow.Close,
                togglePin: () =>
                {
                    SceneSwitcherPinnedPanelWindow.Open(editorWindow.position);
                    editorWindow.Close();
                });
        }
    }

    /// <summary>
    /// Scene list panel shown from the toolbar. Hosted by the popup (closes on focus lost)
    /// or by SceneSwitcherPinnedPanelWindow (stays open, accepts drag &amp; drop from other windows).
    /// </summary>
    internal sealed class SceneSwitcherQuickPanel
    {
        private const string DragHoverClassName = "drag-hover-active";

        private bool _pinned;
        private VisualElement _root;
        private Image _pinIcon;
        private readonly Action _close;
        private readonly Action _togglePin;

        private VisualElement _panelRoot;

        private ListView _sceneListView;
        private DropdownField _modeDropdown;
        private DropdownField _tagFilterDropdown;
        private TextField _searchField;
        private Button _addTagButton;
        private Button _pinButton;
        private VisualElement _listContainer;
        private VisualElement _emptyListHint;

        // Cache for checking bookmark status efficiently
        private HashSet<string> _bookmarkedGuids = new HashSet<string>();

        public SceneSwitcherQuickPanel(VisualElement root, bool pinned, Action close, Action togglePin)
        {
            _root = root;
            _pinned = pinned;
            _close = close;
            _togglePin = togglePin;
            Build(root);
        }

        private void Build(VisualElement root)
        {
            root.Clear();

            root.style.paddingLeft = 4;
            root.style.paddingRight = 4;
            root.style.paddingTop = 4;
            root.style.paddingBottom = 4;

            if (!SceneSwitcherUiAssetsV2.TryLoad(out var uxml, out var uss))
            {
                root.Add(new Label("Scene Switcher V2: UI assets not found (SceneSwitcherToolV2.uxml/.uss)."));
                return;
            }

            root.styleSheets.Add(uss);

            // Layout: Panel (flex-grow) + Footer (fixed)
            var container = new VisualElement();
            container.style.flexDirection = FlexDirection.Column;
            container.style.flexGrow = 1;
            container.style.width = Length.Percent(100);
            container.style.height = Length.Percent(100);
            root.Add(container);

            // Clone full UXML then extract only left panel
            var tmp = new VisualElement();
            uxml.CloneTree(tmp);

            _panelRoot = tmp.Query<VisualElement>(className: "left-panel-v2").First();
            if (_panelRoot == null)
            {
                container.Add(new Label("Scene Switcher V2: left-panel-v2 not found in UXML."));
                return;
            }

            _panelRoot.style.flexGrow = 1;
            _panelRoot.style.width = Length.Percent(100);
            _panelRoot.style.height = Length.Percent(100);
            container.Add(_panelRoot);

            // Footer buttons
            container.Add(BuildFooter());

            BindUI();
            SetupHeader();
            SetupListView();
            RegisterCallbacks();
            RefreshList();
        }

        private VisualElement BuildFooter()
        {
            var footer = new VisualElement();
            footer.AddToClassList("footer-v2");

            var addBookmarkBtn = new Button(() =>
            {
                SceneSwitcherToolWindowV2.AddCurrentSceneToBookmarksStatic();
                RefreshList();
            })
            { text = "+ Bookmark Current" };

            var openWindowBtn = new Button(() =>
            {
                SceneSwitcherToolWindowV2.ShowWindow();
                _close();
            })
            { text = "Open Window" };

            addBookmarkBtn.style.marginRight = 6;

            footer.Add(addBookmarkBtn);
            footer.Add(openWindowBtn);

            return footer;
        }

        private void BindUI()
        {
            _sceneListView = _panelRoot.Q<ListView>("scene-list-v2");
            _modeDropdown = _panelRoot.Q<DropdownField>("mode-dropdown-v2");
            _tagFilterDropdown = _panelRoot.Q<DropdownField>("tag-filter-dropdown-v2");
            _searchField = _panelRoot.Q<TextField>("search-field-v2");
            _addTagButton = _panelRoot.Q<Button>("add-tag-global-btn");
            _pinButton = _panelRoot.Q<Button>("pin-panel-btn");
            _listContainer = _panelRoot.Q<VisualElement>("list-container-v2");
            _emptyListHint = _panelRoot.Q<VisualElement>("drag-hint");
        }

        private void SetupHeader()
        {
            if (_modeDropdown != null)
            {
                _modeDropdown.choices = new List<string> { "Bookmarks", "Scenes In Projects", "Scenes In Build" };
                _modeDropdown.index = 0;
            }

            if (_tagFilterDropdown != null)
            {
                _tagFilterDropdown.choices = BuildTagFilterChoices();
                _tagFilterDropdown.index = 0;
            }

            var searchIcon = _panelRoot.Q<Image>("search-icon-v2");
            if (searchIcon != null)
                searchIcon.image = EditorGUIUtility.IconContent("d_Search Icon").image;

            if (_pinButton != null)
            {
                _pinIcon = new Image();
                _pinIcon.AddToClassList("header-icon-image-v2");
                _pinButton.Add(_pinIcon);
            }
            SetPinned(_pinned);
        }

        // Updates the pin visuals: frame around the panel, button highlight, lock icon.
        public void SetPinned(bool pinned)
        {
            _pinned = pinned;
            _root.EnableInClassList("pinned-frame-v2", pinned);
            if (_pinButton == null) return;

            // Built-in pin icons (used by Unity's Scene Template window)
            _pinIcon.image = EditorGUIUtility.Load(pinned ? "Icons/SceneTemplate/pinned.png" : "Icons/SceneTemplate/pin.png") as Texture2D;
            _pinButton.EnableInClassList("pin-active-v2", pinned);
            _pinButton.tooltip = pinned ? "Unpin panel" : "Pin panel (keep it open)";
        }

        private void SetupListView()
        {
            if (_sceneListView == null) return;

            _sceneListView.fixedItemHeight = 32;
            _sceneListView.selectionType = SelectionType.Single;

            _sceneListView.makeItem = () =>
            {
                var item = new VisualElement();
                item.AddToClassList("scene-item-v2");
                item.pickingMode = PickingMode.Position;

                // --- LEFT: Icon + Name ---
                var left = new VisualElement { name = "item-left" };
                var icon = new Image { name = "item-icon" };
                var label = new Label { name = "item-name" };
                label.AddToClassList("scene-name-v2");

                left.Add(icon);
                left.Add(label);

                // --- RIGHT: Icons + Dropdown ---
                var right = new VisualElement { name = "item-right" };
                right.AddToClassList("item-right-container"); // Added CSS class for flex layout

                // Status Icons
                var bookmarkIcon = new Image { name = "status-bookmark" };
                bookmarkIcon.AddToClassList("status-icon-v2");
                bookmarkIcon.tooltip = "Bookmarked";

                var buildIcon = new Image { name = "status-build" };
                buildIcon.AddToClassList("status-icon-v2");
                buildIcon.tooltip = "In Build Settings";

                var popup = new PopupField<string>(
                    SceneSwitcherTagManagerV2.GetGlobalTags(),
                    SceneSwitcherTagManagerV2.Untagged)
                { name = "item-tag-popup" };

                right.Add(bookmarkIcon);
                right.Add(buildIcon);
                right.Add(popup);

                item.Add(left);
                item.Add(right);
                return item;
            };

            _sceneListView.bindItem = (el, i) =>
            {
                if (_sceneListView.itemsSource == null || i < 0 || i >= _sceneListView.itemsSource.Count)
                    return;

                var scene = _sceneListView.itemsSource[i] as SceneAsset;
                if (!scene) return;

                var path = AssetDatabase.GetAssetPath(scene);
                var guid = AssetDatabase.AssetPathToGUID(path);

                // 1. Scene Icon
                el.Q<Image>("item-icon").image = EditorGUIUtility.IconContent("d_SceneAsset Icon").image;

                // 2. Tag Data & Color
                string currentTag = SceneSwitcherTagManagerV2.GetSceneTag(guid);
                Color tagColor = SceneSwitcherTagManagerV2.GetTagColor(currentTag);

                // 3. Label Text & Color
                var nameLabel = el.Q<Label>("item-name");
                nameLabel.text = Path.GetFileNameWithoutExtension(path);
                nameLabel.style.color = tagColor; // Apply Tag Color

                // 4. Status Icons Logic
                var bookmarkIcon = el.Q<Image>("status-bookmark");
                var buildIcon = el.Q<Image>("status-build");

                bool isBookmarked = _bookmarkedGuids.Contains(guid);
                bool isInBuild = IsSceneInBuild(path);

                bookmarkIcon.image = EditorGUIUtility.IconContent("d_Favorite").image;
                buildIcon.image = EditorGUIUtility.IconContent("BuildSettings.SelectedIcon").image;

                bookmarkIcon.style.display = isBookmarked ? DisplayStyle.Flex : DisplayStyle.None;
                buildIcon.style.display = isInBuild ? DisplayStyle.Flex : DisplayStyle.None;

                // Optional: tint icons
                bookmarkIcon.style.unityBackgroundImageTintColor = new Color(1f, 0.8f, 0.2f);
                buildIcon.style.unityBackgroundImageTintColor = new Color(0.4f, 0.8f, 0.4f);

                // 5. Popup Logic
                var popup = el.Q<PopupField<string>>("item-tag-popup");
                popup.choices = SceneSwitcherTagManagerV2.GetGlobalTags();
                popup.SetValueWithoutNotify(currentTag);

                popup.userData = guid;
                const string HookClass = "ssv2-tag-popup-hooked";
                if (!popup.ClassListContains(HookClass))
                {
                    popup.AddToClassList(HookClass);
                    popup.RegisterValueChangedCallback(evt =>
                    {
                        if (evt.target is PopupField<string> pf && pf.userData is string g)
                        {
                            SceneSwitcherTagManagerV2.SetSceneTag(g, evt.newValue);
                            RefreshList();
                        }
                    });
                }
            };

            _sceneListView.RegisterCallback<MouseDownEvent>(evt =>
            {
                if (evt.clickCount == 2 && evt.button == 0)
                    LoadSelected(OpenSceneMode.Single);
            });
        }

        private void RegisterCallbacks()
        {
            _searchField?.RegisterValueChangedCallback(_ => RefreshList());
            _modeDropdown?.RegisterValueChangedCallback(_ => RefreshList());
            _tagFilterDropdown?.RegisterValueChangedCallback(_ => RefreshList());

            if (_addTagButton != null)
            {
                _addTagButton.clicked += () =>
                {
                    SceneSwitcherTagManagerWindowV2.Show(() =>
                    {
                        RefreshTagUI();
                        RefreshList();
                    });
                };
            }

            if (_pinButton != null)
                _pinButton.clicked += () => _togglePin();

            if (_listContainer != null)
            {
                _listContainer.RegisterCallback<DragUpdatedEvent>(OnDragUpdated);
                _listContainer.RegisterCallback<DragPerformEvent>(OnDragPerform);
                _listContainer.RegisterCallback<DragLeaveEvent>(_ => _listContainer.RemoveFromClassList(DragHoverClassName));
            }
        }

        // Drop scene assets onto the list to bookmark them (Bookmarks source only).
        private void OnDragUpdated(DragUpdatedEvent evt)
        {
            bool canDrop = IsBookmarksMode() && SceneSwitcherToolWindowV2.GetDraggedScenes().Count > 0;
            DragAndDrop.visualMode = canDrop ? DragAndDropVisualMode.Copy : DragAndDropVisualMode.Rejected;
            _listContainer.EnableInClassList(DragHoverClassName, canDrop);
        }

        private void OnDragPerform(DragPerformEvent evt)
        {
            _listContainer.RemoveFromClassList(DragHoverClassName);
            if (!IsBookmarksMode()) return;

            var scenes = SceneSwitcherToolWindowV2.GetDraggedScenes();
            if (scenes.Count == 0) return;

            DragAndDrop.AcceptDrag();

            // Same as the main window: dropped scenes get the current filter tag so they stay visible.
            string tag = _tagFilterDropdown != null ? _tagFilterDropdown.value : "All Tags";
            foreach (var s in scenes)
            {
                SceneSwitcherToolWindowV2.AddSceneToBookmarksStatic(s);
                if (!string.IsNullOrEmpty(tag) && tag != "All Tags")
                    SceneSwitcherTagManagerV2.SetSceneTag(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(s)), tag);
            }

            RefreshList();
        }

        private bool IsBookmarksMode() => _modeDropdown == null || _modeDropdown.index == 0;

        private void RefreshList()
        {
            if (_sceneListView == null) return;

            // Reload Bookmarks Cache
            _bookmarkedGuids.Clear();
            var bookmarks = SceneSwitcherToolWindowV2.LoadBookmarkedScenesFromPrefs();
            foreach (var b in bookmarks)
            {
                if (b != null)
                {
                    string g = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(b));
                    if (!string.IsNullOrEmpty(g)) _bookmarkedGuids.Add(g);
                }
            }

            string q = _searchField?.value?.ToLowerInvariant() ?? "";
            string tag = _tagFilterDropdown != null ? _tagFilterDropdown.value : "All Tags";

            List<SceneAsset> source = GetSourceByMode();

            _sceneListView.itemsSource = source
                .Where(s =>
                {
                    if (!s) return false;

                    string name = s.name.ToLowerInvariant();
                    string t = SceneSwitcherTagManagerV2.GetSceneTag(
                        AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(s)));

                    return (string.IsNullOrEmpty(q) || name.Contains(q)) &&
                           (tag == "All Tags" || t == tag);
                })
                .ToList();

            if (_emptyListHint != null)
                _emptyListHint.style.display = _sceneListView.itemsSource.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;

            _sceneListView.Rebuild();
        }

        private List<SceneAsset> GetSourceByMode()
        {
            int mode = _modeDropdown != null ? _modeDropdown.index : 0;

            if (mode == 0)
                return SceneSwitcherToolWindowV2.LoadBookmarkedScenesFromPrefs();

            if (mode == 1)
            {
                return AssetDatabase.FindAssets("t:Scene")
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Select(AssetDatabase.LoadAssetAtPath<SceneAsset>)
                    .Where(s => s != null)
                    .ToList();
            }

            return EditorBuildSettings.scenes
                .Where(s => s != null && s.enabled && !string.IsNullOrEmpty(s.path))
                .Select(s => AssetDatabase.LoadAssetAtPath<SceneAsset>(s.path))
                .Where(s => s != null)
                .ToList();
        }

        private void LoadSelected(OpenSceneMode mode)
        {
            if (_sceneListView.selectedItem is not SceneAsset s || s == null) return;

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(AssetDatabase.GetAssetPath(s), mode);
                if (!_pinned) _close();
            }
        }

        private static bool IsSceneInBuild(string scenePath)
        {
            if (string.IsNullOrEmpty(scenePath)) return false;

            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s != null && s.path == scenePath)
                    return true;
            }
            return false;
        }

        private List<string> BuildTagFilterChoices()
        {
            var list = new List<string> { "All Tags" };
            list.AddRange(SceneSwitcherTagManagerV2.GetGlobalTags());
            return list;
        }

        private void RefreshTagUI()
        {
            if (_tagFilterDropdown != null)
            {
                _tagFilterDropdown.choices = BuildTagFilterChoices();
                _tagFilterDropdown.index = 0;
            }

            _sceneListView?.Query<PopupField<string>>("item-tag-popup")
                .ForEach(p => p.choices = SceneSwitcherTagManagerV2.GetGlobalTags());
        }
    }

    internal sealed class SceneComboPopupContent : PopupWindowContent
    {
        private const float Width = 350f;
        private const float CardHeight = 52f;

        public override Vector2 GetWindowSize()
        {
            int count = SceneSwitcherComboManager.LoadCombos().Count;
            // Title + footer + paddings take ~90px; the list area is at least 90px so the empty hint fits.
            float listHeight = Mathf.Max(count * CardHeight + 8f, 90f);
            return new Vector2(Width, Mathf.Clamp(90f + listHeight, 180f, 450f));
        }

        public override void OnGUI(Rect rect) { }

        public override void OnOpen()
        {
            var root = editorWindow.rootVisualElement;
            root.style.paddingLeft = 4;
            root.style.paddingRight = 4;
            root.style.paddingTop = 4;
            root.style.paddingBottom = 4;

            var uss = SceneSwitcherUiAssetsV2.LoadStyleSheet();
            if (uss != null) root.styleSheets.Add(uss);

            var panel = new VisualElement();
            panel.AddToClassList("box-v2");
            panel.style.flexGrow = 1;
            root.Add(panel);

            var title = new Label("QUICK COMBOS");
            title.AddToClassList("section-title-v2");
            title.AddToClassList("combo-title-v2");
            panel.Add(title);

            var listWrapper = new VisualElement();
            listWrapper.AddToClassList("list-wrapper-v2");
            panel.Add(listWrapper);

            var combos = SceneSwitcherComboManager.LoadCombos();
            if (combos == null || combos.Count == 0)
            {
                var hint = new VisualElement();
                hint.AddToClassList("hint-v2");
                hint.Add(new Label("No combos yet") { style = { color = Color.gray } });
                listWrapper.Add(hint);
            }
            else
            {
                var scroll = new ScrollView();
                scroll.AddToClassList("combo-list-v2");
                listWrapper.Add(scroll);

                foreach (var combo in combos)
                    scroll.Add(CreateComboCard(combo));
            }

            var footer = new VisualElement();
            footer.AddToClassList("footer-v2");
            footer.Add(new Button(() => { SceneSwitcherComboWindow.ShowWindow(); editorWindow.Close(); }) { text = "Open Window" });
            root.Add(footer);
        }

        private VisualElement CreateComboCard(SceneCombo combo)
        {
            var card = new VisualElement();
            card.AddToClassList("combo-card-v2");

            card.RegisterCallback<MouseDownEvent>(e => {
                SceneSwitcherComboManager.ExecuteCombo(combo);
                editorWindow.Close();
            });

            // Header: Icon + Name
            var header = new VisualElement();
            header.AddToClassList("combo-card-header-v2");
            var icon = new Image { image = EditorGUIUtility.IconContent("d_PreMatCube").image };
            icon.AddToClassList("icon-16");

            var title = new Label(combo.Name);
            title.AddToClassList("combo-card-name-v2");
            header.Add(icon);
            header.Add(title);
            card.Add(header);

            // Sub info: main scene name + number of additive scenes
            string mainName = string.IsNullOrEmpty(combo.MainSceneGuid) ? "None" : Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(combo.MainSceneGuid));
            int addCount = combo.AdditiveSceneGuids.Count;

            var infoLbl = new Label($"{mainName} + {addCount} others");
            infoLbl.AddToClassList("combo-card-info-v2");
            card.Add(infoLbl);

            return card;
        }
    }
}
