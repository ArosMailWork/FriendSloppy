using UnityEngine;
using UnityEditor;
using UnityEngine.UIElements;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEditor.SceneManagement;

namespace SpellTech.SceneSwitcherV2
{
    public class SceneSwitcherToolWindowV2 : EditorWindow
    {
        // ================= DATA =================
        private List<SceneAsset> bookmarkedScenes = new();

        private VisualElement root;
        private VisualElement mainContainer;
        private VisualElement listContainer;

        private ListView sceneListView;
        private DropdownField modeDropdown;
        private DropdownField tagFilterDropdown;
        private TextField searchField;

        private Button loadButton;
        private Button additiveButton;
        private Button pingButton;
        private Button addTagButton;

        private Button addToBuildButton;
        private Button bookmarkSelectedButton;
        private Button addCurrentButton;
        private Button removeSelectedButton;
        private Button clearAllButton;
        private Button settingButton;
        private Button creditButton;
        private Button pluginsButton; 
        private VisualElement emptyListHint;


        public StyleSheet toolStyleSheet;
        private const string BookmarkedKey = "SSV2_Bookmarks";
        private const string DragHoverClassName = "drag-hover-active";

        // ================= STATIC HELPERS (Toolbar) =================
        /// <summary>
        /// Used by toolbar shortcuts without requiring an open window instance.
        /// </summary>
        public static List<SceneAsset> LoadBookmarkedScenesFromPrefs()
        {
            string raw = SceneSwitcherProjectData.GetString(BookmarkedKey, string.Empty);
            if (string.IsNullOrEmpty(raw)) return new List<SceneAsset>();

            return raw.Split(';')
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<SceneAsset>)
                .Where(s => s != null)
                .ToList();
        }

        /// <summary>
        /// Toolbar shortcut: add the currently active scene to bookmarks.
        /// </summary>
        public static void AddCurrentSceneToBookmarksStatic()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || string.IsNullOrEmpty(scene.path)) return;

            var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(scene.path);
            if (AddSceneToBookmarksStatic(sceneAsset) && EditorPrefs.GetBool("SSV2_Debug", false))
            {
                Debug.Log($"SSV2: Bookmarked active scene: {scene.path}");
            }
        }

        // Copies bookmarks from the old machine-wide EditorPrefs, keeping only scenes that exist in this project.
        internal static void MigrateLegacyBookmarks()
        {
            var guids = EditorPrefs.GetString(BookmarkedKey, string.Empty)
                .Split(';')
                .Where(SceneSwitcherProjectData.IsValidSceneGuid)
                .Distinct();
            SceneSwitcherProjectData.SetString(BookmarkedKey, string.Join(";", guids));
        }

        /// <summary>
        /// Adds a scene to bookmarks without an open window instance. Returns true if it was added.
        /// </summary>
        public static bool AddSceneToBookmarksStatic(SceneAsset sceneAsset)
        {
            if (sceneAsset == null) return false;

            var current = LoadBookmarkedScenesFromPrefs();
            string newGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(sceneAsset));
            if (string.IsNullOrEmpty(newGuid)) return false;

            bool already = current.Any(s =>
            {
                if (s == null) return false;
                string g = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(s));
                return !string.IsNullOrEmpty(g) && g == newGuid;
            });

            if (already) return false;

            current.Add(sceneAsset);

            var guids = current
                .Where(s => s != null)
                .Select(s => AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(s)))
                .Where(g => !string.IsNullOrEmpty(g))
                .Distinct();

            SceneSwitcherProjectData.SetString(BookmarkedKey, string.Join(";", guids));
            return true;
        }

        private const float MinWidthForHorizontalLayout = 520f;

        private bool isHorizontalLayout = true;

        internal static string scriptFolder;


        // ================= MENU =================
        [MenuItem("Tools/SpellTech/Scene Switcher V2")]
        public static void ShowWindow()
        {
            var wnd = GetWindow<SceneSwitcherToolWindowV2>("Scene Switcher V2");
            wnd.minSize = new Vector2(360, 320);
        }

        // ================= UNITY =================
        public void OnEnable()
        {
            LoadBookmarks();
        }

        public void CreateGUI()
        {
            root = rootVisualElement;
            ResolvePaths();

            var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                Path.Combine(scriptFolder, "SceneSwitcherToolV2.uxml"));
            toolStyleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(
                Path.Combine(scriptFolder, "SceneSwitcherToolV2.uss"));

            uxml.CloneTree(root);
            root.styleSheets.Add(toolStyleSheet);
            BindUI();

            // Pin only applies to the toolbar popup; keep its space so the dropdowns line up.
            var pinButton = root.Q<Button>("pin-panel-btn");
            if (pinButton != null) pinButton.style.visibility = Visibility.Hidden;

            SetupHeader();
            SetupListView();
            RegisterCallbacks();
            SetupIcons(root);
            SetupDragAndDrop();

            root.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            UpdateLayoutClasses();
            RefreshList();
        }

        // ================= PATH =================
        private void ResolvePaths()
        {
            var script = MonoScript.FromScriptableObject(this);
            scriptFolder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(script));
        }

        // ================= UI =================
