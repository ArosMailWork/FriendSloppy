// Editor tool: FriendSloppy/Hands/Build Assets (or HandsAssetBuilder.Build()) generates material, clips (rest pose + gesture placeholder), AnimatorController and Hands.prefab
// in Features/Hands/Runtime/Generated. Idempotent: existing assets are updated in place (GUIDs stay).
// Extend: add clips with MakeClip(...) + Curve(...); to change the rest pose edit the constants below.
// Docs: .claude/features/hands.md
using System.Collections.Generic;
using FriendSloppy.Features.Hands;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FriendSloppy.Features.Hands.Editor
{
    public static class HandsAssetBuilder
    {
        public const string GeneratedDir = "Assets/FriendSloppy/Features/Hands/Runtime/Generated";
        public const string PrefabPath = GeneratedDir + "/Hands.prefab";

        // ---- Rig tunables (local to the ViewPoint, camera looks along +Z); public: the Emotes builder starts/ends its clips at this rest pose ----
        public const float HandSize = 0.12f;                                      // sphere diameter (m)
        public static readonly Vector3 RestLeft = new Vector3(-0.22f, -0.22f, 0.4f);  // low-left in front of the camera
        public static readonly Vector3 RestRight = new Vector3(0.22f, -0.22f, 0.4f);  // low-right in front of the camera
        public const string LeftName = "Hand_L";
        public const string RightName = "Hand_R";
        public const string GripName = "GripSocket";                             // child of Hand_R: parent for held objects

        [MenuItem("FriendSloppy/Hands/Build Assets")]
        private static void BuildFromMenu() => Debug.Log("Hands assets built: " + AssetDatabase.GetAssetPath(Build()));

        /// <summary>Builds everything and returns the Hands prefab asset.</summary>
        public static GameObject Build()
        {
            EnsureFolder(GeneratedDir);
            Material mat = BuildMaterial();
            DeleteObsolete("Hands_Idle.anim"); // old Animator locomotion, replaced by procedural HandMotion
            DeleteObsolete("Hands_Walk.anim");
            AnimationClip rest = BuildRest();
            AnimationClip gesture = BuildPlaceholder();
            AnimatorController controller = BuildController(rest, gesture);
            GameObject prefab = BuildPrefab(mat, controller, gesture);
            AssetDatabase.SaveAssets();
            return prefab;
        }

        // ------------------------------------------------------------------ material

        private static Material BuildMaterial()
        {
            string path = GeneratedDir + "/HandMaterial.mat";
            Shader shader = Shader.Find("Roystan/ToonURP") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"); // toon from Art/Shaders
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.shader = shader;
            mat.color = Color.white; // white so the IHandTint colour (MaterialPropertyBlock) shows as-is
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ------------------------------------------------------------------ clips

        private static AnimationClip BuildRest()
        {
            AnimationClip clip = MakeClip("Hands_Rest", true);
            // Static rest pose (locomotion state). All movement on top of it comes from HandMotion.
            Pose(clip, LeftName, RestLeft, 1f);
            Pose(clip, RightName, RestRight, 1f);
            return Save(clip);
        }

        private static void DeleteObsolete(string fileName) => AssetDatabase.DeleteAsset(GeneratedDir + "/" + fileName);

        private static AnimationClip BuildPlaceholder()
        {
            AnimationClip clip = MakeClip("Hands_GesturePlaceholder", false);
            // Short "bump": both hands rise and come together, then return (0.8 s). Replaced at runtime by PlayGesture(clip).
            Pose(clip, LeftName, RestLeft, 0.8f, y: new[] { 0f, 0.2f, 0f }, x: new[] { 0f, 0.15f, 0f });
            Pose(clip, RightName, RestRight, 0.8f, y: new[] { 0f, 0.2f, 0f }, x: new[] { 0f, -0.15f, 0f });
            return Save(clip);
        }

        /// <summary>Loads (or creates) the clip and clears its curves so re-running rebuilds it from scratch.</summary>
        private static AnimationClip MakeClip(string name, bool loop)
        {
            string path = GeneratedDir + "/" + name + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip { name = name };
                AssetDatabase.CreateAsset(clip, path);
            }

            clip.ClearCurves();
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            return clip;
        }

        private static AnimationClip Save(AnimationClip clip)
        {
            EditorUtility.SetDirty(clip);
            return clip;
        }

        /// <summary>
        /// Writes localPosition (rest + offsets) and a flat identity localRotation for one hand. Offsets are evenly spread over `length`
        /// (first key at 0, last at `length`); an axis left null stays at its rest value. A pose always writes all 3 position axes + the
        /// rotation, so the Animator never leaves a property half-animated. Scale is never keyed: hands only move and rotate.
        /// </summary>
        private static void Pose(AnimationClip clip, string path, Vector3 rest, float length,
            float[] x = null, float[] y = null, float[] z = null)
        {
            Curve(clip, path, "localPosition.x", rest.x, x, length);
            Curve(clip, path, "localPosition.y", rest.y, y, length);
            Curve(clip, path, "localPosition.z", rest.z, z, length);
            // Rest rotation is identity (HandMotion adds its tilt on top of whatever the clip writes).
            Curve(clip, path, "localRotation.x", 0f, null, length);
            Curve(clip, path, "localRotation.y", 0f, null, length);
            Curve(clip, path, "localRotation.z", 0f, null, length);
            Curve(clip, path, "localRotation.w", 1f, null, length);
        }

        /// <summary>Adds one curve. `values` are offsets from `rest`; null = flat at rest.</summary>
        private static void Curve(AnimationClip clip, string path, string property, float rest, float[] values, float length)
        {
            var keys = new List<Keyframe>();
            if (values == null || values.Length < 2)
            {
                keys.Add(new Keyframe(0f, rest));
                keys.Add(new Keyframe(length, rest));
            }
            else
            {
                for (int i = 0; i < values.Length; i++)
                    keys.Add(new Keyframe(length * i / (values.Length - 1), rest + values[i]));
            }

            var curve = new AnimationCurve(keys.ToArray());
            for (int i = 0; i < curve.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
            }

            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), property), curve);
        }

        // ------------------------------------------------------------------ controller

        /// <summary>
        /// Base layer: "Locomotion" (static rest pose clip) and "Gesture" (placeholder clip).
        /// AnyState -[Gesture]-> Gesture (restarts when already playing); Gesture -[exit time]-> Locomotion; Gesture -[StopGesture]-> Locomotion.
        /// </summary>
        private static AnimatorController BuildController(AnimationClip rest, AnimationClip gesture)
        {
            string path = GeneratedDir + "/HandsAnimator.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            else ClearController(controller, path);

            controller.AddParameter("Gesture", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("StopGesture", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState locomotion = sm.AddState("Locomotion");
            locomotion.motion = rest;
            sm.defaultState = locomotion;

            AnimatorState gestureState = sm.AddState("Gesture");
            gestureState.motion = gesture;

            AnimatorStateTransition toGesture = sm.AddAnyStateTransition(gestureState);
            toGesture.AddCondition(AnimatorConditionMode.If, 0f, "Gesture");
            toGesture.hasExitTime = false;
            toGesture.duration = 0.1f;
            toGesture.canTransitionToSelf = true; // a new gesture restarts the running one

            AnimatorStateTransition back = gestureState.AddTransition(locomotion);
            back.hasExitTime = true;
            back.exitTime = 1f;
            back.duration = 0.15f;

            AnimatorStateTransition stop = gestureState.AddTransition(locomotion);
            stop.AddCondition(AnimatorConditionMode.If, 0f, "StopGesture");
            stop.hasExitTime = false;
            stop.duration = 0.15f;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        /// <summary>Removes parameters, states and blend-tree sub-assets so the controller can be rebuilt in place.</summary>
        private static void ClearController(AnimatorController controller, string path)
        {
            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState s in sm.states) sm.RemoveState(s.state);
            foreach (AnimatorStateTransition t in sm.anyStateTransitions) sm.RemoveAnyStateTransition(t);
            foreach (Object sub in AssetDatabase.LoadAllAssetsAtPath(path))
                if (sub is BlendTree) Object.DestroyImmediate(sub, true);
            for (int i = controller.parameters.Length - 1; i >= 0; i--) controller.RemoveParameter(i);
        }

        // ------------------------------------------------------------------ prefab

        private static GameObject BuildPrefab(Material mat, AnimatorController controller, AnimationClip placeholder)
        {
            var root = new GameObject("HandsRoot");
            var left = NewHand(root.transform, LeftName, RestLeft, mat);
            var right = NewHand(root.transform, RightName, RestRight, mat);

            // Unit world scale (inverse of the sphere size) so whatever is parented here keeps its own size. Hands never change scale.
            var grip = new GameObject(GripName).transform;
            grip.SetParent(right, false);
            grip.localScale = Vector3.one / HandSize;

            var animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            root.AddComponent<HandMotion>(); // procedural locomotion motion; PlayerHands.Init wires it
            var hands = root.AddComponent<PlayerHands>();
            var so = new SerializedObject(hands);
            so.FindProperty("leftHand").objectReferenceValue = left;
            so.FindProperty("rightHand").objectReferenceValue = right;
            so.FindProperty("placeholderClip").objectReferenceValue = placeholder;
            SerializedProperty renderers = so.FindProperty("handRenderers");
            renderers.arraySize = 2;
            renderers.GetArrayElementAtIndex(0).objectReferenceValue = left.GetComponent<Renderer>();
            renderers.GetArrayElementAtIndex(1).objectReferenceValue = right.GetComponent<Renderer>();
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static Transform NewHand(Transform parent, string name, Vector3 localPosition, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>()); // visual only
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = Vector3.one * HandSize;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            return go.transform;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            string parent = path.Substring(0, path.LastIndexOf('/'));
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(path.LastIndexOf('/') + 1));
        }
    }
}
