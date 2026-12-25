// Editor tool: Tools/FriendSloppy/Build FPS Test (or FPSTestSceneBuilder.Build() from code) generates the FPS multiplayer test:
// FPSPlayer prefab + FPSTest scene under Samples/FPSTest/Generated. Idempotent: re-running overwrites only its own assets.
// To add something to the scene: write one BuildXxx method (returns the object) and call it from BuildScene; tunables are the constants below.
// Docs: .claude/features/fps-test-scene.md
using FriendSloppy.Features.Ritual.Editor;
using FriendSloppy.Features.Rope.Editor;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using FriendSloppy.Features.Cosmetics;
using FriendSloppy.Features.Cosmetics.Editor;
using FriendSloppy.Features.Radio.Editor;
using FriendSloppy.Features.PaintTub.Editor;
using FriendSloppy.Features.PlanarMirror.Editor;
using FriendSloppy.Features.Wardrobe.Editor;
using FriendSloppy.Features.Shop.Editor;
using FriendSloppy.Features.MagicStones.Editor;
using FriendSloppy.Features.Expedition.Editor;
using FriendSloppy.Features.Ghost.Editor;
using FriendSloppy.Features.Emotes;
using FriendSloppy.Features.Emotes.Editor;
using FriendSloppy.Features.Grab;
using FriendSloppy.Features.HandItems;
using FriendSloppy.Features.Hands.Editor;
using FriendSloppy.Features.Interact;
using FriendSloppy.Features.SlamStagger;
using FriendSloppy.Features.Handcuffs.Editor;
using FriendSloppy.Features.ThrowChargeHud;
using FriendSloppy.Features.InteractLabel;
using FriendSloppy.Features.Ping;
using ProximityVoice.Icons;
using FriendSloppy.Game;
using FriendSloppy.Features.Weapons;
using FriendSloppy.Input;
using FriendSloppy.Networking;
using FriendSloppy.Player;
using FriendSloppy.PlayerFeatures;
using FriendSloppy.Samples.FPSTest;
using ProximityVoice;
using FriendSloppy.UI.Settings;
using kcp2k;
using Mirror;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using GamePlayerSettings = FriendSloppy.Player.PlayerSettings; // UnityEditor.PlayerSettings would be ambiguous
using Object = UnityEngine.Object;

namespace FriendSloppy.Samples.FPSTest.Editor
{
    public static class FPSTestSceneBuilder
    {
        // ---- Paths ----
        private const string GeneratedDir = "Assets/FriendSloppy/Samples/FPSTest/Generated";
        private const string InputActionsPath = "Assets/FriendSloppy/Input/Runtime/FriendSloppyInput.inputactions";
        private const string PlayerLayerName = "Player"; // created in TagManager if missing

        // ---- Player tunables (pivot = centre of the capsule's lower sphere, like the controller expects) ----
        private const float PlayerRadius = 0.4f;     // capsule radius (also PlayerSettings.playerRadius / headRadius)
        private const float PlayerHeight = 1.15f;    // capsule total height
        private const float PlayerMass = 70f;        // rigidbody mass (kg)
        private const float BodyStrength = 8f;       // Grabbable strength multiplier of players/dummies: ONE player lifts a staggered one
        private const float EyeHeight = 0.45f;       // ViewPoint height above the pivot (PlayerSettings.headHeight)
        private const float CrouchEyeHeight = 0.15f; // ViewPoint height while crouching
        private const float HeadCentre = PlayerHeight - 2f * PlayerRadius; // upper capsule sphere centre above the pivot

        // ---- PlayerSettings asset values (movement feel) ----
        private const float MoveSpeed = 5f;          // walk speed (m/s)
        private const float SprintSpeed = 8f;        // sprint speed
        private const float CrouchSpeed = 2.5f;      // crouch speed
        private const float Acceleration = 15f;      // how fast velocity follows the wanted speed
        private const float JumpForce = 6.5f;        // jump velocity change
        private const float Gravity = 20f;           // custom gravity (rigidbody useGravity is off)

        // ---- Level tunables ----
        private const float FloorWidth = 40f;        // floor size along x, centred on 0 (m)
        private const float SouthZ = -20f;           // south edge of the floor (room 1 starts here)
        private const float WallAZ = 0f;             // wall between room 1 and room 2
        private const float WallBZ = 10f;            // wall between room 2 and room 3
        private const float NorthZ = 40f;            // north edge of the floor (room 3 ends here)
        private const float WallHeight = 3f;         // height of the two long walls
        private const float WallThickness = 0.4f;    // wall depth
        private const float DoorWidth = 1.5f;        // doorway + door panel width
        private const float DoorHeight = 2.2f;       // doorway + door panel height
        private const float SpawnZ = -16f;           // z of the spawn row
        private const int SpawnCount = 4;            // number of PlayerSpawnPoint objects
        private const int StairCount = 6;            // number of stairs
        private const float StairHeight = 0.2f;      // height of one stair
        private const float StairDepth = 0.9f;       // depth of one stair
        private const float RampAngle = 20f;         // ramp slope (degrees)
        private const float RampLength = 8f;         // ramp length (m)

        // Crates: size (edge, m) and mass (kg). Six different ones to feel the grab spring weaken with weight.
        private static readonly (float size, float mass, Color color)[] Crates =
        {
            (0.4f, 0.5f, new Color(0.95f, 0.8f, 0.3f)),
            (0.5f, 1f, new Color(0.9f, 0.55f, 0.2f)),
            (0.7f, 3f, new Color(0.8f, 0.4f, 0.3f)),
            (0.9f, 8f, new Color(0.6f, 0.35f, 0.3f)),
            (1.1f, 20f, new Color(0.45f, 0.3f, 0.35f)),
            (1.4f, 60f, new Color(0.3f, 0.25f, 0.3f)),
        };

        // Co-op test props near the spawn: name, shape, size (m), mass (kg). The 120 kg block needs ~3 players (45 kg lift each).
        private static readonly (string name, PrimitiveType shape, Vector3 size, float mass, Color color)[] CarryProps =
        {
            ("Ball", PrimitiveType.Sphere, new Vector3(0.4f, 0.4f, 0.4f), 1f, new Color(0.95f, 0.45f, 0.55f)),
            ("Box", PrimitiveType.Cube, new Vector3(0.6f, 0.6f, 0.6f), 5f, new Color(0.9f, 0.7f, 0.3f)),
            ("Barrel", PrimitiveType.Cylinder, new Vector3(0.7f, 0.5f, 0.7f), 20f, new Color(0.3f, 0.55f, 0.8f)), // cylinder is 2 tall: scale y 0.5 = 1 m
            ("Heavy Block", PrimitiveType.Cube, new Vector3(1.2f, 0.8f, 1.2f), 120f, new Color(0.35f, 0.3f, 0.45f)),
        };
        private const float CarryPropsZ = -12.5f;

        // Room 2 (between the walls): everything keeps both doorways and the walk between them free.
        private static readonly Vector3 BarPosition = new Vector3(7f, 0f, 8.4f);    // back shelf against wall B, guests on -z
        private static readonly Vector3 PianoPosition = new Vector3(-12.5f, 0f, 5f);
        private static readonly Vector3 HarpPosition = new Vector3(6f, 0f, 2.5f);
        // Room 3 (behind wall B).
        private static readonly Vector3 BasketballPosition = new Vector3(-10f, 0f, 25f);
        private static readonly Vector3 BaseballPosition = new Vector3(4f, 0f, 13f); // balls are hit towards +z

        // Room reset: one volume per room (inset by half a wall, so nothing belongs to two rooms) + a button by its entrance.
        private const float ResetButtonHeight = 1.3f;
        private const float ResetBottom = -1.5f, ResetTop = 6.5f; // vertical extent of the volumes

