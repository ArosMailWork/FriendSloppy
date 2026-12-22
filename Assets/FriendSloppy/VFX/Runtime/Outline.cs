using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FriendSloppy.VFX
{
    /// <summary>
    /// Mesh outline via two extra materials loaded from Resources ("Materials/OutlineMask", "Materials/OutlineFill").
    /// Meshes are never modified in place: an outline-ready copy is cached per source mesh (risk #12 fix).
    /// </summary>
    public class Outline : MonoBehaviour
    {
        public enum Mode
        {
            OutlineAll,
            OutlineVisible,
            OutlineHidden,
            OutlineAndSilhouette,
            SilhouetteOnly
        }

        [Serializable]
        private class ListVector3
        {
            public List<Vector3> data;
        }

        // Source mesh asset -> outline-ready copy (smooth normals in UV3 + extra submesh). The original asset is
        // NEVER modified; each source mesh is processed once and the copy is shared by every Outline using it.
        private static readonly Dictionary<Mesh, Mesh> outlineMeshes = new Dictionary<Mesh, Mesh>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => outlineMeshes.Clear();

        [SerializeField] private Mode outlineMode;
        [SerializeField] private Color outlineColor = Color.white;
        [SerializeField] [Range(0f, 10f)] private float outlineWidth = 2f;

        [Header("Optional")]
        [SerializeField]
        [Tooltip("Precompute enabled: Per-vertex calculations are performed in the editor and serialized with the object. Precompute disabled: Per-vertex calculations are performed at runtime in Awake(). This may cause a pause for large meshes.")]
        private bool precomputeOutline;

        [SerializeField] [HideInInspector] private List<Mesh> bakeKeys = new List<Mesh>();
        [SerializeField] [HideInInspector] private List<ListVector3> bakeValues = new List<ListVector3>();

        private Renderer[] renderers;
        private Material outlineMaskMaterial;
        private Material outlineFillMaterial;
        private bool needsUpdate;

        public Mode OutlineMode
        {
            get => outlineMode;
            set
            {
                outlineMode = value;
                needsUpdate = true;
            }
        }

        public Color OutlineColor
        {
            get => outlineColor;
            set
            {
                outlineColor = value;
                needsUpdate = true;
            }
        }

        public float OutlineWidth
        {
            get => outlineWidth;
            set
            {
                outlineWidth = value;
                needsUpdate = true;
            }
        }

        private void Awake()
        {
            CacheRenderers();
            outlineMaskMaterial = Instantiate(Resources.Load<Material>("Materials/OutlineMask"));
            outlineFillMaterial = Instantiate(Resources.Load<Material>("Materials/OutlineFill"));
            outlineMaskMaterial.name = "OutlineMask (Instance)";
            outlineFillMaterial.name = "OutlineFill (Instance)";
            LoadSmoothNormals();
            needsUpdate = true;
        }

        public void CacheRenderers()
        {
            int disableOutlineLayer = LayerMask.NameToLayer("DisableOutline");
            renderers = GetComponentsInChildren<Renderer>()
                .Where(r => r.gameObject.layer != disableOutlineLayer)
                .ToArray();
        }

        private void OnEnable()
        {
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null) continue;

                List<Material> materials = renderer.sharedMaterials.ToList();
                materials.Add(outlineMaskMaterial);
                materials.Add(outlineFillMaterial);
                renderer.materials = materials.ToArray();
            }
        }

        private void OnValidate()
        {
            needsUpdate = true;
            if ((!precomputeOutline && bakeKeys.Count != 0) || bakeKeys.Count != bakeValues.Count)
            {
                bakeKeys.Clear();
                bakeValues.Clear();
            }

            if (precomputeOutline && bakeKeys.Count == 0 && !Application.isPlaying)
            {
                Bake();
            }
        }

        private void Update()
        {
            if (!needsUpdate) return;

            needsUpdate = false;
            UpdateMaterialProperties();
        }

        private void OnDisable()
        {
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null) continue;

                List<Material> materials = renderer.sharedMaterials.ToList();
                materials.Remove(outlineMaskMaterial);
                materials.Remove(outlineFillMaterial);
                renderer.materials = materials.ToArray();
            }
        }

        private void OnDestroy()
        {
            Destroy(outlineMaskMaterial);
            Destroy(outlineFillMaterial);
        }

        private void Bake()
        {
            HashSet<Mesh> bakedMeshes = new HashSet<Mesh>();
            foreach (MeshFilter meshFilter in GetComponentsInChildren<MeshFilter>())
            {
                if (!bakedMeshes.Add(meshFilter.sharedMesh)) continue;

                List<Vector3> smoothNormals = SmoothNormals(meshFilter.sharedMesh);
                bakeKeys.Add(meshFilter.sharedMesh);
                bakeValues.Add(new ListVector3 { data = smoothNormals });
            }
        }

        private void LoadSmoothNormals()
        {
            foreach (MeshFilter meshFilter in GetComponentsInChildren<MeshFilter>())
            {
                Mesh source = meshFilter.sharedMesh;
                if (source == null) continue;

                Renderer renderer = meshFilter.GetComponent<Renderer>();
                meshFilter.sharedMesh = GetOutlineMesh(source, renderer != null ? renderer.sharedMaterials : null, false);
            }

            foreach (SkinnedMeshRenderer skinnedMeshRenderer in GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                Mesh source = skinnedMeshRenderer.sharedMesh;
                if (source == null) continue;

                skinnedMeshRenderer.sharedMesh = GetOutlineMesh(source, skinnedMeshRenderer.sharedMaterials, true);
            }
        }

        private Mesh GetOutlineMesh(Mesh source, Material[] materials, bool skinned)
        {
            if (outlineMeshes.TryGetValue(source, out Mesh cached) && cached != null) return cached;

            Mesh copy = Instantiate(source);
            copy.name = source.name + " (Outline)";

            if (skinned)
            {
                copy.uv4 = new Vector2[copy.vertexCount];
            }
            else
            {
                int index = bakeKeys.IndexOf(source);
                copy.SetUVs(3, index >= 0 ? bakeValues[index].data : SmoothNormals(source));
            }

            if (materials != null) CombineSubmeshes(copy, materials);

            outlineMeshes[source] = copy;
            return copy;
        }

        private List<Vector3> SmoothNormals(Mesh mesh)
        {
            IEnumerable<IGrouping<Vector3, KeyValuePair<Vector3, int>>> groups = mesh.vertices
                .Select((vertex, index) => new KeyValuePair<Vector3, int>(vertex, index))
                .GroupBy(pair => pair.Key);

            List<Vector3> normals = new List<Vector3>(mesh.normals);
            foreach (IGrouping<Vector3, KeyValuePair<Vector3, int>> group in groups)
            {
                if (group.Count() == 1) continue;

                Vector3 smoothNormal = Vector3.zero;
                foreach (KeyValuePair<Vector3, int> entry in group)
                {
                    smoothNormal += normals[entry.Value];
                }

                smoothNormal.Normalize();
                foreach (KeyValuePair<Vector3, int> entry in group)
                {
                    normals[entry.Value] = smoothNormal;
                }
            }

            return normals;
        }

        private void CombineSubmeshes(Mesh mesh, Material[] materials)
        {
            if (mesh.subMeshCount == 1 || mesh.subMeshCount > materials.Length) return;

            int subMeshCount = mesh.subMeshCount;
            mesh.subMeshCount = subMeshCount + 1;
            mesh.SetTriangles(mesh.triangles, mesh.subMeshCount - 1);
        }

        private void UpdateMaterialProperties()
        {
            outlineFillMaterial.SetColor("_OutlineColor", outlineColor);

            switch (outlineMode)
            {
                case Mode.OutlineAll:
                    outlineMaskMaterial.SetFloat("_ZTest", 8f);
                    outlineFillMaterial.SetFloat("_ZTest", 8f);
                    outlineFillMaterial.SetFloat("_OutlineWidth", outlineWidth);
                    break;
                case Mode.OutlineVisible:
                    outlineMaskMaterial.SetFloat("_ZTest", 8f);
                    outlineFillMaterial.SetFloat("_ZTest", 4f);
                    outlineFillMaterial.SetFloat("_OutlineWidth", outlineWidth);
                    break;
                case Mode.OutlineHidden:
                    outlineMaskMaterial.SetFloat("_ZTest", 8f);
                    outlineFillMaterial.SetFloat("_ZTest", 5f);
                    outlineFillMaterial.SetFloat("_OutlineWidth", outlineWidth);
                    break;
                case Mode.OutlineAndSilhouette:
                    outlineMaskMaterial.SetFloat("_ZTest", 4f);
                    outlineFillMaterial.SetFloat("_ZTest", 8f);
                    outlineFillMaterial.SetFloat("_OutlineWidth", outlineWidth);
                    break;
                case Mode.SilhouetteOnly:
                    outlineMaskMaterial.SetFloat("_ZTest", 4f);
                    outlineFillMaterial.SetFloat("_ZTest", 5f);
                    outlineFillMaterial.SetFloat("_OutlineWidth", 0f);
                    break;
            }
        }
    }
}