#region UISETUP
        private void BindUI()
        {
            mainContainer = root.Q("main-container-v2");
            listContainer = root.Q("list-container-v2");

            sceneListView = root.Q<ListView>("scene-list-v2");
            modeDropdown = root.Q<DropdownField>("mode-dropdown-v2");
            tagFilterDropdown = root.Q<DropdownField>("tag-filter-dropdown-v2");
            searchField = root.Q<TextField>("search-field-v2");

            loadButton = root.Q<Button>("load-button-v2");
            additiveButton = root.Q<Button>("additive-button-v2");
            pingButton = root.Q<Button>("ping-button-v2");
            addToBuildButton = root.Q<Button>("add-to-build-button-v2");
            addTagButton = root.Q<Button>("add-tag-global-btn");
            addCurrentButton = root.Q<Button>("add-current-button-v2");
            removeSelectedButton = root.Q<Button>("remove-selected-button-v2");
            clearAllButton = root.Q<Button>("clear-all-button-v2");
            emptyListHint = root.Q<VisualElement>("drag-hint");
            settingButton = root.Q<Button>("settings-button-v2");
            creditButton = root.Q<Button>("credits-button-v2");
            bookmarkSelectedButton = root.Q<Button>("bookmark-selected-button-v2");

            pluginsButton = root.Q<Button>("plugins-button-v2");
        }

        private void SetupHeader()
        {
            modeDropdown.choices = new List<string> { "Bookmarks", "Scenes In Projects", "Scenes In Build" };
            modeDropdown.index = 0;

            tagFilterDropdown.choices = BuildTagFilter();
            tagFilterDropdown.index = 0;

            root.Q<Image>("search-icon-v2").image =
                EditorGUIUtility.IconContent("d_Search Icon").image;
        }

        // ================= LIST VIEW =================
        private void SetupListView()
        {
            sceneListView.fixedItemHeight = 32;
            sceneListView.selectionType = SelectionType.Single;

            sceneListView.makeItem = () =>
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
                right.AddToClassList("item-right-container");

                // Status Icons
                var bookmarkIcon = new Image { name = "status-bookmark" };
                bookmarkIcon.AddToClassList("status-icon-v2");
                bookmarkIcon.tooltip = "This scene is Bookmarked";
                
                var buildIcon = new Image { name = "status-build" };
                buildIcon.AddToClassList("status-icon-v2");
                buildIcon.tooltip = "This scene is in Build Settings";

                var popup = new PopupField<string>(
                    SceneSwitcherTagManagerV2.GetGlobalTags(),
                    SceneSwitcherTagManagerV2.Untagged
                )
                {
                    name = "item-tag-popup"
                };

                right.Add(bookmarkIcon);
                right.Add(buildIcon);
                right.Add(popup);

                item.Add(left);
                item.Add(right);

                return item;
            };

            sceneListView.bindItem = (el, i) =>
            {
                var scene = sceneListView.itemsSource[i] as SceneAsset;
                if (!scene) return;

                el.userData = scene;

                var path = AssetDatabase.GetAssetPath(scene);
                var guid = AssetDatabase.AssetPathToGUID(path);
                
                // 1. Scene Icon
                el.Q<Image>("item-icon").image = EditorGUIUtility.IconContent("d_SceneAsset Icon").image;

                // 2. Tag Data
                string currentTag = SceneSwitcherTagManagerV2.GetSceneTag(guid);
                Color tagColor = SceneSwitcherTagManagerV2.GetTagColor(currentTag);

                // 3. Label Text & Color
                var nameLabel = el.Q<Label>("item-name");
                nameLabel.text = Path.GetFileNameWithoutExtension(path);
                
                // Apply Tag Color to text
                nameLabel.style.color = tagColor; 

                // 4. Status Icons Logic
                var bookmarkIcon = el.Q<Image>("status-bookmark");
                var buildIcon = el.Q<Image>("status-build");

                bool isBookmarked = bookmarkedScenes.Contains(scene);
                bool isInBuild = IsSceneInBuild(path);

                // Set Icons
                bookmarkIcon.image = EditorGUIUtility.IconContent("d_Favorite").image;
                buildIcon.image = EditorGUIUtility.IconContent("BuildSettings.SelectedIcon").image;

                // Visibility / Opacity
                bookmarkIcon.style.display = isBookmarked ? DisplayStyle.Flex : DisplayStyle.None;
                // Alternatively use Opacity if you want fixed layout
                
                buildIcon.style.display = isInBuild ? DisplayStyle.Flex : DisplayStyle.None;
                
                // Colorize Icons slightly to match tag or standard colors? 
                // Let's keep them standard Unity colors (Gold/White) or tint them.
                bookmarkIcon.style.unityBackgroundImageTintColor = new Color(1f, 0.8f, 0.2f); // Goldish
                buildIcon.style.unityBackgroundImageTintColor = new Color(0.4f, 0.8f, 0.4f); // Greenish

                // 5. Popup Logic
                var popup = el.Q<PopupField<string>>("item-tag-popup");
                popup.choices = SceneSwitcherTagManagerV2.GetGlobalTags();
                popup.SetValueWithoutNotify(currentTag);

                popup.RegisterValueChangedCallback(evt =>
                {
                    SceneSwitcherTagManagerV2.SetSceneTag(guid, evt.newValue);
                    RefreshList(); // Refresh to update colors immediately
                });

                el.UnregisterCallback<MouseMoveEvent>(OnItemDragMove);
                el.RegisterCallback<MouseMoveEvent>(OnItemDragMove);    
            };

            sceneListView.selectionChanged += selection => { UpdateButtons(); };

            sceneListView.RegisterCallback<MouseDownEvent>(evt =>
            {
                if (evt.clickCount == 2 && evt.button == 0)
                    LoadSelected(OpenSceneMode.Single);
            });

            
        }

        // ================= CALLBACKS =================
        private void RegisterCallbacks()
        {
            searchField.RegisterValueChangedCallback(_ => RefreshList());
            modeDropdown.RegisterValueChangedCallback(_ => RefreshList());
            tagFilterDropdown.RegisterValueChangedCallback(_ => RefreshList());

            addTagButton.clicked += OnAddNewTag;
            loadButton.clicked += () => LoadSelected(OpenSceneMode.Single);
            additiveButton.clicked += () => LoadSelected(OpenSceneMode.Additive);

            settingButton.clicked += () =>
            {
                SettingsWindowV2.ShowWindow();
            };
            creditButton.clicked += () =>
            {
                CreditsWindowV2.ShowWindow();
            };

            pingButton.clicked += PingSelected;
            if (addToBuildButton != null)
                addToBuildButton.clicked += AddSelectedToBuildSettings;
            addCurrentButton.clicked += AddCurrentSceneToBookmarks;
            removeSelectedButton.clicked += RemoveSelectedFromBookmarks;
            clearAllButton.clicked += ClearAllBookmarks;
            bookmarkSelectedButton.clicked += () =>
            {
                if (sceneListView.selectedItem is SceneAsset s)
                {
                    AddSceneToBookmarks(s, assignCurrentFilterTag: true);
                }
            };

            if (pluginsButton != null)
            {
                pluginsButton.clicked += () =>
                {

                    GenericMenu menu = new GenericMenu();


                    menu.AddItem(new GUIContent("Scene Combos"), false, () => 
                    {
                        SceneSwitcherComboWindow.ShowWindow();
                    });

                    menu.ShowAsContext();
                };
            }

            listContainer.RegisterCallback<DragUpdatedEvent>(OnDragUpdate);
            listContainer.RegisterCallback<DragPerformEvent>(OnDragPerform);
            listContainer.RegisterCallback<DragLeaveEvent>(OnDragLeave);

            sceneListView.RegisterCallback<DragUpdatedEvent>(OnDragUpdate);
            sceneListView.RegisterCallback<DragPerformEvent>(OnDragPerform);
            sceneListView.RegisterCallback<DragLeaveEvent>(OnDragLeave);
        }

        private void SetupIcons(VisualElement root)
        {
            const float iconSize = 16f;

            SetIcon(root, "search-icon-v2", "d_Search Icon", iconSize);

            SetIcon(root, "load-icon-v2", "d_PlayButton", iconSize);
            SetIcon(root, "additive-icon-v2", "d_Toolbar Plus", iconSize);
            SetIcon(root, "ping-icon-v2", "d_FolderOpened Icon", iconSize);

            // Build Settings
            SetIcon(root, "add-to-build-icon-v2", "d_Scene", iconSize);

            SetIcon(root, "add-current-icon-v2", "d_Toolbar Plus More", iconSize);
            SetIcon(root, "remove-selected-icon-v2", "d_Toolbar Minus", iconSize);
            SetIcon(root, "remove-all-icon-v2", "d_TreeEditor.Trash", iconSize);

            SetIcon(root, "settings-icon-v2", "d_SettingsIcon", iconSize);
            SetIcon(root, "credits-icon-v2", "d_Help", iconSize);
            SetIcon(root, "bookmark-selected-icon-v2", "d_Favorite", iconSize);

            SetIcon(root, "plugins-icon-v2", "Cubemap Icon", iconSize); 
        }

