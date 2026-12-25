// Turns the furniture and prop tables into objects. A new furniture kind or prop look is a data row plus, for
// furniture kinds only, one case in BuildFurniture.
using FriendSloppy.Features.Ritual;
using FriendSloppy.Samples.FPSTest.Editor;
using UnityEngine;

namespace FriendSloppy.Samples.Mansion.Editor
{
    public static partial class MansionSceneBuilder
    {
        private static readonly string[] BookColors = { "#8E2B2B", "#2B5E8E", "#3E7A45", "#C2A14A", "#6A3D7C" };

        private static void BuildFurniture()
        {
            Transform parent = Group("Furniture");
            foreach (Piece p in MansionFurniture.Pieces)
            {
                Box3 box = MansionGeometry.BoxOf(p);
                var centre = new Vector3(p.X, p.Bottom + p.H * 0.5f, p.Z);
                switch (p.Kind)
                {
                    case PieceKind.Table:
                        BuildTable(Child(parent, p.Name), p, centre);
                        break;
                    case PieceKind.Barrel:
                        Transform barrel = Child(parent, p.Name);
                        barrel.position = centre;
                        Visual(barrel, PrimitiveType.Cylinder, Vector3.zero, new Vector3(p.W, p.H, p.D), p.Color).isStatic = true;
                        barrel.gameObject.AddComponent<BoxCollider>().size = new Vector3(p.W, p.H, p.D);
                        barrel.gameObject.isStatic = true;
                        break;
                    case PieceKind.Shelf:
                        Solid(parent, p.Name, box, p.Color);
                        BuildBookSpines(parent, p);
                        break;
                    case PieceKind.Decor:
                        Object.DestroyImmediate(Solid(parent, p.Name, box, p.Color).GetComponent<Collider>());
                        break;
                    default:
                        Solid(parent, p.Name, box, p.Color);
                        break;
                }
            }
        }

        private static void BuildTable(Transform table, Piece p, Vector3 centre)
        {
            const float top = 0.1f, leg = 0.1f;
            table.position = centre;
            table.gameObject.isStatic = true;
            table.gameObject.AddComponent<BoxCollider>().size = new Vector3(p.W, p.H, p.D);
            Visual(table, PrimitiveType.Cube, new Vector3(0f, (p.H - top) * 0.5f, 0f), new Vector3(p.W, top, p.D), p.Color).isStatic = true;
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Visual(table, PrimitiveType.Cube, new Vector3(x * (p.W * 0.5f - leg), -top * 0.5f, z * (p.D * 0.5f - leg)),
                    new Vector3(leg, p.H - top, leg), p.Color).isStatic = true;
        }

        /// <summary>Rows of coloured spines just proud of both long faces (no colliders).</summary>
        private static void BuildBookSpines(Transform parent, Piece p)
        {
            bool alongX = p.W > p.D;
            float length = alongX ? p.W : p.D, depth = alongX ? p.D : p.W;
            int count = Mathf.FloorToInt((length - 0.2f) / 0.2f);
            for (int side = -1; side <= 1; side += 2)
            for (int row = 0; row < 4; row++)
            for (int i = 0; i < count; i++)
            {
                float along = -length * 0.5f + 0.2f + i * 0.2f, across = side * (depth * 0.5f + 0.01f);
                float y = p.Bottom + 0.35f + row * 0.6f;
                Vector3 at = alongX ? new Vector3(p.X + along, y, p.Z + across) : new Vector3(p.X + across, y, p.Z + along);
                Vector3 size = alongX ? new Vector3(0.16f, 0.42f, 0.02f) : new Vector3(0.02f, 0.42f, 0.16f);
                Visual(parent, PrimitiveType.Cube, at, size, BookColors[(i + row * 2) % BookColors.Length]).isStatic = true;
            }
        }

        private static void BuildProps()
        {
            Transform parent = Group("Props");
            foreach (Prop p in MansionProps.Props)
            {
                PropKind kind = p.Kind;
                var size = new Vector3(kind.W, kind.H, kind.D);
                var go = new GameObject(p.Name);
                go.transform.SetParent(parent, false);
                go.transform.position = new Vector3(p.X, MansionGeometry.SurfaceY(p.Room, p.X, p.Z) + kind.H * 0.5f + 0.01f, p.Z);
                go.AddComponent<BoxCollider>().size = size;

                // Item tweens a child called "Model" to scale 1, so hand items keep their parts under it.
                Transform model = kind.Heavy ? go.transform : Child(go.transform, "Model");
                foreach (Part part in kind.Parts)
                    Visual(model, part.Round ? PrimitiveType.Cylinder : PrimitiveType.Cube,
                        Vector3.Scale(new Vector3(part.X, part.Y, part.Z), size),
                        Vector3.Scale(new Vector3(part.W, part.H, part.D), size), part.Color ?? kind.Color);

                go.AddComponent<ManaValue>().mana = kind.Mana;
                if (kind.Heavy) FPSTestSceneBuilder.AddCarryProp(go, kind.Mass);
                else FPSTestSceneBuilder.AddHandItem(go, kind.Mass, p.Name, Vector3.Scale(new Vector3(-0.35f, -0.3f, -0.5f), size));
            }
        }
    }
}
