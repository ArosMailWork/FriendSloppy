// Purely local break effect: a few glass shards and splash drops that fly, land at the break height and vanish.
using UnityEngine;

namespace FriendSloppy.Features.Drunk
{
    internal sealed class BottleShards : MonoBehaviour
    {
        private const int Count = 14;
        private const float Life = 1.2f;     // seconds
        private const float Gravity = 9.81f;

        private readonly Transform[] _pieces = new Transform[Count];
        private readonly Vector3[] _velocities = new Vector3[Count];
        private float _floor;
        private float _age;

        public static void Spawn(Vector3 point, Material material)
        {
            var shards = new GameObject("BottleShards").AddComponent<BottleShards>();
            shards._floor = point.y;
            for (int i = 0; i < Count; i++)
            {
                GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(piece.GetComponent<Collider>());
                if (material) piece.GetComponent<MeshRenderer>().sharedMaterial = material;
                Transform t = piece.transform;
                t.SetParent(shards.transform, false);
                t.SetPositionAndRotation(point + Vector3.up * 0.03f, Random.rotation);
                t.localScale = i % 2 == 0 ? new Vector3(0.05f, 0.008f, 0.03f) : Vector3.one * 0.015f;
                shards._pieces[i] = t;
                Vector2 side = Random.insideUnitCircle * 1.4f;
                shards._velocities[i] = new Vector3(side.x, Random.Range(0.8f, 2.4f), side.y);
            }
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= Life)
            {
                Destroy(gameObject);
                return;
            }

            for (int i = 0; i < Count; i++)
            {
                Vector3 position = _pieces[i].position;
                if (position.y <= _floor && _velocities[i].y <= 0f) continue; // landed
                _velocities[i].y -= Gravity * Time.deltaTime;
                position += _velocities[i] * Time.deltaTime;
                position.y = Mathf.Max(position.y, _floor);
                _pieces[i].position = position;
            }
        }
    }
}