#endregion
        // ================= LAYOUT =================
        #region LayoutManagement
        public void OnGeometryChanged(GeometryChangedEvent evt)
        {
            bool horizontal = evt.newRect.width > MinWidthForHorizontalLayout;
            if (horizontal != isHorizontalLayout)
            {
                isHorizontalLayout = horizontal;
                UpdateLayoutClasses();
            }
        }

        private void UpdateLayoutClasses()
        {
            mainContainer.EnableInClassList("wide-layout-v2", isHorizontalLayout);
            mainContainer.EnableInClassList("narrow-layout-v2", !isHorizontalLayout);
        }
        #endregion
        // ================= DATA =================
        private void RefreshList()
        {
            string q = searchField.value?.ToLower() ?? "";
            string tag = tagFilterDropdown.value;
            bool bookmarks = modeDropdown.index == 0;

            List<SceneAsset> source;
            if (modeDropdown.index == 0)
            {
                source = bookmarkedScenes;
            }
            else if (modeDropdown.index == 1)
            {
                source = AssetDatabase.FindAssets("t:Scene")
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Select(AssetDatabase.LoadAssetAtPath<SceneAsset>)
                    .Where(s => s != null)
                    .ToList();
            }
            else // Scenes In Build
            {
                source = EditorBuildSettings.scenes
                    .Where(s => s != null && s.enabled && !string.IsNullOrEmpty(s.path))
                    .Select(s => AssetDatabase.LoadAssetAtPath<SceneAsset>(s.path))
                    .Where(s => s != null)
                    .ToList();
            }

            sceneListView.itemsSource = source
                .Where(s =>
                {
                    string name = s.name.ToLower();
                    string t = SceneSwitcherTagManagerV2.GetSceneTag(
                        AssetDatabase.AssetPathToGUID(
                            AssetDatabase.GetAssetPath(s)));

                    return (string.IsNullOrEmpty(q) || name.Contains(q)) &&
                           (tag == "All Tags" || t == tag);
                })
                .ToList();


            emptyListHint.style.display = sceneListView.itemsSource.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            sceneListView.Rebuild();
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            bool hasSelection = sceneListView.selectedIndex >= 0;
            loadButton.SetEnabled(hasSelection);
            additiveButton.SetEnabled(hasSelection);
            pingButton.SetEnabled(hasSelection);

            bookmarkSelectedButton.SetEnabled(hasSelection && !bookmarkedScenes.Contains(sceneListView.selectedItem as SceneAsset));

            if (addToBuildButton != null)
            {
                bool canAddToBuild = false;
                if (hasSelection && sceneListView.selectedItem is SceneAsset s && s != null)
                {
                    string p = AssetDatabase.GetAssetPath(s);
                    canAddToBuild = !string.IsNullOrEmpty(p) && !IsSceneInBuild(p);
                }
                addToBuildButton.SetEnabled(canAddToBuild);
            }

            bool isBookmarksMode = modeDropdown.index == 0;
            bool isBuildMode = modeDropdown.index == 2;
            addCurrentButton.SetEnabled(isBookmarksMode);
            clearAllButton.SetEnabled(isBookmarksMode && bookmarkedScenes != null && bookmarkedScenes.Count > 0);

            removeSelectedButton.SetEnabled(isBookmarksMode || isBuildMode && hasSelection);
        }

        // ================= ACTIONS =================
        private void LoadSelected(OpenSceneMode mode)
        {
            if (sceneListView.selectedItem is SceneAsset s &&
                EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(
                    AssetDatabase.GetAssetPath(s), mode);
            }
        }

        private void PingSelected()
        {
            if (sceneListView.selectedItem is SceneAsset s)
                EditorGUIUtility.PingObject(s);
        }

        private void AddSelectedToBuildSettings()
        {


            if (sceneListView.selectedItem is not SceneAsset scene || scene == null)
                return;

            string path = AssetDatabase.GetAssetPath(scene);
            if (string.IsNullOrEmpty(path)) return;

            // Already in build -> do nothing
            if (IsSceneInBuild(path))
                return;

            var list = EditorBuildSettings.scenes.ToList();
            list.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();

            RefreshList();
        }

        // ================= BOOKMARK =================
