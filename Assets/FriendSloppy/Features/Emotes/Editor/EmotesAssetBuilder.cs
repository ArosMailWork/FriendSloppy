// Editor tool: FriendSloppy/Emotes/Build Assets (or EmotesAssetBuilder.Build()) generates the emote AnimationClips, EmoteSO assets and
// EmoteLibrary.asset in Features/Emotes/Runtime/Generated. Idempotent: existing assets are updated in place (GUIDs stay).
// Extend: add a clip method like BuildWave() + one line in Build(); every clip starts and ends at the Hands rest pose and writes all
// position + rotation curves of both hands (never scale: hands only move and rotate), so the Animator blends back cleanly. Docs: .claude/features/emotes.md
using System.Collections.Generic;
using FriendSloppy.Features.Hands.Editor;
using UnityEditor;
using UnityEngine;

namespace FriendSloppy.Features.Emotes.Editor
{
    public static class EmotesAssetBuilder
    {
        public const string GeneratedDir = "Assets/FriendSloppy/Features/Emotes/Runtime/Generated";
        public const string LibraryPath = GeneratedDir + "/EmoteLibrary.asset";

        private static readonly Vector3 RestL = HandsAssetBuilder.RestLeft;
        private static readonly Vector3 RestR = HandsAssetBuilder.RestRight;

        // One key of a hand: time (s), local position, local rotation as euler degrees (default none).
        private struct Key
        {
            public float Time;
            public Vector3 Pos;
            public Vector3 Euler;

            public Key(float time, Vector3 pos, Vector3 euler = default) { Time = time; Pos = pos; Euler = euler; }
        }

        [MenuItem("FriendSloppy/Emotes/Build Assets")]
        private static void BuildFromMenu() => Debug.Log("Emote assets built: " + AssetDatabase.GetAssetPath(Build()));

        /// <summary>Builds clips, EmoteSOs and the library (Wave, Point, Clap, Thumbs up) and returns the library asset.</summary>
        public static EmoteLibrarySO Build()
        {
            EnsureFolder(GeneratedDir);
            var emotes = new List<EmoteSO>
            {
                MakeEmote("Wave", BuildWave()),
                MakeEmote("Point", BuildPoint()),
                MakeEmote("Clap", BuildClap()),
                MakeEmote("Thumbs up", BuildThumbsUp()),
            };

            var library = AssetDatabase.LoadAssetAtPath<EmoteLibrarySO>(LibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<EmoteLibrarySO>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }

            library.emotes = emotes;
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            return library;
        }

        // ------------------------------------------------------------------ clips

        // Right hand rises to the upper right of the view and sways left-right 3 times (1.5 s).
        private static AnimationClip BuildWave()
        {
            const float length = 1.5f;
            var keys = new List<Key> { new Key(0f, RestR), new Key(0.25f, new Vector3(0.28f, 0.1f, 0.45f)) };
            for (int i = 0; i < 3; i++)
            {
                keys.Add(new Key(0.4f + 0.3f * i, new Vector3(0.18f, 0.1f, 0.45f)));  // swing left
                keys.Add(new Key(0.55f + 0.3f * i, new Vector3(0.38f, 0.1f, 0.45f))); // swing right
            }
            keys.Add(new Key(length, RestR));
            return Clip("Emote_Wave", length, Still(RestL, length), keys);
        }

        // Right hand pushes far forward (tilted to aim), holds (1.2 s).
        private static AnimationClip BuildPoint()
        {
            const float length = 1.2f;
            var pointing = new Vector3(0.12f, -0.02f, 0.9f);
            var aim = new Vector3(-12f, 0f, 0f);
            var keys = new List<Key> { new Key(0f, RestR), new Key(0.25f, pointing, aim), new Key(0.9f, pointing, aim), new Key(length, RestR) };
            return Clip("Emote_Point", length, Still(RestL, length), keys);
        }

