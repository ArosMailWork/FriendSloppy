using UnityEngine;
using UnityEditor;
using UnityEngine.UIElements;
using UnityEditor.UIElements;
using System.Collections.Generic;
using System.Linq;

namespace SpellTech.SceneSwitcherV2
{
    public class SceneSwitcherComboWindow : EditorWindow
    {
        private List<SceneCombo> combos;
        private ListView comboListView;
        private VisualElement detailContainer;
        
        private TextField nameField;
        private ObjectField mainSceneField;
        private ScrollView additiveListContainer;
        private Button runButton;
        private Button deleteButton;
        

        private SceneCombo selectedCombo;

        private const string DragHoverClassName = "drag-hover-active";

        [MenuItem("Tools/SpellTech/Scene Combos")]
        public static void ShowWindow()
        {
            var wnd = GetWindow<SceneSwitcherComboWindow>("Scene Combos");
            wnd.minSize = new Vector2(500, 350);
        }

        public void OnEnable()
        {
            combos = SceneSwitcherComboManager.LoadCombos();
        }

        public void CreateGUI()
        {
            var root = rootVisualElement;
            var uss = SceneSwitcherUiAssetsV2.LoadStyleSheet();
            if (uss != null) root.styleSheets.Add(uss);

            var splitView = new VisualElement();
            splitView.AddToClassList("main-container-v2");
            splitView.style.flexDirection = FlexDirection.Row;
            splitView.style.flexGrow = 1;
            root.Add(splitView);

            // --- LEFT PANEL ---
            var leftPanel = new VisualElement();
            leftPanel.AddToClassList("box-v2");
            leftPanel.style.width = 200;
            leftPanel.style.flexShrink = 0;

            var listTitle = new Label("COMBOS");
            listTitle.AddToClassList("section-title-v2");
            listTitle.AddToClassList("combo-title-v2");
            leftPanel.Add(listTitle);

            var listWrapper = new VisualElement();
            listWrapper.AddToClassList("list-wrapper-v2");
            leftPanel.Add(listWrapper);

            comboListView = new ListView();
            comboListView.style.flexGrow = 1;
            comboListView.fixedItemHeight = 28;
            comboListView.makeItem = () =>
            {
                var item = new VisualElement();
                item.AddToClassList("scene-item-v2");
                var icon = new Image { image = EditorGUIUtility.IconContent("d_PreMatCube").image };
                icon.AddToClassList("icon-16");
                item.Add(icon);
                item.Add(new Label { name = "item-name" });
                return item;
            };
            comboListView.bindItem = (e, i) => e.Q<Label>("item-name").text = combos[i].Name;
            comboListView.selectionChanged += OnSelectionChanged;
            comboListView.itemsSource = combos;
            listWrapper.Add(comboListView);

            var newButton = new Button(CreateNewCombo) { text = "+ New Combo" };
            newButton.AddToClassList("button-v2");
            newButton.style.marginTop = 6;
            leftPanel.Add(newButton);
            splitView.Add(leftPanel);

            // --- RIGHT PANEL ---
            detailContainer = new VisualElement();
            detailContainer.AddToClassList("box-v2");
            detailContainer.style.flexGrow = 1;
            detailContainer.SetEnabled(false);

            // Run Button
            runButton = new Button(() => SceneSwitcherComboManager.ExecuteCombo(selectedCombo)) { text = "▶ LOAD THIS COMBO" };
            runButton.AddToClassList("combo-run-btn-v2");
            detailContainer.Add(runButton);

            // Name
            nameField = new TextField("Combo Name");
            nameField.RegisterValueChangedCallback(evt => { 
                if (selectedCombo != null) { 
                    selectedCombo.Name = evt.newValue; 
                    comboListView.Rebuild(); 
                    Save();
                } 
            });
            detailContainer.Add(nameField);

            // Main Scene
            var mainTitle = new Label("MAIN SCENE (SINGLE)");
            mainTitle.AddToClassList("section-title-v2");
            detailContainer.Add(mainTitle);
            mainSceneField = new ObjectField { objectType = typeof(SceneAsset) };
            mainSceneField.RegisterValueChangedCallback(evt => {
                if (selectedCombo != null) {
                    string path = AssetDatabase.GetAssetPath(evt.newValue);
                    selectedCombo.MainSceneGuid = AssetDatabase.AssetPathToGUID(path);
                    Save();
                }
            });
            detailContainer.Add(mainSceneField);

            // Additive Scenes Header
            var addHeader = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.FlexEnd } };
            var addTitle = new Label("ADDITIVE SCENES (DRAG & DROP HERE)");
            addTitle.AddToClassList("section-title-v2");
            addTitle.style.flexGrow = 1;
            addHeader.Add(addTitle);
            var addButton = new Button(AddEntryToAdditive) { text = "+", tooltip = "Add additive scene slot" };
            addButton.AddToClassList("header-icon-btn-v2");
            addButton.style.marginBottom = 4;
            addHeader.Add(addButton);
            detailContainer.Add(addHeader);

