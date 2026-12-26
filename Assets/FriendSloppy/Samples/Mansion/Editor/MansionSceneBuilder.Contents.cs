// Turns the furniture and prop tables into objects. A new furniture kind or prop look is a data row plus, for
// furniture kinds only, one case in BuildFurniture. Decor rows (MansionDecor) become one mesh per colour.
using System.Collections.Generic;
using System.Linq;
using FriendSloppy.Features.Ritual;
using FriendSloppy.Samples.FPSTest.Editor;
using UnityEngine;
using UnityEngine.Rendering;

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
                        MarkStatic(Visual(barrel, PrimitiveType.Cylinder, Vector3.zero, new Vector3(p.W, p.H, p.D), p.Color));
                        barrel.gameObject.AddComponent<BoxCollider>().size = new Vector3(p.W, p.H, p.D);
                        MarkStatic(barrel.gameObject);
                        break;
                    case PieceKind.Shelf:
                        Solid(parent, p.Name, box, p.Color); // its books are added by BuildDecor
                        break;
                    case PieceKind.Decor:
                        Object.DestroyImmediate(Solid(parent, p.Name, box, p.Color).GetComponent<Collider>());
                        break;
                    default:
                        Solid(parent, p.Name, box, p.Color);
                        break;
                }
            }

            BuildDecor();
        }

        /// <summary>Merges the decor parts into one static mesh per room and colour under "Decor" (a room has its own light
        /// layers); the scene file keeps the meshes.</summary>
        private static void BuildDecor()
        {
            // The turned rails replace the plain cubes of the gallery railings; their colliders stay.
            foreach (Transform rail in GameObject.Find("Railings").transform)
                if (rail.name == "Rail")
                for (int i = rail.childCount - 1; i >= 0; i--)
                    Object.DestroyImmediate(rail.GetChild(i).gameObject);

            var meshes = new Dictionary<(string room, string color, bool noShadow), (List<Vector3> vertices, List<int> triangles)>();
            foreach (DecorPart part in MansionDecor.Parts().Concat(BookSpines()))
            {
                var key = (part.Room, part.Color, part.NoShadow);
                if (!meshes.TryGetValue(key, out var data)) meshes[key] = data = (new List<Vector3>(), new List<int>());
                if (part.Profile == null) AddBox(data.vertices, data.triangles, part);
                else AddTurned(data.vertices, data.triangles, part);
            }

            Transform parent = Group("Decor");
            foreach (var ((room, color, noShadow), data) in meshes)
            {
                var mesh = new Mesh { name = "Decor " + room + " " + color + (noShadow ? " no shadow" : "") };
                if (data.vertices.Count > ushort.MaxValue) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(data.vertices);
                mesh.SetTriangles(data.triangles, 0);
                mesh.RecalculateNormals(); // no shared vertices between faces: flat shading
                mesh.RecalculateBounds();

                Transform t = Child(parent, mesh.name);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = t.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = Mat(color);
                if (noShadow) renderer.shadowCastingMode = ShadowCastingMode.Off;
                MarkStatic(t.gameObject);
            }
        }

        private static void AddBox(List<Vector3> vertices, List<int> triangles, DecorPart part)
        {
            Box3 b = part.Box;
            Vector3 P(int x, int y, int z) =>
                new Vector3(x == 0 ? b.X0 : b.X1, (y == 0 ? b.Y0 : b.Y1) + z * part.Rise, z == 0 ? b.Z0 : b.Z1);

            // Each face clockwise as seen from outside.
            AddFace(vertices, triangles, P(0, 0, 0), P(0, 1, 0), P(1, 1, 0), P(1, 0, 0)); // -z
            AddFace(vertices, triangles, P(1, 0, 1), P(1, 1, 1), P(0, 1, 1), P(0, 0, 1)); // +z
            AddFace(vertices, triangles, P(0, 0, 1), P(0, 1, 1), P(0, 1, 0), P(0, 0, 0)); // -x
            AddFace(vertices, triangles, P(1, 0, 0), P(1, 1, 0), P(1, 1, 1), P(1, 0, 1)); // +x
            AddFace(vertices, triangles, P(0, 1, 0), P(0, 1, 1), P(1, 1, 1), P(1, 1, 0)); // top
            AddFace(vertices, triangles, P(0, 0, 1), P(0, 0, 0), P(1, 0, 0), P(1, 0, 1)); // bottom
        }

        private static void AddFace(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int n = vertices.Count;
            vertices.AddRange(new[] { a, b, c, d });
            triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
        }

        /// <summary>Spins the (radius, height) profile of a part around its vertical axis.</summary>
        private static void AddTurned(List<Vector3> vertices, List<int> triangles, DecorPart part)
        {
            Box3 b = part.Box;
            var centre = new Vector3((b.X0 + b.X1) * 0.5f, b.Y0, (b.Z0 + b.Z1) * 0.5f);
            float radius = (b.X1 - b.X0) * 0.5f, height = b.Y1 - b.Y0;
            Vector3 P(int point, int side)
            {
                float angle = 2f * Mathf.PI * side / part.Sides, r = part.Profile[point * 2] * radius;
                return centre + new Vector3(r * Mathf.Cos(angle), part.Profile[point * 2 + 1] * height, r * Mathf.Sin(angle));
            }

            for (int i = 0; i + 1 < part.Profile.Length / 2; i++)
            for (int k = 0; k < part.Sides; k++)
            {
                // A point on the axis makes one half of the quad empty: leave that triangle out.
                if (part.Profile[i * 2 + 2] > 0f) AddTriangle(vertices, triangles, P(i, k), P(i + 1, k), P(i + 1, k + 1));
                if (part.Profile[i * 2] > 0f) AddTriangle(vertices, triangles, P(i, k), P(i + 1, k + 1), P(i, k + 1));
            }
        }

        private static void AddTriangle(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c)
        {
            int n = vertices.Count;
            vertices.AddRange(new[] { a, b, c });
            triangles.AddRange(new[] { n, n + 1, n + 2 });
        }

        private static void BuildTable(Transform table, Piece p, Vector3 centre)
        {
            const float top = 0.1f, leg = 0.1f;
            table.position = centre;
            MarkStatic(table.gameObject);
            table.gameObject.AddComponent<BoxCollider>().size = new Vector3(p.W, p.H, p.D);
            MarkStatic(Visual(table, PrimitiveType.Cube, new Vector3(0f, (p.H - top) * 0.5f, 0f), new Vector3(p.W, top, p.D), p.Color));
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                MarkStatic(Visual(table, PrimitiveType.Cube, new Vector3(x * (p.W * 0.5f - leg), -top * 0.5f, z * (p.D * 0.5f - leg)),
                    new Vector3(leg, p.H - top, leg), p.Color));
        }

        /// <summary>Rows of coloured spines just proud of both long faces of every shelf. Built as decor parts, so hundreds
        /// of books end up in a few meshes per room.</summary>
        private static IEnumerable<DecorPart> BookSpines()
        {
            foreach (Piece p in MansionFurniture.Pieces)
            {
                if (p.Kind != PieceKind.Shelf) continue;

                bool alongX = p.W > p.D;
                float length = alongX ? p.W : p.D, depth = alongX ? p.D : p.W;
                int count = Mathf.FloorToInt((length - 0.2f) / 0.2f);
                for (int side = -1; side <= 1; side += 2)
                for (int row = 0; row < 4; row++)
                for (int i = 0; i < count; i++)
                {
                    float along = -length * 0.5f + 0.2f + i * 0.2f, across = side * (depth * 0.5f + 0.01f);
                    float x = alongX ? p.X + along : p.X + across, z = alongX ? p.Z + across : p.Z + along;
                    yield return new DecorPart
                    {
                        Room = p.Room,
                        Color = BookColors[(i + row * 2) % BookColors.Length],
                        Box = Box3.At(x, p.Bottom + 0.35f + row * 0.6f - 0.21f, z, alongX ? 0.16f : 0.02f, 0.42f, alongX ? 0.02f : 0.16f),
                        NoShadow = true, // 2 cm proud of the shelf: its shadow would not show
                    };
                }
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

                foreach (Part part in kind.Parts)
                    Visual(go.transform, part.Round ? PrimitiveType.Cylinder : PrimitiveType.Cube,
                        Vector3.Scale(new Vector3(part.X, part.Y, part.Z), size),
                        Vector3.Scale(new Vector3(part.W, part.H, part.D), size), part.Color ?? kind.Color);

                FPSTestSceneBuilder.AddCarryProp(go, kind.Mass);
                go.AddComponent<ManaValue>().mana = kind.Mana; // a NetworkBehaviour: after the NetworkIdentity
            }
        }
    }
}
