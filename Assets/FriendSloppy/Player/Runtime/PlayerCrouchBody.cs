// Shortens the player's capsule collider and body mesh while crouched (feet stay put). PlayerController drives it through
// SetDrop on every copy; other features read IBodyCrouch.CrouchDrop. Remove the component to keep a full-height body.
using FriendSloppy.PlayerFeatures;
using UnityEngine;

namespace FriendSloppy.Player
{
    [RequireComponent(typeof(CapsuleCollider))]
    public class PlayerCrouchBody : MonoBehaviour, IBodyCrouch
    {
        [SerializeField] private MeshFilter bodyMesh; // Unity capsule (straight part y -0.5..0.5), scaled by its transform

        private const float MeshLow = -0.5f, MeshHigh = 0.5f;

        private CapsuleCollider _capsule;
        private float _standHeight;
        private Vector3 _standCenter;
        private Mesh _mesh; // this player's own copy, destroyed with the player
        private Vector3[] _standVertices, _vertices;

        public float CrouchDrop { get; private set; }

        private void Awake() => Cache();

        private void Cache()
        {
            if (_capsule != null) return;

            _capsule = GetComponent<CapsuleCollider>();
            _standHeight = _capsule.height;
            _standCenter = _capsule.center;
        }

        public void SetDrop(float drop)
        {
            Cache();
            drop = CrouchShape.ClampDrop(drop, _standHeight, _capsule.radius);
            if (Mathf.Approximately(drop, CrouchDrop)) return;

            CrouchDrop = drop;
            _capsule.height = _standHeight - drop;
            _capsule.center = _standCenter - Vector3.up * (drop * 0.5f);
            ShapeMesh(drop);
        }

        /// <summary>World space segment the top of the capsule sweeps when standing up from the current shape.</summary>
        public void GetHeadroom(out Vector3 from, out Vector3 to, out float radius)
        {
            Cache();
            float top = _standCenter.y + _standHeight * 0.5f - _capsule.radius;
            from = transform.TransformPoint(new Vector3(_standCenter.x, top - CrouchDrop, _standCenter.z));
            to = transform.TransformPoint(new Vector3(_standCenter.x, top, _standCenter.z));
            radius = _capsule.radius;
        }

        private void ShapeMesh(float drop)
        {
            if (bodyMesh == null) return;

            if (_mesh == null)
            {
                _mesh = Instantiate(bodyMesh.sharedMesh);
                _standVertices = _mesh.vertices;
                _vertices = _mesh.vertices;
                bodyMesh.sharedMesh = _mesh;
            }

            float meshDrop = drop / bodyMesh.transform.localScale.y;
            for (int i = 0; i < _vertices.Length; i++)
                _vertices[i].y = CrouchShape.Shift(_standVertices[i].y, MeshLow, MeshHigh, meshDrop);
            _mesh.vertices = _vertices;
            _mesh.RecalculateBounds();
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
        }
    }
}