#region BookmarkManagement
        private void LoadBookmarks()
        {
            bookmarkedScenes = SceneSwitcherProjectData.GetString(BookmarkedKey, "")
                .Split(';')
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<SceneAsset>)
                .Where(s => s != null)
                .ToList();
        }


        private void SaveBookmarks()
        {
            var guids = (bookmarkedScenes ?? new List<SceneAsset>())
                .Where(s => s != null)
                .Select(s => AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(s)))
                .Where(g => !string.IsNullOrEmpty(g))
                .Distinct();

            SceneSwitcherProjectData.SetString(BookmarkedKey, string.Join(";", guids));
        }

        private void AddSceneToBookmarks(SceneAsset scene, bool assignCurrentFilterTag)
        {
            if (scene == null) return;

            if (bookmarkedScenes == null)
                bookmarkedScenes = new List<SceneAsset>();

            if (!bookmarkedScenes.Contains(scene))
            {
                bookmarkedScenes.Add(scene);
                SaveBookmarks();
            }

            if (assignCurrentFilterTag)
            {
                var selectedTag = tagFilterDropdown.value;
                if (!string.IsNullOrEmpty(selectedTag) && selectedTag != "All Tags")
                {
                    var guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(scene));
                    SceneSwitcherTagManagerV2.SetSceneTag(guid, selectedTag);
                }
            }

            RefreshList();
        }

        private void AddCurrentSceneToBookmarks()
        {
            var activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(activeScene.path))
                return;

            var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(activeScene.path);
            AddSceneToBookmarks(sceneAsset, assignCurrentFilterTag: true);
        }

        private void RemoveSelectedFromBookmarks()
        {


            if (modeDropdown.index == 1) return;
            if (sceneListView.selectedItem is not SceneAsset scene) return;
            switch (modeDropdown.index)
            {
                case 0: // Bookmarks
                    bookmarkedScenes.Remove(scene);
                    break;
                case 2: // Build Scenes
                    {
                        string path = AssetDatabase.GetAssetPath(scene);
                        var list = EditorBuildSettings.scenes.ToList();
                        var toRemove = list.FirstOrDefault(s => s.path == path);
                        if (toRemove != null)
                        {
                            list.Remove(toRemove);
                            EditorBuildSettings.scenes = list.ToArray();
                        }

                    }
                    break;
            }

            SaveBookmarks();
            RefreshList();
        }

        private void ClearAllBookmarks()
        {
            if (modeDropdown.index != 0) return;

            bookmarkedScenes.Clear();
            SaveBookmarks();
            RefreshList();
        }
        #endregion
        // ================= DRAG & DROP =================

