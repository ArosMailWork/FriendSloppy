// Editor tool: FriendSloppy/Hands/Build Assets (or HandsAssetBuilder.Build()) generates material, clips, AnimatorController and Hands.prefab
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

        [MenuItem("FriendSloppy/Hands/Build Assets")]
        private static void BuildFromMenu() => Debug.Log("Hands assets built: " + AssetDatabase.GetAssetPath(Build()));

        /// <summary>Builds everything and returns the Hands prefab asset.</summary>
        public static GameObject Build()
        {
            EnsureFolder(GeneratedDir);
            Material mat = BuildMaterial();
            AnimationClip idle = BuildIdle();
            AnimationClip walk = BuildWalk();
            AnimationClip gesture = BuildPlaceholder();
            AnimatorController controller = BuildController(idle, walk, gesture);
            GameObject prefab = BuildPrefab(mat, controller, gesture);
            AssetDatabase.SaveAssets();
            return prefab;
        }

        // ------------------------------------------------------------------ material

        private static Material BuildMaterial()
        {
            string path = GeneratedDir + "/HandMaterial.mat";
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.shader = shader;
            mat.color = Color.white; // white so the IHandTint colour (MaterialPropertyBlock) shows as-is
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ------------------------------------------------------------------ clips

        private static AnimationClip BuildIdle()
        {
            AnimationClip clip = MakeClip("Hands_Idle", true);
            // Gentle breathing: hands float up/down 1 cm and swell slightly, out of phase (3 s loop).
            Pose(clip, LeftName, RestLeft, 3f, y: new[] { 0f, 0.01f, 0f }, scale: new[] { 1f, 1.04f, 1f });
            Pose(clip, RightName, RestRight, 3f, y: new[] { 0.005f, 0f, 0.005f }, scale: new[] { 1.02f, 1f, 1.02f });
            return Save(clip);
        }

        private static AnimationClip BuildWalk()
        {
            AnimationClip clip = MakeClip("Hands_Walk", true);
            // Bob + sway: hands dip twice per second, shift sideways and swing forward/back in opposite phase (1 s loop).
            Pose(clip, LeftName, RestLeft, 1f, y: new[] { 0f, -0.03f, 0f, -0.03f, 0f }, x: new[] { 0f, 0.02f, 0f, -0.02f, 0f },
                z: new[] { 0f, 0.04f, 0f, -0.04f, 0f });
            Pose(clip, RightName, RestRight, 1f, y: new[] { 0f, -0.03f, 0f, -0.03f, 0f }, x: new[] { 0f, 0.02f, 0f, -0.02f, 0f },
                z: new[] { 0f, -0.04f, 0f, 0.04f, 0f });
            return Save(clip);
        }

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
        /// Writes localPosition (rest + offsets) and localScale curves for one hand. Offsets are evenly spread over `length`
        /// (first key at 0, last at `length`); an axis left null stays at its rest value. A pose always writes all 3 position axes + scale,
        /// so the Animator never leaves a property half-animated.
        /// </summary>
        private static void Pose(AnimationClip clip, string path, Vector3 rest, float length,
            float[] x = null, float[] y = null, float[] z = null, float[] scale = null)
        {
            Curve(clip, path, "localPosition.x", rest.x, x, length);
            Curve(clip, path, "localPosition.y", rest.y, y, length);
            Curve(clip, path, "localPosition.z", rest.z, z, length);
            // `scale` entries are multipliers of the rest size (HandSize); written as absolute localScale values.
            Curve(clip, path, "localScale.x", HandSize, Mul(scale, HandSize), length);
            Curve(clip, path, "localScale.y", HandSize, Mul(scale, HandSize), length);
            Curve(clip, path, "localScale.z", HandSize, Mul(scale, HandSize), length);
        }

        private static float[] Mul(float[] values, float factor)
        {
            if (values == null) return null;
            var result = new float[values.Length];
            for (int i = 0; i < values.Length; i++) result[i] = values[i] * factor;
            return result;
        }

        /// <summary>Adds one curve. `values` are offsets from `rest` for position (absolute for scale, rest ignored); null = flat at rest.</summary>
        private static void Curve(AnimationClip clip, string path, string property, float rest, float[] values, float length)
        {
            bool absolute = property.StartsWith("localScale");
            var keys = new List<Keyframe>();
            if (values == null || values.Length < 2)
            {
                keys.Add(new Keyframe(0f, rest));
                keys.Add(new Keyframe(length, rest));
            }
            else
            {
                for (int i = 0; i < values.Length; i++)
                    keys.Add(new Keyframe(length * i / (values.Length - 1), absolute ? values[i] : rest + values[i]));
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
        /// Base layer: "Locomotion" (1D blend tree Idle/Walk on float Speed) and "Gesture" (placeholder clip).
        /// AnyState -[Gesture]-> Gesture (restarts when already playing); Gesture -[exit time]-> Locomotion; Gesture -[StopGesture]-> Locomotion.
        /// </summary>
        private static AnimatorController BuildController(AnimationClip idle, AnimationClip walk, AnimationClip gesture)
        {
            string path = GeneratedDir + "/HandsAnimator.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            else ClearController(controller, path);

            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Gesture", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("StopGesture", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState locomotion = controller.CreateBlendTreeInController("Locomotion", out BlendTree tree);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(idle, 0f);
            tree.AddChild(walk, 1f);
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

            var animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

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
