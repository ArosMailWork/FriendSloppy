// The owner's tick box per module (menu Tools/FriendSloppy/Modules), read by FPSTestSceneBuilder.Build().
// Add a module: one bool here with a [Tooltip], then skip its objects or set its flag in the builder.
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FriendSloppy.Samples.FPSTest.Editor
{
    public class ModuleSwitches : ScriptableObject
    {
        // Outside Generated/, so deleting the generated files keeps the ticks.
        private const string AssetPath = "Assets/FriendSloppy/Samples/FPSTest/ModuleSwitches.asset";

        [Header("Rooms")]
        [Tooltip("Bar with breakable bottles in room 2, and getting drunk.")] public bool barAndDrunk = true;
        [Tooltip("Giant walkable piano in room 2.")] public bool piano = true;
        [Tooltip("Big harp in room 2.")] public bool harp = true;
        [Tooltip("Basketball court in room 3.")] public bool basketball = true;
        [Tooltip("Bat rack and baseballs in room 3.")] public bool baseball = true;
        [Tooltip("A button in each room that puts its objects back.")] public bool roomReset = true;
        [Tooltip("Falling off the map for 10 s returns you to a spawn point.")] public bool fallRespawn = true;

        [Tooltip("Car and map board in room 1: travel to another map.")] public bool expedition = true;
        [Tooltip("Dead players become ghosts; revival altar in room 1.")] public bool ghostAndRevival = true;

        [Header("Carrying")]
        [Tooltip("Carrying heavy props slows you down.")] public bool heavyPropSlowdown = true;
        [Tooltip("A prop too heavy for its holders stays put.")] public bool tooHeavyStaysPut = true;
        [Tooltip("A held player or dummy swings less.")] public bool calmHeldBody = true;
        [Tooltip("Press E to carry a fallen player or dummy.")] public bool carryWithE = true;

        [Header("Extras")]
        [Tooltip("Radio that plays music, near the spawn.")] public bool radio = true;
        [Tooltip("Team shop counter in room 1.")] public bool shop = true;
        [Tooltip("Stand beside the shop that sells magic stones (needs the shop).")] public bool magicStoneStand = true;
        [Tooltip("Wardrobe, mirror and paint tub in room 1.")] public bool wardrobeAndPaint = true;
        [Tooltip("Emote wheel (hold G).")] public bool emotes = true;
        [Tooltip("Ping markers (middle mouse).")] public bool ping = true;
        [Tooltip("Bar showing the two inventory slots.")] public bool inventoryHud = true;

        /// <summary>The asset with the owner's ticks; created (everything on) only when missing.</summary>
        public static ModuleSwitches LoadOrCreate()
        {
            var switches = AssetDatabase.LoadAssetAtPath<ModuleSwitches>(AssetPath);
            if (switches != null) return switches;

            switches = CreateInstance<ModuleSwitches>();
            AssetDatabase.CreateAsset(switches, AssetPath);
            AssetDatabase.SaveAssets();
            return switches;
        }

        /// <summary>Names of the unticked modules, for the build report.</summary>
        public string DescribeOff()
        {
            string[] off = GetType().GetFields()
                .Where(f => f.FieldType == typeof(bool) && !(bool)f.GetValue(this))
                .Select(f => ObjectNames.NicifyVariableName(f.Name)).ToArray();
            return off.Length == 0 ? "none" : string.Join(", ", off);
        }

        [MenuItem("Tools/FriendSloppy/Modules")]
        private static void Select() => Selection.activeObject = LoadOrCreate();
    }

    [CustomEditor(typeof(ModuleSwitches))]
    internal sealed class ModuleSwitchesEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox("Ticks take effect when the test scene is rebuilt: press the button below.", MessageType.Info);
            DrawDefaultInspector();
            EditorGUILayout.Space();
            // delayCall: Build() replaces the open scene, which must not happen in the middle of drawing the inspector.
            if (GUILayout.Button("Rebuild test scene"))
                EditorApplication.delayCall += () => Debug.Log(FPSTestSceneBuilder.Build());
        }
    }
}
