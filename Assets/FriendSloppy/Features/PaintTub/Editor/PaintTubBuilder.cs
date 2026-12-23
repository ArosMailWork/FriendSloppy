// Editor: builds the paint tub and its colour panel from primitives (one button per palette colour). Call Build from a
// scene builder, then place the returned root (tub) and panel. Materials come from the caller so they match the scene.
using FriendSloppy.Features.Cosmetics;
using Mirror;
using UnityEditor;
using UnityEngine;

namespace FriendSloppy.Features.PaintTub.Editor
{
    public static class PaintTubBuilder
    {
        private static readonly Vector2 InnerSize = new Vector2(2f, 1.6f); // inside of the basin (x, z)
        private const float RimHeight = 0.35f;  // below the player's step height (0.4): walk in and out
        private const float RimWidth = 0.2f;
        private const float PaintHeight = 0.25f;
        private const float ButtonSize = 0.26f;
        private const float ButtonSpacing = 0.38f;
        private const int ButtonsPerRow = 5;
        private const float PanelBottomRow = 0.6f; // height of the lower button row (eye height is about 0.85)

        /// <summary>
        /// One networked object: tub at tubPosition, panel (child) at panelPosition on a wall, its buttons facing
        /// panelForward. paintMat is tinted at runtime, splashMat must use vertex colours (a particle shader).
        /// </summary>
        public static GameObject Build(Vector3 tubPosition, Vector3 panelPosition, Vector3 panelForward, CosmeticCatalog catalog,
            Material rimMat, Material paintMat, Material splashMat)
        {
            var root = new GameObject("PaintTub");
            root.transform.position = tubPosition;
            root.AddComponent<NetworkIdentity>();
            var tub = root.AddComponent<PaintTub>();

            float outerX = InnerSize.x + 2f * RimWidth;
            float sideX = (InnerSize.x + RimWidth) * 0.5f, sideZ = (InnerSize.y + RimWidth) * 0.5f;
            Box(root.transform, "Rim N", new Vector3(0f, RimHeight * 0.5f, sideZ), new Vector3(outerX, RimHeight, RimWidth), rimMat);
            Box(root.transform, "Rim S", new Vector3(0f, RimHeight * 0.5f, -sideZ), new Vector3(outerX, RimHeight, RimWidth), rimMat);
            Box(root.transform, "Rim E", new Vector3(sideX, RimHeight * 0.5f, 0f), new Vector3(RimWidth, RimHeight, InnerSize.y), rimMat);
            Box(root.transform, "Rim W", new Vector3(-sideX, RimHeight * 0.5f, 0f), new Vector3(RimWidth, RimHeight, InnerSize.y), rimMat);

            // Visual only: players and props sink into it and stand on the floor.
            GameObject paint = Box(root.transform, "Paint", new Vector3(0f, PaintHeight * 0.5f, 0f),
                new Vector3(InnerSize.x, PaintHeight, InnerSize.y), paintMat);
            Object.DestroyImmediate(paint.GetComponent<Collider>());

            ParticleSystem splash = BuildSplash(root.transform, splashMat);

            Set(tub, "catalog", p => p.objectReferenceValue = catalog);
            Set(tub, "paint", p => p.objectReferenceValue = paint.GetComponent<Renderer>());
            Set(tub, "splash", p => p.objectReferenceValue = splash);
            Set(tub, "innerSize", p => p.vector2Value = InnerSize);
            Set(tub, "paintHeight", p => p.floatValue = PaintHeight);

            BuildPanel(tub, panelPosition, panelForward, catalog, rimMat, paintMat);
            return root;
        }

        private static void BuildPanel(PaintTub tub, Vector3 position, Vector3 forward, CosmeticCatalog catalog,
            Material boardMat, Material buttonMat)
        {
            var panel = new GameObject("ColourPanel").transform;
            panel.SetParent(tub.transform, false);
            panel.SetPositionAndRotation(position, Quaternion.LookRotation(forward));

            int count = catalog.palette.Count;
            int columns = Mathf.Min(count, ButtonsPerRow);
            int rows = Mathf.CeilToInt(count / (float)ButtonsPerRow);
            var boardSize = new Vector3(columns * ButtonSpacing + 0.1f, rows * ButtonSpacing + 0.1f, 0.05f);
            Box(panel, "Board", new Vector3(0f, PanelBottomRow + (rows - 1) * ButtonSpacing * 0.5f, 0.025f), boardSize, boardMat);

            for (int i = 0; i < count; i++)
            {
                // Read from the front (looking against panel forward), the viewer's left is the panel's +x.
                float x = ((columns - 1) * 0.5f - i % ButtonsPerRow) * ButtonSpacing;
                float y = PanelBottomRow + (rows - 1 - i / ButtonsPerRow) * ButtonSpacing;
                GameObject go = Box(panel, "Colour " + i, new Vector3(x, y, 0.08f), new Vector3(ButtonSize, ButtonSize, 0.06f), buttonMat);
                var button = go.AddComponent<PaintColorButton>();
                Set(button, "tub", p => p.objectReferenceValue = tub);
                Set(button, "paletteIndex", p => p.intValue = i);
                Set(button, "interactableName", p => p.stringValue = PaintLogic.ColorName(catalog.palette[i]) + " paint");
                Set(button, "tooltipMessage", p => p.stringValue = "Press [E] to fill the tub");
            }
        }

        private static ParticleSystem BuildSplash(Transform parent, Material mat)
        {
            var go = new GameObject("Splash");
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // cone points up
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = system.main;
            main.duration = 0.3f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            main.gravityModifier = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });

            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 30f;
            shape.radius = 0.4f;

            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            return system;
        }

        private static GameObject Box(Transform parent, string name, Vector3 localPosition, Vector3 size, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static void Set(Object target, string field, System.Action<SerializedProperty> assign)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null) throw new System.InvalidOperationException($"Field '{field}' not found on {target.GetType().Name}");
            assign(p);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