        // Bathroom corner (south-west): tub + colour panel, mirror on the west wall, wardrobe angled beside it so that the
        // player in front of the wardrobe sees themselves in the mirror on their left.
        private static readonly Vector3 TubPosition = new Vector3(-17.7f, 0f, -18.5f);
        private static readonly Vector3 PaintPanelPosition = new Vector3(-19.8f, 0f, -16.4f); // on the west wall face
        private static readonly Vector3 MirrorPosition = new Vector3(-19.75f, 1.07f, -13f); // centre of the glass
        private static readonly Vector2 MirrorSize = new Vector2(4f, 2f);
        private static readonly Vector3 WardrobePosition = new Vector3(-18.6f, 0f, -10.5f);
        private static readonly Vector3 AltarPosition = new Vector3(12.5f, 0f, -16f); // revival altar, right of the car
        private static readonly Vector3 CarPosition = new Vector3(7.5f, 0f, -15f); // east of the spawn row
        private static readonly Vector3 MapBoardPosition = new Vector3(4.8f, 0f, -17.2f); // west of the car, not covering its ready sign
        private static readonly Vector3 ShopPosition = new Vector3(-13f, 0f, -17f); // counter, south of the stairs
        private static readonly Vector3 StoneStandPosition = new Vector3(-10.4f, 0f, -17f); // beside the shop counter
        private const float WardrobeYaw = 123f;   // degrees; its front faces east-south-east

        private static readonly List<string> Report = new List<string>();
        private static ModuleSwitches _modules; // the owner's tick boxes, loaded by Build()
        private static int _playerLayer;
        private static LayerMask _probeMask; // everything except the player's own layer and Ignore Raycast
        private static Material _floorMat, _wallMat, _doorMat, _buttonMat, _playerMat, _ballMat, _rampMat, _batMat;

        [MenuItem("Tools/FriendSloppy/Build FPS Test")]
        private static void BuildFromMenu() => Debug.Log(Build());

        /// <summary>Batch mode entry (-executeMethod): logs the report, exit code 1 when the build aborted or failed.</summary>
        public static void BuildBatch()
        {
            string report = Build();
            Debug.Log(report);
            if (Application.isBatchMode) EditorApplication.Exit(report.StartsWith("OK") ? 0 : 1);
        }

        /// <summary>Builds everything and returns a short multi-line report. Never shows dialogs.</summary>
        public static string Build() => BuildPlayableScene(ScenePath, "FPS test", BuildScene);

        /// <summary>
        /// The shared shell of a playable online scene, also used by other sample maps: player prefab, then buildMap
        /// (gets the prefab, creates level, lights, camera and spawn points, returns the camera), then network, voice and UI,
        /// then afterShell (optional: objects that need the NetworkManager).
        /// </summary>
        public static string BuildPlayableScene(string scenePath, string title, Func<GameObject, Camera> buildMap,
            Action afterShell = null)
        {
            Report.Clear();
            try
            {
                foreach (Scene s in LoadedScenes())
                {
                    if (s.isDirty && s.path != scenePath)
                    {
                        Report.Add($"ABORTED: scene '{(string.IsNullOrEmpty(s.path) ? "(untitled)" : s.path)}' has unsaved changes. Save it, then run again.");
                        return Join();
                    }
                }

                // Work in a fresh empty scene so building prefabs never dirties a scene the user has open.
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EnsureFolder(GeneratedDir + "/Materials");
                EnsureFolder(GeneratedDir + "/Prefabs");

                _playerLayer = EnsureLayer(PlayerLayerName);
                _probeMask = ~((1 << _playerLayer) | (1 << LayerMask.NameToLayer("Ignore Raycast")));
                _modules = ModuleSwitches.LoadOrCreate();
                Report.Add("Modules off: " + _modules.DescribeOff());
                BuildMaterials();
                BuildPlayerSettings();
                ItemThrowSettings throwSettings = BuildThrowSettings();
                GameObject playerPrefab = BuildPlayerPrefab(throwSettings);
                FinishScene(playerPrefab, buildMap(playerPrefab), scenePath, afterShell);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Report.Insert(0, $"OK: {title} built. Scene: {scenePath}");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Report.Add("ERROR: " + e.GetType().Name + ": " + e.Message);
            }

            return Join();
        }

        private static string ScenePath => GeneratedDir + "/FPSTest.unity";

        private static string Join()
        {
            var sb = new StringBuilder();
            foreach (string line in Report) sb.AppendLine(line);
            return sb.ToString();
        }