#region DragAndDrop
        private void SetupDragAndDrop()
        {
            tagFilterDropdown.RegisterCallback<DragUpdatedEvent>(evt =>
            {
                if (HasSceneInDrag() && tagFilterDropdown.value != "All Tags")
                    DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            });

            tagFilterDropdown.RegisterCallback<DragPerformEvent>(evt =>
            {
                if (tagFilterDropdown.value == "All Tags") return;

                var scenes = GetDraggedScenes();
                if (scenes.Count == 0) return;

                DragAndDrop.AcceptDrag();
                string tag = tagFilterDropdown.value;

                foreach (var s in scenes)
                {
                    var guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(s));
                    SceneSwitcherTagManagerV2.SetSceneTag(guid, tag);
                }

                RefreshList();
            });
        }

        private static bool HasSceneInDrag()
        {
            if (DragAndDrop.objectReferences != null)
            {
                foreach (var o in DragAndDrop.objectReferences)
                {
                    if (o is SceneAsset) return true;
                }
            }

            if (DragAndDrop.paths != null)
            {
                foreach (var p in DragAndDrop.paths)
                {
                    if (!string.IsNullOrEmpty(p) && p.EndsWith(".unity"))
                        return true;
                }
            }

            return false;
        }

        internal static List<SceneAsset> GetDraggedScenes()
        {
            var result = new List<SceneAsset>();

            if (DragAndDrop.objectReferences != null)
            {
                foreach (var o in DragAndDrop.objectReferences)
                {
                    if (o is SceneAsset s && s != null)
                        result.Add(s);
                }
            }

            if (DragAndDrop.paths != null)
            {
                foreach (var p in DragAndDrop.paths)
                {
                    if (string.IsNullOrEmpty(p) || !p.EndsWith(".unity"))
                        continue;

                    var s = AssetDatabase.LoadAssetAtPath<SceneAsset>(p);
                    if (s != null) result.Add(s);
                }
            }

            return result.Distinct().ToList();
        }

        private void OnDragUpdate(DragUpdatedEvent evt)
        {
            if (modeDropdown.index == 1) //Different from project scenes only
            {

                DragAndDrop.visualMode = DragAndDropVisualMode.Rejected;
                return;
            }

            bool validDrag = DragAndDrop.objectReferences.Any(obj =>
                obj is SceneAsset ||
                (obj is GameObject go && go.scene.IsValid() && !string.IsNullOrEmpty(go.scene.path)));

            if (validDrag)
            {
                DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                listContainer.AddToClassList(DragHoverClassName);
                evt.StopPropagation();
            }
            else
            {
                Debug.Log("Invalid Drag Detected");
                DragAndDrop.visualMode = DragAndDropVisualMode.Rejected;
            }
        }

        private void OnDragPerform(DragPerformEvent evt)
        {
            listContainer.RemoveFromClassList(DragHoverClassName);
            if (modeDropdown.index == 1) return;

            DragAndDrop.AcceptDrag();

            var scenes = GetDraggedScenes();
            if (scenes.Count == 0) return; // Cannot get any scene
            switch (modeDropdown.index)
            {
                case 0: // Bookmarks
                    foreach (var s in scenes)
                        AddSceneToBookmarks(s, assignCurrentFilterTag: true);
                    break;
                case 2: // Build Scenes
                    var tag = tagFilterDropdown.value;
                    foreach (var s in scenes)
                    {
                        string path = AssetDatabase.GetAssetPath(s);
                        if (IsSceneInBuild(path)) continue;

                        var list = EditorBuildSettings.scenes.ToList();
                        list.Add(new EditorBuildSettingsScene(path, true));
                        EditorBuildSettings.scenes = list.ToArray();
                        if (string.IsNullOrEmpty(tag) || tag == "All Tags") break;
                        var guid = AssetDatabase.AssetPathToGUID(path);
                        SceneSwitcherTagManagerV2.SetSceneTag(guid, tag);
                    }
                    RefreshList();
                    break;
            }
            evt.StopPropagation();
        }

        private void OnDragLeave(DragLeaveEvent evt)
        {
            listContainer.RemoveFromClassList(DragHoverClassName);
        }