        // Both hands meet in front 3 times, rolling inward on contact (1.4 s).
        private static AnimationClip BuildClap()
        {
            const float length = 1.4f;
            var left = new List<Key> { new Key(0f, RestL) };
            var right = new List<Key> { new Key(0f, RestR) };
            AddClapPose(left, right, 0.2f, 0.2f, 0f);
            for (int i = 0; i < 3; i++)
            {
                AddClapPose(left, right, 0.4f + 0.25f * i, 0.04f, 18f); // contact: roll inward
                if (i < 2) AddClapPose(left, right, 0.525f + 0.25f * i, 0.2f, 0f);
            }
            AddClapPose(left, right, 1.0f, 0.2f, 0f);
            left.Add(new Key(length, RestL));
            right.Add(new Key(length, RestR));
            return Clip("Emote_Clap", length, left, right);
        }

        private static void AddClapPose(List<Key> left, List<Key> right, float time, float halfGap, float roll)
        {
            left.Add(new Key(time, new Vector3(-halfGap, -0.05f, 0.5f), new Vector3(0f, 0f, -roll)));
            right.Add(new Key(time, new Vector3(halfGap, -0.05f, 0.5f), new Vector3(0f, 0f, roll)));
        }

        // Right hand comes forward/up with a small overshoot and tilt back, then holds (1.3 s).
        private static AnimationClip BuildThumbsUp()
        {
            const float length = 1.3f;
            var up = new Vector3(0.12f, 0.02f, 0.65f);
            var over = up + new Vector3(0f, 0.05f, 0.08f);
            var tiltBack = new Vector3(-20f, 0f, 0f);
            var keys = new List<Key> { new Key(0f, RestR), new Key(0.25f, over, tiltBack), new Key(0.4f, up, tiltBack), new Key(1.0f, up, tiltBack), new Key(length, RestR) };
            return Clip("Emote_ThumbsUp", length, Still(RestL, length), keys);
        }

        private static List<Key> Still(Vector3 rest, float length) => new List<Key> { new Key(0f, rest), new Key(length, rest) };

        // ------------------------------------------------------------------ assets

        /// <summary>Loads (or creates) the clip, rebuilds its curves from scratch, non-looping.</summary>
        private static AnimationClip Clip(string name, float length, List<Key> left, List<Key> right)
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
            settings.loopTime = false;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            WriteHand(clip, HandsAssetBuilder.LeftName, left);
            WriteHand(clip, HandsAssetBuilder.RightName, right);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        /// <summary>Writes the 7 curves (position xyz, rotation xyzw) of one hand. Never scale.</summary>
        private static void WriteHand(AnimationClip clip, string path, List<Key> keys)
        {
            string[] props = { "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z", "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w" };
            for (int axis = 0; axis < props.Length; axis++)
            {
                var frames = new Keyframe[keys.Count];
                for (int i = 0; i < keys.Count; i++)
                {
                    Key k = keys[i];
                    float value = axis < 3 ? k.Pos[axis] : Quaternion.Euler(k.Euler)[axis - 3];
                    frames[i] = new Keyframe(k.Time, value);
                }

                var curve = new AnimationCurve(frames);
                for (int i = 0; i < curve.length; i++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
                    AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
                }

                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), props[axis]), curve);
            }
        }

        private static EmoteSO MakeEmote(string displayName, AnimationClip clip)
        {
            string path = GeneratedDir + "/Emote_" + displayName.Replace(" ", "") + ".asset";
            var emote = AssetDatabase.LoadAssetAtPath<EmoteSO>(path);
            if (emote == null)
            {
                emote = ScriptableObject.CreateInstance<EmoteSO>();
                AssetDatabase.CreateAsset(emote, path);
            }

            emote.displayName = displayName;
            emote.clip = clip; // icon is left as the user set it (empty = the wheel shows the name)
            EditorUtility.SetDirty(emote);
            return emote;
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
