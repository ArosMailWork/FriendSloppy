// Npc feature: builds the NavMesh on the server from the physics colliders of the static scenery roots (no navigation package),
// when the first NPC needs it. Anything with a Rigidbody, a NetworkIdentity or a trigger is not a source. One per map.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace FriendSloppy.Features.Npc
{
    public class NpcNavMesh : MonoBehaviour
    {
        private const int Tries = 12;

        [SerializeField] private NpcSettings settings;
        [Tooltip("Static scenery: floors, walls, stair ramps, furniture.")]
        [SerializeField] private GameObject[] roots;

        public static NpcNavMesh Instance { get; private set; }

        private NavMeshData _data;
        private NavMeshDataInstance _instance;
        private NavMeshTriangulation _mesh;
        private float[] _areaSums;
        private NavMeshPath _path; // Unity does not allow creating it in a field initializer

        private void OnEnable()
        {
            _path ??= new NavMeshPath();
            Instance = this;
        }

        private void OnDisable()
        {
            if (Instance == this) Instance = null;
            if (_data == null) return;
            _instance.Remove();
            _data = null;
        }

        public void EnsureBuilt()
        {
            if (_data != null) return;

            var sources = new List<NavMeshBuildSource>();
            var found = new List<NavMeshBuildSource>();
            var bounds = new Bounds(transform.position, Vector3.one);
            foreach (GameObject root in roots)
            {
                if (!root) continue;
                NavMeshBuilder.CollectSources(root.transform, ~0, NavMeshCollectGeometry.PhysicsColliders, 0,
                    new List<NavMeshBuildMarkup>(), found);
                foreach (NavMeshBuildSource source in found)
                {
                    if (source.component is not Collider c || c.isTrigger || c.attachedRigidbody
                        || c.GetComponentInParent<Mirror.NetworkIdentity>()) continue;
                    sources.Add(source);
                    bounds.Encapsulate(c.bounds);
                }
            }

            bounds.Expand(4f);
            NavMeshBuildSettings build = NavMesh.GetSettingsByIndex(0);
            build.agentRadius = settings.navRadius;
            build.agentHeight = settings.navHeight;
            build.agentSlope = settings.navSlope;
            build.agentClimb = settings.navClimb;
            _data = NavMeshBuilder.BuildNavMeshData(build, sources, bounds, Vector3.zero, Quaternion.identity);
            _instance = NavMesh.AddNavMeshData(_data);

            _mesh = NavMesh.CalculateTriangulation();
            _areaSums = new float[_mesh.indices.Length / 3];
            float sum = 0f;
            for (int i = 0; i < _areaSums.Length; i++)
            {
                Vector3 a = Corner(i, 0);
                sum += Vector3.Cross(Corner(i, 1) - a, Corner(i, 2) - a).magnitude;
                _areaSums[i] = sum;
            }

            if (_areaSums.Length == 0) Debug.LogWarning("[Npc] Empty NavMesh: check the roots of NpcNavMesh.");
        }

        private Vector3 Corner(int triangle, int corner) => _mesh.vertices[_mesh.indices[triangle * 3 + corner]];

        public bool CanReach(Vector3 from, Vector3 to) =>
            NavMesh.CalculatePath(from, to, NavMesh.AllAreas, _path) && _path.status == NavMeshPathStatus.PathComplete;

        /// <summary>
        /// A reachable random point, evenly spread over the floor area: the first one at least minDistance from away,
        /// else the farthest one tried.
        /// </summary>
        public bool TryRandomPoint(Vector3 from, Vector3 away, float minDistance, out Vector3 point)
        {
            point = from;
            if (_areaSums == null || _areaSums.Length == 0) return false;

            float best = -1f;
            for (int i = 0; i < Tries; i++)
            {
                int t = System.Array.BinarySearch(_areaSums, Random.value * _areaSums[_areaSums.Length - 1]);
                t = Mathf.Min(t < 0 ? ~t : t, _areaSums.Length - 1);
                float u = Random.value, v = Random.value;
                if (u + v > 1f) { u = 1f - u; v = 1f - v; }
                Vector3 a = Corner(t, 0);
                Vector3 candidate = a + (Corner(t, 1) - a) * u + (Corner(t, 2) - a) * v;

                float distance = Vector3.Distance(away, candidate);
                if (distance <= best || !CanReach(from, candidate)) continue; // unreachable: table tops and the like
                best = distance;
                point = candidate;
                if (distance >= minDistance) break;
            }

            return best >= 0f;
        }
    }
}