        private static IEnumerable<Scene> LoadedScenes()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++) yield return SceneManager.GetSceneAt(i);
        }

        // ------------------------------------------------------------------ assets

        private static void BuildMaterials()
        {
            _floorMat = MakeMaterial("Floor", new Color(0.45f, 0.5f, 0.45f));
            _wallMat = MakeMaterial("Wall", new Color(0.75f, 0.75f, 0.8f));
            _doorMat = MakeMaterial("Door", new Color(0.55f, 0.35f, 0.2f));
            _buttonMat = MakeMaterial("Button", new Color(0.9f, 0.15f, 0.15f));
            _playerMat = MakeMaterial("Player", new Color(0.2f, 0.5f, 0.9f));
            _ballMat = MakeMaterial("Ball", new Color(0.2f, 0.85f, 0.4f));
            _batMat = MakeMaterial("Bat", new Color(0.8f, 0.55f, 0.3f));
            _rampMat = MakeMaterial("Ramp", new Color(0.6f, 0.6f, 0.4f));
            MakeMaterial("Dummy", new Color(0.9f, 0.35f, 0.3f));
            for (int i = 0; i < Crates.Length; i++) MakeMaterial("Crate" + i, Crates[i].color);
            for (int i = 0; i < CarryProps.Length; i++) MakeMaterial("Carry" + CarryProps[i].name.Replace(" ", ""), CarryProps[i].color);
            Report.Add("Materials: floor, wall, door, button, player, ball, ramp, crates (Generated/Materials)");
        }

        private const string FontDir = "Assets/FriendSloppy/Art/Fonts/";

        // Toon shader copied from the team project (Art/Shaders); falls back to URP Lit when it is missing or not compiled.
        public static Shader LitShader() => Shader.Find("Roystan/ToonURP") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        private static TMP_FontAsset LoadFont(string name) => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontDir + name + " SDF.asset");

        internal static Material MakeMaterial(string name, Color color) =>
            SaveMaterial(GeneratedDir + "/Materials/" + name + ".mat", LitShader(), color);

        public static Material SaveMaterial(string path, Shader shader, Color color)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.shader = shader;
            mat.color = color; // _Color for both toon and built-in; URP Lit also reads _BaseColor
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_AmbientColor")) mat.SetColor("_AmbientColor", new Color(0.4f, 0.4f, 0.4f, 1f)); // toon shade tint
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>PlayerController loads Resources/PlayerSettings in Awake and crashes without it; none exists in the repo.</summary>
        private static void BuildPlayerSettings()
        {
            EnsureFolder(GeneratedDir + "/Resources");
            string path = GeneratedDir + "/Resources/PlayerSettings.asset";
            var s = AssetDatabase.LoadAssetAtPath<GamePlayerSettings>(path);
            if (s == null)
            {
                s = ScriptableObject.CreateInstance<GamePlayerSettings>();
                AssetDatabase.CreateAsset(s, path);
            }

            s.playerRadius = PlayerRadius;
            s.playerHeadRadius = PlayerRadius;
            s.headHeight = EyeHeight;
            s.headHeightCrouch = CrouchEyeHeight;
            s.headMoveDuration = 0.2f;
            s.maxSpeed = MoveSpeed;
            s.acceleration = Acceleration;
            s.sprintMaxSpeed = SprintSpeed;
            s.crouchMaxSpeed = CrouchSpeed;
            s.rollMaxSpeed = 6f;
            s.rollAcceleration = 10f;
            s.jumpForce = JumpForce;
            s.gravity = Gravity;
            s.groundCheckDistance = 0.15f;
            s.maxSlopeAngle = 50f;
            s.maxStepHeight = 0.4f;
            s.stepCheckDistance = 0.5f;
            s.stepUpDistance = 0.3f;
            s.groundMask = _probeMask;
            s.landThreshold = 5f;
            s.ragdollDuration = 2f;
            EditorUtility.SetDirty(s);
            Report.Add("PlayerSettings: Generated/Resources/PlayerSettings.asset (Resources.Load path 'PlayerSettings')");
        }

        /// <summary>Idle + Swing states with EMPTY clips (no curves, nothing moves). Created once, so an artist's edits survive rebuilds.</summary>
        private static AnimatorController BuildBatAnimator()
        {
            string dir = GeneratedDir + "/Animations";
            string path = dir + "/Bat.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller != null) return controller;

            EnsureFolder(dir);
            controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Swing", AnimatorControllerParameterType.Trigger);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState idle = machine.AddState("Idle");
            AnimatorState swing = machine.AddState("Swing");
            idle.motion = EmptyClip(dir + "/BatIdle.anim", 1f);
            swing.motion = EmptyClip(dir + "/BatSwing.anim", new HorizontalSwing().Duration);
            idle.writeDefaultValues = swing.writeDefaultValues = false; // the hand moves the bat: never write transforms
            machine.defaultState = idle;

            AnimatorStateTransition start = machine.AddAnyStateTransition(swing);
            start.AddCondition(AnimatorConditionMode.If, 0f, "Swing");
            start.duration = 0f;
            AnimatorStateTransition back = swing.AddTransition(idle);
            back.hasExitTime = true;
            back.exitTime = 1f;
            back.duration = 0f;
            return controller;
        }

        private static AnimationClip EmptyClip(string path, float length)
        {
            var clip = new AnimationClip();
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.stopTime = length;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        private static ItemThrowSettings BuildThrowSettings()
        {
            string path = GeneratedDir + "/ItemThrowSettings.asset";
            var s = AssetDatabase.LoadAssetAtPath<ItemThrowSettings>(path);
            if (s == null)
            {
                s = ScriptableObject.CreateInstance<ItemThrowSettings>();
                AssetDatabase.CreateAsset(s, path);
            }

            EditorUtility.SetDirty(s); // defaults of the asset are fine for a test
            return s;
        }

        // ------------------------------------------------------------------ player

        private static GameObject BuildPlayerPrefab(ItemThrowSettings throwSettings)
        {
            var root = new GameObject("FPSPlayer");
            root.AddComponent<NetworkIdentity>();

            // Physics. Pivot = lower sphere centre, so the capsule centre sits above the pivot.
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = PlayerMass;
            rb.useGravity = false; // PlayerController applies its own gravity
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.radius = PlayerRadius;
            capsule.height = PlayerHeight;
            capsule.center = new Vector3(0f, PlayerHeight * 0.5f - PlayerRadius, 0f);
            capsule.sharedMaterial = BuildSlipperyMaterial();

            // Body sync: the owner simulates, the server relays to the others. NetworkRigidbodyUnreliable = NetworkTransformUnreliable
            // that also makes the copies without authority kinematic (so remote copies are not pushed around by physics).
            var sync = root.AddComponent<NetworkRigidbodyUnreliable>();
            sync.target = root.transform;
            sync.syncDirection = SyncDirection.ClientToServer;

            // Child objects.
            Transform viewPoint = NewChild(root.transform, "ViewPoint", new Vector3(0f, EyeHeight, 0f));
            Transform throwPoint = NewChild(viewPoint, "ThrowPoint", new Vector3(0f, 0f, 0.5f));
            Transform pocket = NewChild(root.transform, "Pocket", Vector3.zero);
            GameObject bodyVisual = BuildBodyVisual(root.transform);
            Transform bodyAnchor = NewChild(root.transform, "BodyOutfit", Vector3.zero);
            Transform headAnchor = NewChild(root.transform, "HeadOutfit", new Vector3(0f, HeadCentre, 0f)); // follows the look

            // Glue + controller.
            var host = root.AddComponent<PlayerFeatureHost>();
            SetObject(host, "viewPoint", viewPoint);
            SetObject(host, "body", rb);
            SetObject(root.AddComponent<PlayerCrouchBody>(), "bodyMesh", bodyVisual.GetComponent<MeshFilter>());
            root.AddComponent<PlayerController>();
            root.AddComponent<FPSTestPlayerBody>();
            // The owner's camera sits inside the capsule: hide body and outfit from that camera only.
            SetObjects(root.AddComponent<OwnerViewHider>(), "roots", bodyVisual.transform, bodyAnchor, headAnchor);

            // Stagger (tumbling ragdoll, server simulated) + the heavy-hit trigger + "grabbable only while staggered" (the Grabbable asks PlayerStagger).
            root.AddComponent<PlayerStagger>();
            root.AddComponent<StaggerImpactDetector>();
            var playerGrab = root.AddComponent<Grabbable>();
            SetProp(playerGrab, "manageBodyMode", p => p.boolValue = false); // PlayerStagger owns the body's authority
            SetProp(playerGrab, "strengthMultiplier", p => p.floatValue = BodyStrength);

            // Features.
            var interact = root.AddComponent<PlayerInteract>();
            interact.raycastLayer = _probeMask;
            var grabber = root.AddComponent<PlayerGrabber>();
            SetMask(grabber, "aimMask", ~(1 << LayerMask.NameToLayer("Ignore Raycast"))); // includes the Player layer: staggered players can be grabbed
            SetBool(grabber, "slowByLoad", _modules.heavyPropSlowdown);
            SetBool(grabber, "carryWithInteract", _modules.carryWithE);
            var inventory = root.AddComponent<PlayerInventory>();
            inventory.pocketTransform = pocket;
            inventory.throwPosition = throwPoint;
            SetObject(inventory, "throwSettings", throwSettings);

            // Voice chat: player-side link (peer id, FX) + the speaking icon above the head. The anchor is the ViewPoint (mouth height).
            var voice = root.AddComponent<VoicePlayer>();
            SetObject(voice, "voiceAnchor", viewPoint);
            root.AddComponent<VoiceSpeakingIcon>();

            BuildInput(root);

            // Round floating hands under the ViewPoint (assets are built/updated by HandsAssetBuilder, idempotent).
            var handsPrefab = HandsAssetBuilder.Build();
            var hands = (GameObject)PrefabUtility.InstantiatePrefab(handsPrefab, viewPoint);
            hands.transform.localPosition = Vector3.zero;
            // Held items become children of the right hand's grip socket, so they move with it.
            inventory.handTransform = hands.GetComponent<FriendSloppy.Features.Hands.PlayerHands>().RightHand.Find(HandsAssetBuilder.GripName);

            // Emotes (wheel + networked gestures on the hands); the library asset is built/updated by EmotesAssetBuilder, idempotent.
            var emoteLibrary = EmotesAssetBuilder.Build();
            var emotes = root.AddComponent<PlayerEmotes>();
            SetObject(emotes, "library", emoteLibrary);
            emotes.enabled = _modules.emotes;

            root.AddComponent<PlayerPing>().enabled = _modules.ping; // middle mouse: tap / double tap / hold wheel

            // Outfit + body/hand colour (synced and saved); items and palette are built by CosmeticsAssetBuilder, idempotent.
            var handRig = hands.GetComponent<FriendSloppy.Features.Hands.PlayerHands>();
            CosmeticsAssetBuilder.AddTo(root, bodyVisual.GetComponent<Renderer>(), bodyAnchor, headAnchor, viewPoint,
                handRig.LeftHand, handRig.RightHand);

            if (_modules.barAndDrunk) BarBuilder.AddDrunkEffect(root);
            if (_modules.fallRespawn) RoomResetBuilder.AddFallRespawn(root);

            SetLayerRecursive(root, _playerLayer);
            HandcuffsBuilder.AddToPlayer(root, handRig.LeftHand, handRig.RightHand); // after the layers: its aim trigger stays on Default
            RopeBuilder.AddToPlayer(root);
            RitualBuilder.AddToPlayer(root);
            // Last component on purpose: the ghost state applies after every other feature has started.
            if (_modules.ghostAndRevival) GhostBuilder.AddToPlayer(root, bodyVisual, bodyAnchor.gameObject, headAnchor.gameObject, hands);
            string path = GeneratedDir + "/Prefabs/FPSPlayer.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            Report.Add("Player prefab: Generated/Prefabs/FPSPlayer.prefab (layer '" + PlayerLayerName + "', NetworkRigidbodyUnreliable ClientToServer, interact/grab/inventory/hands/emotes/stagger)");
            return prefab;
        }

        private static PhysicsMaterial BuildSlipperyMaterial()
        {
            string path = GeneratedDir + "/Materials/PlayerSlippery.physicMaterial"; // Unity only knows this extension
            var m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (m == null)
            {
                m = new PhysicsMaterial("PlayerSlippery");
                AssetDatabase.CreateAsset(m, path);
            }

            // Zero friction: the controller drives velocity itself, friction would only make the player stick to walls.
            m.dynamicFriction = 0f;
            m.staticFriction = 0f;
            m.frictionCombine = PhysicsMaterialCombine.Minimum;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static GameObject BuildBodyVisual(Transform parent)
        {
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "BodyVisual";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(parent, false);
            body.transform.localPosition = new Vector3(0f, PlayerHeight * 0.5f - PlayerRadius, 0f);
            body.transform.localScale = new Vector3(PlayerRadius * 2f, PlayerHeight * 0.5f, PlayerRadius * 2f); // primitive capsule is 1 wide, 2 tall
            body.GetComponent<MeshRenderer>().sharedMaterial = _playerMat;
            return body;
        }

        private static void SetObjects(Object target, string property, params Object[] values) => SetProp(target, property, p =>
        {
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        });

        /// <summary>PlayerInput (Unity Events) + receiver + local activator, every action wired to its receiver method (see input.md).</summary>
        private static void BuildInput(GameObject root)
        {
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            if (actions == null) throw new InvalidOperationException("Input actions asset not found: " + InputActionsPath);

            var receiver = root.AddComponent<PlayerInputReceiver>(); // RequireComponent adds PlayerInput
            var playerInput = root.GetComponent<PlayerInput>();
            InputActionMap map = actions.FindActionMap("Player", true);

            // Settings + one (empty) event slot per action of the map.
            var so = new SerializedObject(playerInput);
            so.FindProperty("m_Actions").objectReferenceValue = actions;
            so.FindProperty("m_DefaultActionMap").stringValue = "Player";
            so.FindProperty("m_DefaultControlScheme").stringValue = "Keyboard&Mouse";
            so.FindProperty("m_NotificationBehavior").enumValueIndex = (int)PlayerNotifications.InvokeUnityEvents;
            SerializedProperty events = so.FindProperty("m_ActionEvents");
            events.arraySize = map.actions.Count;
            for (int i = 0; i < map.actions.Count; i++)
            {
                SerializedProperty e = events.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("m_ActionId").stringValue = map.actions[i].id.ToString();
                e.FindPropertyRelative("m_ActionName").stringValue = map.name + "/" + map.actions[i].name;
            }

            so.ApplyModifiedPropertiesWithoutUndo();

            // Wire every event to receiver.OnXxx.
            int wired = 0;
            var missing = new List<string>();
            foreach (PlayerInput.ActionEvent evt in playerInput.actionEvents)
            {
                string actionName = evt.actionName.Substring(evt.actionName.IndexOf('/') + 1);
                MethodInfo method = typeof(PlayerInputReceiver).GetMethod("On" + actionName, new[] { typeof(InputAction.CallbackContext) });
                if (method == null)
                {
                    missing.Add(actionName);
                    continue;
                }

                var call = (UnityAction<InputAction.CallbackContext>)Delegate.CreateDelegate(typeof(UnityAction<InputAction.CallbackContext>), receiver, method);
                UnityEventTools.AddPersistentListener(evt, call);
                wired++;
            }

            // Disabled by default; LocalPlayerInputActivator enables them for the local player only.
            playerInput.enabled = false;
            receiver.enabled = false;
            var activator = root.AddComponent<LocalPlayerInputActivator>();
            SetObject(activator, "playerInput", playerInput);
            SetObject(activator, "receiver", receiver);
            EditorUtility.SetDirty(playerInput);

            Report.Add($"Input: {wired}/{map.actions.Count} action events wired to PlayerInputReceiver" +
                       (missing.Count > 0 ? " (no receiver method for: " + string.Join(", ", missing) + ")" : ""));
        }

        // ------------------------------------------------------------------ scene

        private static Camera BuildScene(GameObject playerPrefab)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.62f);

            BuildLight();
            Camera cam = BuildCamera(new Vector3(0f, 2f, SpawnZ - 2f), new Color(0.55f, 0.75f, 0.95f));
            BuildLevel();
            BuildSpawnPoints();
            BuildCrates();
            BuildCarryProps();
            BuildStaggerDummies();
            Door doorB = BuildDoorWall("Wall B (button door)", WallBZ, -6f);
            BuildDoorWall("Wall A (hand door)", WallAZ, 0f);
            BuildPressButton(doorB);
            BuildHandBall();
            BuildBat(new Vector3(1.5f, 0.12f, -6f), Quaternion.Euler(0f, 0f, 90f), _batMat); // lying along x
            Report.Add("Weapon: Bat (MeleeWeapon) at (1.5, -6): E pick up, LMB swing");
            if (_modules.radio)
                RadioBuilder.Create(new Vector3(-1f, 0f, -6f), // near the spawn, off until someone uses it
                    MakeMaterial("RadioBody", new Color(0.8f, 0.25f, 0.2f)), MakeMaterial("RadioTrim", new Color(0.15f, 0.15f, 0.17f)));
            BuildModules();
            MagicStonesBuilder.BuildCatalog(); // stone prefabs for the starting gift and scene changes
            RopeBuilder.StandGood(); // the rope travels between maps too, with or without the stand
            BuildBathroom(playerPrefab.GetComponent<PlayerCosmetics>().Catalog);
            return cam;
        }

        private static void FinishScene(GameObject playerPrefab, Camera cam, string scenePath, Action afterShell)
        {
            Scene scene = SceneManager.GetActiveScene();
            BuildNetworkManager(playerPrefab);
            BuildSessionManagers();
            BuildVoice(cam);
            BuildInteractHud();
            BuildMenus();
            afterShell?.Invoke();

            var binder = new GameObject("FPSTestCameraBinder").AddComponent<FPSTestCameraBinder>();
            SetObject(binder, "viewCamera", cam);

            ApplyGrabSwitches();
            DetachItems();
            EditorSceneManager.SaveScene(scene, scenePath);
            AssignSceneIds();
            EditorSceneManager.SaveScene(scene, scenePath);
            AddToBuildSettings(scenePath);
            Report.Add("Scene: " + scenePath + " (open; press Play, click Host)");
        }

        /// <summary>The rooms' optional modules and the room reset, each behind its switch.</summary>
        private static void BuildModules()
        {
            if (_modules.barAndDrunk) BarBuilder.Build(BarPosition, Quaternion.identity);
            if (_modules.piano) InstrumentsBuilder.BuildPiano(PianoPosition, Quaternion.identity);
            if (_modules.harp) InstrumentsBuilder.BuildHarp(HarpPosition, Quaternion.identity);
            if (_modules.basketball) SportsBuilder.BuildBasketball(BasketballPosition);
            if (_modules.baseball) SportsBuilder.BuildBaseball(BaseballPosition);
            if (_modules.expedition)
            {
                TMP_FontAsset font = LoadFont("Rolade-Bold");
                ExpeditionBuilder.AddCar(CarPosition, Quaternion.Euler(0f, 180f, 0f), font); // rear and ramp face the room
                ExpeditionBuilder.AddMapBoard(MapBoardPosition, Quaternion.Euler(0f, -90f, 0f), font);
                Report.Add("Expedition: truck + map board in room 1");
            }
            if (_modules.ghostAndRevival) GhostBuilder.AddRevivalAltar(AltarPosition, Quaternion.identity, LoadFont("Rolade-Bold"));

            if (!_modules.roomReset) return;

            const float wall = WallThickness * 0.5f;
            float face = wall + 0.05f; // button centre in front of a wall face
            BuildRoomReset("Room 1", SouthZ, WallAZ - wall, new Vector3(2.2f, ResetButtonHeight, WallAZ - face), 180f);
            BuildRoomReset("Room 2", WallAZ + wall, WallBZ - wall, new Vector3(2.2f, ResetButtonHeight, WallAZ + face), 0f);
            BuildRoomReset("Room 3", WallBZ + wall, NorthZ, new Vector3(-4f, ResetButtonHeight, WallBZ + face), 0f);
            Report.Add("Room reset: one volume + button per room");
        }

        private static void BuildRoomReset(string name, float fromZ, float toZ, Vector3 button, float buttonYaw)
        {
            var volume = new Bounds();
            volume.SetMinMax(new Vector3(-FloorWidth * 0.5f, ResetBottom, fromZ), new Vector3(FloorWidth * 0.5f, ResetTop, toZ));
            RoomResetBuilder.Build(name, volume, button, Quaternion.Euler(0f, buttonYaw, 0f));
        }

        private static void ApplyGrabSwitches()
        {
            foreach (Grabbable prop in Object.FindObjectsByType<Grabbable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                SetBool(prop, "pinWhenTooHeavy", _modules.tooHeavyStaysPut);
                SetBool(prop, "calmHeldBody", _modules.calmHeldBody);
            }
        }

        /// <summary>Paint tub with its colour panel (PaintTub module) and a wall mirror (PlanarMirror module).</summary>
        private static void BuildBathroom(CosmeticCatalog catalog)
        {
            if (_modules.wardrobeAndPaint)
            {
                var splashMat = SaveMaterial(GeneratedDir + "/Materials/PaintSplash.mat",
                    Shader.Find("Universal Render Pipeline/Particles/Unlit"), Color.white);
                PaintTubBuilder.Build(TubPosition, PaintPanelPosition, Vector3.right, catalog,
                    MakeMaterial("TubRim", new Color(0.92f, 0.93f, 0.95f)), MakeMaterial("Paint", Color.white), splashMat);

                var glassMat = SaveMaterial(GeneratedDir + "/Materials/MirrorGlass.mat",
                    Shader.Find("FriendSloppy/PlanarMirrorGlass"), Color.white);
                PlanarMirrorBuilder.Build(MirrorPosition, Vector3.right, MirrorSize, MakeMaterial("MirrorFrame", new Color(0.8f, 0.62f, 0.25f)), glassMat);
                WardrobeBuilder.Build(WardrobePosition, Quaternion.Euler(0f, WardrobeYaw, 0f), catalog,
                    MakeMaterial("WardrobeWood", new Color(0.45f, 0.26f, 0.14f)), MakeMaterial("WardrobeBack", new Color(0.2f, 0.12f, 0.09f)),
                    MakeMaterial("WardrobeWorn", new Color(0.15f, 0.6f, 0.25f)),
                    MakeMaterial("WardrobeLocked", new Color(0.55f, 0.12f, 0.12f)), MakeMaterial("WardrobeHand", new Color(0.85f, 0.65f, 0.55f)),
                    MakeMaterial("WardrobeSelected", new Color(1f, 0.8f, 0.2f)),
                    LoadFont("Rolade-Bold"));
                Report.Add("Bathroom: paint tub + colour panel + mirror + wardrobe in the south-west corner");
            }

            if (!_modules.shop) return;
            ShopBuilder.Build(ShopPosition, Quaternion.identity, catalog,
                MakeMaterial("ShopWood", new Color(0.55f, 0.36f, 0.2f)), MakeMaterial("ShopBox", new Color(0.75f, 0.6f, 0.4f)),
                MakeMaterial("ShopBuy", new Color(0.15f, 0.65f, 0.25f)), MakeMaterial("ShopRefresh", new Color(0.2f, 0.45f, 0.85f)),
                LoadFont("Rolade-Bold"));
            if (_modules.magicStoneStand)
                MagicStonesBuilder.AddStoneStand(StoneStandPosition, Quaternion.identity,
                    MakeMaterial("ShopWood", new Color(0.55f, 0.36f, 0.2f)), LoadFont("Rolade-Bold"), RopeBuilder.StandGood());
        }

        /// <summary>Screen-space canvas: crosshair dot + target name/prompt label (InteractLabel module).</summary>
        private static void BuildInteractHud()
        {
            var canvasGo = new GameObject("InteractHUD", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            UiKit.ScaleCanvas(canvasGo);

            var dot = new GameObject("Crosshair", typeof(Image));
            dot.transform.SetParent(canvasGo.transform, false);
            dot.GetComponent<Image>().raycastTarget = false;
            var dotRect = (RectTransform)dot.transform;
            dotRect.anchorMin = dotRect.anchorMax = dotRect.pivot = new Vector2(0.5f, 0.5f);
            dotRect.sizeDelta = new Vector2(6f, 6f);

            var label = new GameObject("TargetLabel", typeof(RectTransform));
            label.transform.SetParent(canvasGo.transform, false);
            var labelRect = (RectTransform)label.transform;
            labelRect.anchorMin = labelRect.anchorMax = labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.sizeDelta = new Vector2(600f, 80f);
            labelRect.anchoredPosition = new Vector2(0f, -72f); // below the throw charge arc
            var nameText = MakeLabelText(label.transform, "Name", 30f, FontStyles.Bold, new Vector2(0f, 12f));
            var promptText = MakeLabelText(label.transform, "Prompt", 22f, FontStyles.Normal, new Vector2(0f, -22f));

            var component = canvasGo.AddComponent<InteractTargetLabel>(); // on the canvas: the label child is toggled, the listener stays active
            SetObject(component, "root", label);
            SetObject(component, "nameText", nameText);
            SetObject(component, "promptText", promptText);
            var crosshair = canvasGo.AddComponent<CrosshairBinding>(); // Gameplay > Crosshair setting
            SetObject(crosshair, "crosshair", dot);
            Report.Add("HUD: InteractHUD canvas (crosshair follows HudSettings.ShowCrosshair + InteractTargetLabel)");

            BuildGrabHud(canvasGo);
            BuildThrowChargeHud(canvasGo);
            BuildEmoteWheel(canvasGo);
            BuildPingHud(canvasGo);
            if (_modules.inventoryHud) InventoryHudBuilder.Build(canvasGo);
        }

        /// <summary>Under the target label: "Too heavy" hint while carrying (Grab module).</summary>
        private static void BuildGrabHud(GameObject canvasGo)
        {
            var tooHeavy = MakeLabelText(canvasGo.transform, "TooHeavyHint", 22f, FontStyles.Bold, new Vector2(0f, -132f));
            tooHeavy.text = "Too heavy";
            tooHeavy.color = new Color(1f, 0.55f, 0.45f);

            var hud = canvasGo.AddComponent<GrabHud>();
            SetObject(hud, "tooHeavyText", tooHeavy);
            tooHeavy.gameObject.SetActive(false);
        }

        /// <summary>Arc around the crosshair while a throw is charging, for held items and grabbed props (ThrowChargeHud module).</summary>
        private static void BuildThrowChargeHud(GameObject canvasGo)
        {
            var go = new GameObject("ThrowChargeArc", typeof(ChargeArcGraphic));
            go.transform.SetParent(canvasGo.transform, false);
            var arc = go.GetComponent<ChargeArcGraphic>();
            arc.raycastTarget = false;
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(90f, 90f);

            SetObject(canvasGo.AddComponent<ThrowChargeHud>(), "arc", arc);
            Report.Add("HUD: ThrowChargeHud (arc under the crosshair while Q charges a throw)");
        }

        /// <summary>Esc menu + settings menu canvas above the HUD; the menus build their widgets at runtime from SettingsService.</summary>
        private static void BuildMenus()
        {
            var go = new GameObject("MenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100; // HUD canvas is 0
            UiKit.ScaleCanvas(go);

            var style = go.AddComponent<MenuStyle>();
            style.boldFont = LoadFont("Rolade-Bold");
            style.mediumFont = LoadFont("Rolade-Medium");
            go.AddComponent<ConfirmDialog>();
            go.AddComponent<SettingsMenu>();
            go.AddComponent<EscapeMenu>();
            Report.Add("HUD: MenuCanvas (EscapeMenu + SettingsMenu + ConfirmDialog, Rolade fonts, sort order 100)");
        }

        /// <summary>Radial emote wheel on the HUD canvas: toggled child + centre name text; the listener stays on the (active) canvas.</summary>
        private static void BuildEmoteWheel(GameObject canvasGo)
        {
            var wheel = new GameObject("EmoteWheel", typeof(RectTransform));
            wheel.transform.SetParent(canvasGo.transform, false);
            var rect = (RectTransform)wheel.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = Vector2.zero;
            var centre = MakeLabelText(wheel.transform, "SelectedName", 34f, FontStyles.Bold, Vector2.zero);

            var component = canvasGo.AddComponent<EmoteWheelUI>();
            SetObject(component, "root", rect);
            SetObject(component, "centerText", centre);
            SetObject(component, "font", LoadFont("Rolade-Bold"));
            Report.Add("HUD: EmoteWheel (hold the emote key, move the mouse, release)");
        }

        /// <summary>Ping markers (drawn behind the rest of the HUD) + the ping wheel (Ping module).</summary>
        private static void BuildPingHud(GameObject canvasGo)
        {
            var markers = new GameObject("PingMarkers", typeof(RectTransform));
            markers.transform.SetParent(canvasGo.transform, false);
            markers.transform.SetAsFirstSibling();
            var markersRect = (RectTransform)markers.transform;
            markersRect.anchorMin = Vector2.zero;
            markersRect.anchorMax = Vector2.one;
            markersRect.offsetMin = markersRect.offsetMax = Vector2.zero;

            var hud = canvasGo.AddComponent<PingHud>();
            SetObject(hud, "container", markersRect);
            SetObject(hud, "titleFont", LoadFont("Rolade-Bold"));
            SetObject(hud, "infoFont", LoadFont("Rolade-Medium"));
            SetObject(hud, "worldMaterial", SaveMaterial(GeneratedDir + "/Materials/PingBeam.mat", Shader.Find("Universal Render Pipeline/Unlit"), Color.white));

            var wheel = new GameObject("PingWheel", typeof(RectTransform));
            wheel.transform.SetParent(canvasGo.transform, false);
            var rect = (RectTransform)wheel.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = Vector2.zero;
            var centre = MakeLabelText(wheel.transform, "SelectedPing", 30f, FontStyles.Bold, Vector2.zero);

            var component = canvasGo.AddComponent<PingWheelUI>();
            SetObject(component, "root", rect);
            SetObject(component, "centerText", centre);
            SetObject(component, "font", LoadFont("Rolade-Bold"));
            Report.Add("HUD: PingHud + PingWheel (middle mouse: tap = ping, double tap = danger, hold = wheel)");
        }

        private static TextMeshProUGUI MakeLabelText(Transform parent, string name, float size, FontStyles style, Vector2 position)
        {
            var go = new GameObject(name, typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<TextMeshProUGUI>();
            // Rolade-Bold / Rolade-Medium are separate font assets, so no fake bold on top.
            var rolade = LoadFont(style == FontStyles.Bold ? "Rolade-Bold" : "Rolade-Medium");
            if (rolade != null) text.font = rolade;
            text.fontSize = size;
            text.fontStyle = rolade != null ? FontStyles.Normal : style;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(600f, 36f);
            rect.anchoredPosition = position;
            return text;
        }

        private static void BuildLight()
        {
            var go = new GameObject("Directional Light");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        public static Camera BuildCamera(Vector3 position, Color background)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            cam.nearClipPlane = 0.05f;
            go.AddComponent<AudioListener>();
            go.transform.SetPositionAndRotation(position, Quaternion.identity);
            return cam;
        }

        /// <summary>Floor, ramp + platform, stairs.</summary>
        private static void BuildLevel()
        {
            Transform level = new GameObject("Level").transform;
            const float length = NorthZ - SouthZ, centreZ = (NorthZ + SouthZ) * 0.5f;
            Box(level, "Floor", new Vector3(0f, -0.5f, centreZ), new Vector3(FloorWidth, 1f, length), _floorMat);

            // Perimeter walls so nobody walks off the floor.
            float half = FloorWidth * 0.5f;
            Box(level, "Border N", new Vector3(0f, WallHeight * 0.5f, NorthZ), new Vector3(FloorWidth, WallHeight, WallThickness), _wallMat);
            Box(level, "Border S", new Vector3(0f, WallHeight * 0.5f, SouthZ), new Vector3(FloorWidth, WallHeight, WallThickness), _wallMat);
            Box(level, "Border E", new Vector3(half, WallHeight * 0.5f, centreZ), new Vector3(WallThickness, WallHeight, length), _wallMat);
            Box(level, "Border W", new Vector3(-half, WallHeight * 0.5f, centreZ), new Vector3(WallThickness, WallHeight, length), _wallMat);

            // Ramp (east side) leading up to a platform.
            const float thickness = 0.3f;
            float rad = RampAngle * Mathf.Deg2Rad;
            float rise = Mathf.Sin(rad) * RampLength * 0.5f;
            float lift = Mathf.Cos(rad) * thickness * 0.5f;
            const float rampX = 12f, rampStartZ = -10f;
            Transform ramp = Box(level, "Ramp", new Vector3(rampX, rise - lift, rampStartZ + Mathf.Cos(rad) * RampLength * 0.5f),
                new Vector3(4f, thickness, RampLength), _rampMat);
            ramp.rotation = Quaternion.Euler(-RampAngle, 0f, 0f);
            float topY = rise * 2f;
            float platformZ = rampStartZ + Mathf.Cos(rad) * RampLength + 2f;
            Box(level, "Platform", new Vector3(rampX, topY - 0.2f, platformZ), new Vector3(4f, 0.4f, 4f), _rampMat);

            // Stairs (west side), each step is a full-height block so there is no gap under it.
            for (int i = 0; i < StairCount; i++)
            {
                float h = StairHeight * (i + 1);
                Box(level, "Stair " + i, new Vector3(-12f, h * 0.5f, -10f + i * StairDepth), new Vector3(3f, h, StairDepth), _rampMat);
            }
        }

        private static void BuildSpawnPoints()
        {
            Transform parent = new GameObject("SpawnPoints").transform;
            for (int i = 0; i < SpawnCount; i++)
            {
                var go = new GameObject("SpawnPoint " + i);
                go.transform.SetParent(parent, false);
                // Pivot height = radius + a little, so the capsule starts just above the floor.
                go.transform.position = new Vector3((i - (SpawnCount - 1) * 0.5f) * 2f, PlayerRadius + 0.1f, SpawnZ);
                go.AddComponent<PlayerSpawnPoint>();
            }
        }

        private static void BuildCrates()
        {
            Transform parent = new GameObject("Crates").transform;
            for (int i = 0; i < Crates.Length; i++)
            {
                float size = Crates[i].size;
                BuildCrate(parent, i, new Vector3(-6f + i * 2.2f, size * 0.5f + 0.01f, -6f), size, Crates[i].mass);
            }
        }

        private static GameObject BuildCrate(Transform parent, int index, Vector3 position, float size, float mass)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = $"Crate {index} ({mass:0.#} kg)";
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.identity);
            go.transform.localScale = Vector3.one * size;
            go.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(GeneratedDir + "/Materials/Crate" + index + ".mat");

            go.AddComponent<NetworkIdentity>();
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            var nt = go.AddComponent<NetworkTransformUnreliable>(); // Grabbable flips its syncDirection at runtime
            nt.target = go.transform;
            nt.syncDirection = SyncDirection.ServerToClient; // the server simulates grabbed props
            go.AddComponent<Grabbable>();
            go.AddComponent<FriendSloppy.Features.ItemSounds.PropImpactSound>();
            return go;
        }

        /// <summary>Two capsule NPCs that tumble when hit hard (stagger) and can be grabbed while down. Solo test for stagger + grab.</summary>
        private const string HandMaterialPath = "Assets/FriendSloppy/Features/Hands/Runtime/Generated/HandMaterial.mat";

        private static void BuildStaggerDummies()
        {
            Transform parent = new GameObject("StaggerDummies").transform;
            for (int i = 0; i < 2; i++)
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                go.name = "Stagger Dummy " + (i + 1);
                go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(new Vector3(-2f + i * 4f, PlayerHeight * 0.5f + 0.01f, -9f), Quaternion.identity);
                go.transform.localScale = new Vector3(PlayerRadius * 2f, PlayerHeight * 0.5f, PlayerRadius * 2f);
                go.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(GeneratedDir + "/Materials/Dummy.mat");

                BuildDummyLook(go.transform); // same sunglasses and hands as a player, so it also shows which way it faces

                go.AddComponent<NetworkIdentity>();
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = 60f;
                rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
                var nt = go.AddComponent<NetworkTransformUnreliable>();
                nt.target = go.transform;
                nt.syncDirection = SyncDirection.ServerToClient; // the server simulates the dummy
                go.AddComponent<StaggerDummy>();
                go.AddComponent<StaggerImpactDetector>();
                SetProp(go.AddComponent<Grabbable>(), "strengthMultiplier", p => p.floatValue = BodyStrength);
            }
            Report.Add("Stagger dummies: 2 capsule NPCs at z=-9 (stagger on heavy hits, grabbable only while down)");
        }

        // Sunglasses + two static hands in meters, at the player's eye height (the dummy's pivot is its centre).
        private static void BuildDummyLook(Transform dummy)
        {
            Vector3 scale = dummy.localScale;
            Transform eye = NewChild(dummy, "Eye", Vector3.zero);
            eye.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z); // children work in meters, no shear
            float eyeAboveCentre = EyeHeight - (PlayerHeight * 0.5f - PlayerRadius);
            eye.localPosition = new Vector3(0f, eyeAboveCentre / scale.y, 0f);
            var glasses = (GameObject)PrefabUtility.InstantiatePrefab(CosmeticsAssetBuilder.Sunglasses(), eye);
            glasses.transform.localPosition = new Vector3(0f, HeadCentre - EyeHeight, 0f); // items are authored around the head centre

            var mat = AssetDatabase.LoadAssetAtPath<Material>(HandMaterialPath);
            foreach (Vector3 rest in new[] { HandsAssetBuilder.RestLeft, HandsAssetBuilder.RestRight })
            {
                GameObject hand = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                hand.name = "Hand";
                Object.DestroyImmediate(hand.GetComponent<Collider>()); // visual only
                hand.transform.SetParent(eye, false);
                hand.transform.localPosition = new Vector3(rest.x * 1.4f, rest.y, PlayerRadius * 0.5f); // by its sides, not in front of a camera
                hand.transform.localScale = Vector3.one * HandsAssetBuilder.HandSize;
                hand.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }
        }

        /// <summary>Co-op carry test props (1 / 5 / 20 / 120 kg) in a row near the spawn points.</summary>
        private static void BuildCarryProps()
        {
            Transform parent = new GameObject("CarryProps").transform;
            for (int i = 0; i < CarryProps.Length; i++)
            {
                var def = CarryProps[i];
                GameObject go = GameObject.CreatePrimitive(def.shape);
                go.name = $"{def.name} ({def.mass:0.#} kg)";
                go.transform.SetParent(parent, false);
                float height = def.shape == PrimitiveType.Cylinder ? def.size.y * 2f : def.size.y;
                go.transform.SetPositionAndRotation(new Vector3(-4.5f + i * 3f, height * 0.5f + 0.01f, CarryPropsZ), Quaternion.identity);
                go.transform.localScale = def.size;
                go.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(GeneratedDir + "/Materials/Carry" + def.name.Replace(" ", "") + ".mat");

                AddCarryProp(go, def.mass);
            }
            Report.Add("Props: " + CarryProps.Length + " co-op carry props (1/5/20/120 kg) at z=" + CarryPropsZ);
        }

        /// <summary>Makes an object with a collider a networked prop that players grab and drag.</summary>
        public static void AddCarryProp(GameObject go, float mass)
        {
            go.AddComponent<NetworkIdentity>();
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            var nt = go.AddComponent<NetworkTransformUnreliable>();
            nt.target = go.transform;
            nt.syncDirection = SyncDirection.ServerToClient;
            go.AddComponent<Grabbable>();
            go.AddComponent<FriendSloppy.Features.ItemSounds.PropImpactSound>();
        }

        /// <summary>
        /// A wall across the floor with a doorway at doorX and a door in it. The Door sits on the object that owns the collider
        /// (PlayerInteract finds IInteractable on the hit transform), its pivot is the hinge edge.
        /// </summary>
        private static Door BuildDoorWall(string name, float z, float doorX)
        {
            Transform wallRoot = new GameObject(name).transform;
            float half = FloorWidth * 0.5f;
            float left = doorX - DoorWidth * 0.5f, right = doorX + DoorWidth * 0.5f;
            Box(wallRoot, "Left", new Vector3((-half + left) * 0.5f, WallHeight * 0.5f, z), new Vector3(left + half, WallHeight, WallThickness), _wallMat);
            Box(wallRoot, "Right", new Vector3((right + half) * 0.5f, WallHeight * 0.5f, z), new Vector3(half - right, WallHeight, WallThickness), _wallMat);
            Box(wallRoot, "Lintel", new Vector3(doorX, (DoorHeight + WallHeight) * 0.5f, z), new Vector3(DoorWidth, WallHeight - DoorHeight, WallThickness), _wallMat);

            var doorGo = new GameObject("Door");
            doorGo.transform.SetParent(wallRoot, false);
            doorGo.transform.position = new Vector3(left, 0f, z); // pivot on the hinge edge, floor level
            doorGo.AddComponent<NetworkIdentity>();
            var col = doorGo.AddComponent<BoxCollider>();
            col.center = new Vector3(DoorWidth * 0.5f, DoorHeight * 0.5f, 0f);
            col.size = new Vector3(DoorWidth, DoorHeight, 0.12f);
            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.name = "Visual";
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(doorGo.transform, false);
            visual.transform.localPosition = col.center;
            visual.transform.localScale = col.size;
            visual.GetComponent<MeshRenderer>().sharedMaterial = _doorMat;

            // A door slammed into a player staggers them (no Rigidbody, so StaggerImpactDetector cannot see it; SlamStagger measures its movement).
            doorGo.AddComponent<SlamStagger>();

            var door = doorGo.AddComponent<Door>();
            SetFloat(door, "openAngle", -90f); // swings away from the player coming from -z
            SetString(door, "interactableName", "Door");
            SetString(door, "tooltipMessage", "[E] Open / close");
            return door;
        }

        private static void BuildPressButton(Door linkedDoor)
        {
            const float size = 0.3f;
            var go = new GameObject("PressButton (opens Wall B door)");
            // On the south face of wall B, to the right of its doorway.
            go.transform.position = new Vector3(-3f, 1.3f, WallBZ - WallThickness * 0.5f - 0.05f);
            go.AddComponent<NetworkIdentity>();
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(size, size, 0.1f);
            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.name = "Visual";
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = col.size;
            visual.GetComponent<MeshRenderer>().sharedMaterial = _buttonMat;

            var button = go.AddComponent<PressButton>();
            SetObject(button, "linkedDoor", linkedDoor);
            SetObject(button, "visual", visual.transform);
            SetString(button, "interactableName", "Button");
            SetString(button, "tooltipMessage", "[E] Press");
        }

        /// <summary>One pick-up item: root = Rigidbody + collider + Item, child "Model" = sphere (Item needs it). No SpawnableSO, no hand rig.</summary>
        private static void BuildHandBall()
        {
            const float radius = 0.2f;
            var go = new GameObject("HandBall");
            go.transform.position = new Vector3(3f, radius + 0.01f, -6f);
            go.AddComponent<SphereCollider>().radius = radius;
            GameObject model = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            model.name = "Model";
            Object.DestroyImmediate(model.GetComponent<Collider>());
            model.transform.SetParent(go.transform, false);
            model.transform.localScale = Vector3.one * radius * 2f;
            model.GetComponent<MeshRenderer>().sharedMaterial = _ballMat;
            // gripPoint just outside the ball: it rests up and in front of the hand
            AddHandItem(go, 1f, "Ball", new Vector3(-0.07f, -0.13f, -0.2f));
        }

        /// <summary>Makes an object with a collider a networked hand item (pick up, pockets, throw).</summary>
        public static void AddHandItem(GameObject go, float mass, string displayName, Vector3 gripPoint)
        {
            go.AddComponent<NetworkIdentity>();
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            var nrb = go.AddComponent<NetworkRigidbodyUnreliable>(); // Item switches it off while in the hand
            nrb.target = go.transform;
            // AddComponent defaults a NetworkTransform to ClientToServer: the host is then not the owner and Mirror forces the Rigidbody kinematic every FixedUpdate (thrown ball froze mid-air). The server simulates items.
            nrb.syncDirection = SyncDirection.ServerToClient;
            var item = go.AddComponent<Item>();
            item.gripPoint = gripPoint;
            SetString(item, "interactableName", displayName);
            SetString(item, "tooltipMessage", "[E] Pick Up");
            // Item sounds: all slots left empty (silent) because the project has no FMOD events / SoundLibrary yet.
            // Later: create Resources/SoundLibrary, add entries, then pick them in the ItemSounds dropdowns.
            go.AddComponent<FriendSloppy.Features.ItemSounds.ItemSounds>();
            go.AddComponent<FriendSloppy.Features.ItemSounds.PropImpactSound>();
            go.AddComponent<FriendSloppy.Features.ItemPush.HeldItemPush>();
        }

        /// <summary>
        /// Pick-up bat (MeleeWeapon): root = knob end (held at gripPoint), Model child (scale 1: the base Item tweens it to 1) holds a handle + head along +Y.
        /// LMB swings it; numbers are the MeleeWeapon defaults. Also used by SportsBuilder.
        /// </summary>
        public static GameObject BuildBat(Vector3 position, Quaternion rotation, Material material)
        {
            var go = new GameObject("Bat");
            go.transform.SetPositionAndRotation(position, rotation);
            go.AddComponent<NetworkIdentity>();
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 1.5f;
            var col = go.AddComponent<CapsuleCollider>();
            col.direction = 1; // Y
            col.height = 1f;
            col.radius = 0.1f;
            col.center = new Vector3(0f, 0.5f, 0f);

            Transform model = NewChild(go.transform, "Model", Vector3.zero);
            AddBatPart(model, "Handle", new Vector3(0f, 0.35f, 0f), new Vector3(0.07f, 0.35f, 0.07f), material); // cylinder is 2 tall: 0.7 m
            AddBatPart(model, "Head", new Vector3(0f, 0.82f, 0f), new Vector3(0.13f, 0.2f, 0.13f), material);    // thicker end, 0.4 m

            // Parallel weapon animation slot (empty clips today), triggered with every swing.
            model.gameObject.AddComponent<Animator>().runtimeAnimatorController = BuildBatAnimator();

            var nrb = go.AddComponent<NetworkRigidbodyUnreliable>();
            nrb.target = go.transform;
            nrb.syncDirection = SyncDirection.ServerToClient; // see HandBall: the server simulates items
            var bat = go.AddComponent<MeleeWeapon>();
            bat.gripPoint = new Vector3(0f, 0.15f, 0f); // on the handle, 15 cm above the knob
            bat.gripEuler = new Vector3(35f, 0f, 5f);   // head tipped forward and slightly inward
            SetString(bat, "interactableName", "Bat");
            SetString(bat, "tooltipMessage", "[E] Pick Up");
            go.AddComponent<FriendSloppy.Features.ItemSounds.ItemSounds>(); // silent until a SoundLibrary exists (usePress = swing whoosh)
            go.AddComponent<FriendSloppy.Features.ItemSounds.PropImpactSound>();
            go.AddComponent<FriendSloppy.Features.ItemPush.HeldItemPush>();
            return go;
        }

        private static void AddBatPart(Transform model, string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            part.name = name;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(model, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        /// <summary>Voice chat for the test: manager (UniVoice over Mirror, FMOD playback) + your own mic icon in the corner + FMOD listener on the camera.</summary>
        private static void BuildVoice(Camera cam)
        {
            cam.gameObject.AddComponent<FMODUnity.StudioListener>(); // 3D voice is heard from the camera
            var manager = new GameObject("VoiceChatManager");
            manager.AddComponent<VoiceChatManager>();
            // Own object: after the main menu a VoiceChatManager already exists and this scene's one destroys itself.
            var icon = new GameObject("VoiceHudIcon");
            SetObject(icon.AddComponent<VoiceHudIcon>(), "font", LoadFont("Rolade-Bold"));
            Report.Add("Voice: VoiceChatManager + VoiceHudIcon + StudioListener; VoicePlayer + VoiceSpeakingIcon on FPSPlayer (hold the voice key to talk)");
        }

        private const int TestStartMoney = 9999; // team shop money of every session; 0 = normal wallet (GameManager.startMoney)

        /// <summary>
        /// Server objects of the online session. Under the main menu (FriendSloppyNetworkManager) they spawn the players and run
        /// the game state; under this scene's plain NetworkManager nothing calls the spawn manager, so they stay idle.
        /// </summary>
        private static void BuildSessionManagers()
        {
            var go = new GameObject("Managers");
            go.AddComponent<NetworkIdentity>();
            go.AddComponent<PlayerSpawnManager>();
            SetProp(go.AddComponent<GameManager>(), "startMoney", p => p.intValue = TestStartMoney);
        }

        private static void BuildNetworkManager(GameObject playerPrefab)
        {
            // Plain Mirror NetworkManager: FriendSloppyNetworkManager spawns players through PlayerSpawnManager after a scene change,
            // which never happens in a single-scene test. Plain one + autoCreatePlayer + PlayerSpawnPoint start positions does it.
            var go = new GameObject("NetworkManager");
            var kcp = go.AddComponent<KcpTransport>();
            var nm = go.AddComponent<NetworkManager>();
            nm.transport = kcp;
            nm.playerPrefab = playerPrefab;
            nm.autoCreatePlayer = true;
            nm.playerSpawnMethod = PlayerSpawnMethod.RoundRobin;
            nm.networkAddress = "localhost";
            go.AddComponent<NetworkManagerHUD>(); // Host / Client / Server buttons
            Report.Add("NetworkManager: plain Mirror + KcpTransport + NetworkManagerHUD, playerPrefab = FPSPlayer, spawnPrefabs empty (all props are scene objects)");
        }

        // ------------------------------------------------------------------ helpers

        // Items leave their parent when picked up, and Mirror spawns a late joiner with the local pose: an item built
        // under a prop (bottles under the bar) would appear offset by that parent. So every item starts at the scene root.
        private static void DetachItems()
        {
            foreach (Item item in UnityEngine.Object.FindObjectsByType<Item>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                item.transform.SetParent(null, true);
        }

        /// <summary>Mirror gives scene objects their sceneId in NetworkIdentity.OnValidate (editor only); force it after the scene has a path.</summary>
        private static void AssignSceneIds()
        {
            MethodInfo onValidate = typeof(NetworkIdentity).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            int count = 0;
            foreach (NetworkIdentity id in Object.FindObjectsByType<NetworkIdentity>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                onValidate?.Invoke(id, null);
                EditorUtility.SetDirty(id);
                count++;
            }

            if (onValidate == null) Report.Add("WARNING: NetworkIdentity.OnValidate not found, scene ids may be missing; reopen the scene to let Mirror assign them.");
            Report.Add($"Scene NetworkIdentity objects: {count}");
        }

        private static void AddToBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == scenePath)) return;

            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Report.Add("Added scene to Build Settings");
        }

        private static Transform Box(Transform parent, string name, Vector3 position, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go.transform;
        }

        private static Transform NewChild(Transform parent, string name, Vector3 localPosition)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            return go.transform;
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }

        /// <summary>Returns the index of layer `name`, creating it in the first free user slot (8..31) when missing.</summary>
        private static int EnsureLayer(string name)
        {
            int existing = LayerMask.NameToLayer(name);
            if (existing >= 0) return existing;

            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
            {
                SerializedProperty slot = layers.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(slot.stringValue)) continue;

                slot.stringValue = name;
                tagManager.ApplyModifiedProperties();
                Report.Add($"Created layer {i} '{name}' in TagManager");
                return i;
            }

            throw new InvalidOperationException("No free user layer for '" + name + "'.");
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            string parent = path.Substring(0, path.LastIndexOf('/'));
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(path.LastIndexOf('/') + 1));
        }

        // Serialized-field setters for private [SerializeField] members (the field name must match the code; a missing one is reported).
        private static void SetProp(Object target, string field, Action<SerializedProperty> assign)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null)
            {
                Report.Add($"WARNING: field '{field}' not found on {target.GetType().Name} (renamed?)");
                return;
            }

            assign(p);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetObject(Object target, string field, Object value) => SetProp(target, field, p => p.objectReferenceValue = value);
        private static void SetBool(Object target, string field, bool value) => SetProp(target, field, p => p.boolValue = value);
        private static void SetFloat(Object target, string field, float value) => SetProp(target, field, p => p.floatValue = value);
        internal static void SetString(Object target, string field, string value) => SetProp(target, field, p => p.stringValue = value);
        private static void SetMask(Object target, string field, LayerMask value) => SetProp(target, field, p => p.FindPropertyRelative("m_Bits").uintValue = (uint)value.value);
    }
}
