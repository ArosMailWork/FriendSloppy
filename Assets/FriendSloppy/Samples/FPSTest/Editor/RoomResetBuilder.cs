// Builds the reset button + RoomReset volume of one room and adds FallRespawn to the player; called by the scene integration step.
// Extend: another room = another Build call. To switch a feature off, do not build it (or disable the component).
using FriendSloppy.Features.FallRespawn;
using FriendSloppy.Features.Interact;
using Mirror;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;

namespace FriendSloppy.Samples.FPSTest.Editor
{
    public static class RoomResetBuilder
    {
        private const string ButtonMaterialPath = "Assets/FriendSloppy/Samples/FPSTest/Generated/Materials/Button.mat";
        private const float ResetCooldown = 3f; // seconds, same value on the button and the room

        private static readonly Vector3 ButtonSize = new Vector3(0.3f, 0.3f, 0.1f);

        /// <summary>
        /// Creates the room object (RoomReset, box = <paramref name="volume"/> in world space) and its wall button in the open scene.
        /// The button's local +Z must point away from the wall. Returns the room object.
        /// </summary>
        public static GameObject Build(string roomName, Bounds volume, Vector3 buttonPosition, Quaternion buttonRotation)
        {
            var room = new GameObject(roomName + " Reset Volume");
            room.transform.position = volume.center;
            room.AddComponent<NetworkIdentity>();
            var reset = room.AddComponent<FriendSloppy.Features.RoomReset.RoomReset>();
            Set(reset, "size", p => p.vector3Value = volume.size);
            Set(reset, "cooldown", p => p.floatValue = ResetCooldown);

            // A separate root object: NetworkIdentities cannot be nested.
            var go = new GameObject(roomName + " Reset Button");
            go.transform.SetPositionAndRotation(buttonPosition, buttonRotation);
            go.AddComponent<NetworkIdentity>();
            go.AddComponent<BoxCollider>().size = ButtonSize;

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.name = "Visual";
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = ButtonSize;
            var material = AssetDatabase.LoadAssetAtPath<Material>(ButtonMaterialPath);
            if (material != null) visual.GetComponent<MeshRenderer>().sharedMaterial = material;

            var button = go.AddComponent<PressButton>();
            Set(button, "visual", p => p.objectReferenceValue = visual.transform);
            Set(button, "cooldown", p => p.floatValue = ResetCooldown);
            Set(button, "interactableName", p => p.stringValue = "Reset room");
            Set(button, "tooltipMessage", p => p.stringValue = "[E] Reset room");
            UnityEventTools.AddVoidPersistentListener(button.onPressed, reset.ResetRoom);
            return room;
        }

        /// <summary>Adds FallRespawn to the player root: a prefab asset (saved) or an object still being built. Safe to call twice.</summary>
        public static void AddFallRespawn(GameObject player)
        {
            if (!EditorUtility.IsPersistent(player))
            {
                if (!player.TryGetComponent(out FallRespawn _)) player.AddComponent<FallRespawn>();
                return;
            }

            string path = AssetDatabase.GetAssetPath(player);
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            AddFallRespawn(contents);
            PrefabUtility.SaveAsPrefabAsset(contents, path);
            PrefabUtility.UnloadPrefabContents(contents);
        }

        private static void Set(Object target, string field, System.Action<SerializedProperty> assign)
        {
            var serialized = new SerializedObject(target);
            assign(serialized.FindProperty(field));
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