#region DragItemMove
        private void OnItemDragMove(MouseMoveEvent evt)
        {
            // Nếu chuột trái đang được nhấn
            if ((evt.pressedButtons & 1) == 1) 
            {
                var element = evt.currentTarget as VisualElement;
                var scene = element?.userData as SceneAsset;

                if (scene != null)
                {
                    // Bắt đầu Drag
                    DragAndDrop.PrepareStartDrag();
                    
                    // Đóng gói SceneAsset vào dữ liệu Drag
                    DragAndDrop.objectReferences = new Object[] { scene };
                    DragAndDrop.paths = new string[] { AssetDatabase.GetAssetPath(scene) };
                    
                    DragAndDrop.StartDrag("Dragging Scene Switcher Item");
                    
                    // Ngăn sự kiện lan truyền để tránh conflict với list selection
                    evt.StopPropagation();
                }
            }
        }

#endregion



        #endregion

        // ================= BUILD SETTINGS =================
        private static bool IsSceneInBuild(string scenePath)
        {
            if (string.IsNullOrEmpty(scenePath)) return false;
            var scenes = EditorBuildSettings.scenes;
            for (int i = 0; i < scenes.Length; i++)
            {
                var s = scenes[i];
                if (s != null && s.path == scenePath)
                {

                    return true;
                }

            }
            return false;
        }


        // ================= TAG =================
#region TagManagement
        private List<string> BuildTagFilter()
        {
            var list = new List<string> { "All Tags" };
            list.AddRange(SceneSwitcherTagManagerV2.GetGlobalTags());
            return list;
        }

        private void OnAddNewTag()
        {
            SceneSwitcherTagManagerWindowV2.Show(() =>
             {
                 RefreshTagUI();
                 RefreshList();
             });
        }
        private void RefreshTagUI()
        {
            // Update filter dropdown
            tagFilterDropdown.choices = BuildTagFilter();
            tagFilterDropdown.index = 0;

            // Update popup choices in visible items
            sceneListView.Query<PopupField<string>>("item-tag-popup")
                .ForEach(popup =>
                {
                    popup.choices = SceneSwitcherTagManagerV2.GetGlobalTags();
                });
        }
        #endregion
        private void SetIcon(
            VisualElement root,
            string elementName,
            string unityIconName,
            float size)
        {
            var img = root.Q<Image>(elementName);
            if (img == null)
            {
                Debug.LogWarning($"[V2 ICON] Image not found: {elementName}");
                return;
            }

            img.image = EditorGUIUtility.IconContent(unityIconName).image;
            img.style.width = size;
            img.style.height = size;
        }


    }

}