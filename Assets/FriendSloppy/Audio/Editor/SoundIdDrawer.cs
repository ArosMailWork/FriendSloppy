// Inspector dropdown for SoundId: lists the names of the game's SoundLibrary ("(none)" first), flags names that are no longer
// in the library in red. Library lookup: NetworkAudio in the open scene, else Resources/SoundLibrary, else the first SoundLibrary asset.
using FMODUnity;
using UnityEditor;
using UnityEngine;

namespace FriendSloppy.Audio.Editor
{
    [CustomPropertyDrawer(typeof(SoundId))]
    public class SoundIdDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            SerializedProperty nameProp = property.FindPropertyRelative("name");
            string current = nameProp.stringValue;
            SoundLibrary library = FindLibrary();

            EditorGUI.BeginProperty(position, label, property);
            Rect field = EditorGUI.PrefixLabel(position, label);

            bool missing = !string.IsNullOrEmpty(current) && (library == null || !library.TryGet(current, out EventReference _));
            string text = string.IsNullOrEmpty(current) ? "(none)" : missing ? current + " (missing!)" : current;
            Color oldColor = GUI.backgroundColor;
            if (missing) GUI.backgroundColor = new Color(1f, 0.5f, 0.5f);

            if (EditorGUI.DropdownButton(field, new GUIContent(text, library == null ? "No SoundLibrary found: create one (Create > FriendSloppy > Audio > Sound Library) and put it in Resources/SoundLibrary or on NetworkAudio." : library.name), FocusType.Keyboard))
            {
                ShowMenu(property, library, current);
            }

            GUI.backgroundColor = oldColor;
            EditorGUI.EndProperty();
        }

        private static void ShowMenu(SerializedProperty property, SoundLibrary library, string current)
        {
            SerializedObject so = property.serializedObject;
            string path = property.propertyPath + ".name";
            var menu = new GenericMenu();
            menu.AddItem(new GUIContent("(none)"), string.IsNullOrEmpty(current), () => SetName(so, path, ""));

            if (library == null)
            {
                menu.AddDisabledItem(new GUIContent("No SoundLibrary found (see tooltip)"));
            }
            else
            {
                foreach (SoundLibrary.Entry entry in library.Entries)
                {
                    if (string.IsNullOrEmpty(entry.name)) continue;
                    string value = entry.name;
                    menu.AddItem(new GUIContent(value), value == current, () => SetName(so, path, value));
                }
            }

            menu.ShowAsContext();
        }

        private static void SetName(SerializedObject so, string path, string value)
        {
            so.Update();
            so.FindProperty(path).stringValue = value;
            so.ApplyModifiedProperties();
        }

        private static SoundLibrary FindLibrary()
        {
            NetworkAudio networkAudio = Object.FindFirstObjectByType<NetworkAudio>();
            if (networkAudio != null && networkAudio.Library != null) return networkAudio.Library;

            var fromResources = Resources.Load<SoundLibrary>("SoundLibrary");
            if (fromResources != null) return fromResources;

            string[] guids = AssetDatabase.FindAssets("t:SoundLibrary");
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<SoundLibrary>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }
    }
}