            // Additive Scenes List (Drop Area)
            var additiveWrapper = new VisualElement();
            additiveWrapper.AddToClassList("list-wrapper-v2");
            additiveWrapper.style.marginTop = 0;
            additiveListContainer = new ScrollView();
            additiveListContainer.AddToClassList("combo-list-v2");
            additiveWrapper.Add(additiveListContainer);

            // Drag Events
            additiveWrapper.RegisterCallback<DragUpdatedEvent>(OnDragUpdated);
            additiveWrapper.RegisterCallback<DragPerformEvent>(OnDragPerform);
            additiveWrapper.RegisterCallback<DragLeaveEvent>(evt => additiveWrapper.RemoveFromClassList(DragHoverClassName));

            detailContainer.Add(additiveWrapper);

            // Delete Button
            deleteButton = new Button(DeleteSelected) { text = "Delete Combo" };
            deleteButton.AddToClassList("combo-delete-btn-v2");
            detailContainer.Add(deleteButton);

            splitView.Add(detailContainer);
        }

        private void OnSelectionChanged(System.Collections.IEnumerable selection)
        {
            selectedCombo = selection != null ? selection.Cast<SceneCombo>().FirstOrDefault() : null;
            
            if (selectedCombo == null)
            {
                detailContainer.SetEnabled(false);
                return;
            }

            detailContainer.SetEnabled(true);
            nameField.value = selectedCombo.Name;
            
            string mainPath = AssetDatabase.GUIDToAssetPath(selectedCombo.MainSceneGuid);
            mainSceneField.value = AssetDatabase.LoadAssetAtPath<SceneAsset>(mainPath);

            RefreshAdditiveList();
        }

        private void RefreshAdditiveList()
        {
            additiveListContainer.Clear();
            if (selectedCombo == null) return;

            for (int i = 0; i < selectedCombo.AdditiveSceneGuids.Count; i++)
            {
                int index = i;
                string guid = selectedCombo.AdditiveSceneGuids[i];
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var sceneObj = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);

                var row = new VisualElement();
                row.AddToClassList("combo-additive-row-v2");

                var objField = new ObjectField 
                { 
                    objectType = typeof(SceneAsset), 
                    value = sceneObj,
                    style = { flexGrow = 1 } 
                };
                
                objField.RegisterValueChangedCallback(evt => {
                    string newPath = AssetDatabase.GetAssetPath(evt.newValue);
                    selectedCombo.AdditiveSceneGuids[index] = AssetDatabase.AssetPathToGUID(newPath);
                    Save();
                });

                var removeBtn = new Button(() => {
                    selectedCombo.AdditiveSceneGuids.RemoveAt(index);
                    Save();
                    RefreshAdditiveList();
                }) { text = "×", tooltip = "Remove" };
                removeBtn.AddToClassList("header-icon-btn-v2");

                row.Add(objField);
                row.Add(removeBtn);
                additiveListContainer.Add(row);
            }
        }

        // --- DRAG AND DROP LOGIC ---

        private void OnDragUpdated(DragUpdatedEvent evt)
        {
            if (selectedCombo == null) return;

            bool hasScene = DragAndDrop.objectReferences.Any(o => o is SceneAsset);
            if (hasScene)
            {
                DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                ((VisualElement)evt.currentTarget).AddToClassList(DragHoverClassName);
            }
            else
            {
                DragAndDrop.visualMode = DragAndDropVisualMode.Rejected;
            }
        }

        private void OnDragPerform(DragPerformEvent evt)
        {
            ((VisualElement)evt.currentTarget).RemoveFromClassList(DragHoverClassName);
            if (selectedCombo == null) return;

            DragAndDrop.AcceptDrag();
            bool changed = false;

            foreach (var obj in DragAndDrop.objectReferences)
            {
                if (obj is SceneAsset scene)
                {
                    string path = AssetDatabase.GetAssetPath(scene);
                    string guid = AssetDatabase.AssetPathToGUID(path);

                    if (!selectedCombo.AdditiveSceneGuids.Contains(guid))
                    {
                        selectedCombo.AdditiveSceneGuids.Add(guid);
                        changed = true;
                    }
                }
            }

            if (changed)
            {
                Save();
                RefreshAdditiveList();
            }
        }

        // --- CRUD OPERATIONS ---

        private void CreateNewCombo()
        {
            var newCombo = new SceneCombo { Name = "New Workspace" };
            combos.Add(newCombo);
            comboListView.Rebuild();
            comboListView.selectedIndex = combos.Count - 1;
            Save();
        }

        private void AddEntryToAdditive()
        {
            if (selectedCombo == null) return;
            selectedCombo.AdditiveSceneGuids.Add("");
            RefreshAdditiveList();
        }

        private void DeleteSelected()
        {
            if (selectedCombo != null && EditorUtility.DisplayDialog("Delete Combo", $"Delete '{selectedCombo.Name}'?", "Yes", "No"))
            {
                combos.Remove(selectedCombo);
                comboListView.Rebuild();
                comboListView.selectedIndex = -1;
                Save();
            }
        }

        private void Save()
        {
            SceneSwitcherComboManager.SaveCombos(combos);
        }
    }
}