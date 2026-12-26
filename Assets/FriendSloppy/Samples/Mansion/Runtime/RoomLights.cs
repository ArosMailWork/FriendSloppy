// Keeps lamps behind walls: everything that moves (players, NPCs, props, held items) takes the light layer mask of the
// room it stands in. Scenery already has its mask from the scene builder, which also fills in the data here.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace FriendSloppy.Samples.Mansion
{
    [Serializable]
    public struct RoomArea
    {
        public Bounds bounds;      // the room with its floor and ceiling
        public uint mask;          // rendering layers of the lamps that may light it
        public int[] neighbours;   // rooms behind its doors
    }

    public class RoomLights : MonoBehaviour
    {
        private const float CheckSeconds = 0.2f; // how often moving things look up their room
        private const float ScanSeconds = 0.5f;  // how often newly spawned renderers are picked up
        private const uint Outside = uint.MaxValue; // outside every room: lit by every lamp

        [SerializeField] private RoomArea[] rooms = Array.Empty<RoomArea>();
        [SerializeField] private Renderer[] scenery = Array.Empty<Renderer>(); // masked at build time, never touched

        private sealed class Moving
        {
            public Renderer Renderer;
            public uint Original, Current;
        }

        private readonly List<Moving> _moving = new List<Moving>();
        private readonly HashSet<Renderer> _known = new HashSet<Renderer>();
        private float _nextCheck, _nextScan;

        public IReadOnlyList<RoomArea> Rooms => rooms;

        public void Configure(RoomArea[] areas, Renderer[] fixedRenderers)
        {
            rooms = areas;
            scenery = fixedRenderers;
        }

        /// <summary>Index of the room holding the point, -1 outside all of them.</summary>
        public static int RoomAt(IReadOnlyList<RoomArea> areas, Vector3 point)
        {
            for (int i = 0; i < areas.Count; i++)
                if (areas[i].bounds.Contains(point)) return i;
            return -1;
        }

        private void Awake()
        {
            foreach (Renderer r in scenery) _known.Add(r);
        }

        private void LateUpdate()
        {
            float now = Time.unscaledTime;
            if (now >= _nextScan)
            {
                _nextScan = now + ScanSeconds;
                Scan();
                _nextCheck = 0f; // place the new ones at once
            }

            if (now < _nextCheck) return;

            _nextCheck = now + CheckSeconds;
            for (int i = _moving.Count - 1; i >= 0; i--)
            {
                Moving m = _moving[i];
                if (m.Renderer == null)
                {
                    _moving.RemoveAt(i);
                    continue;
                }

                int room = RoomAt(rooms, m.Renderer.bounds.center);
                uint mask = room < 0 ? Outside : rooms[room].mask;
                if (mask == m.Current) continue;

                m.Current = mask;
                m.Renderer.renderingLayerMask = mask;
            }
        }

        private void Scan()
        {
            foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (_known.Add(r))
                    _moving.Add(new Moving { Renderer = r, Original = r.renderingLayerMask, Current = r.renderingLayerMask });
        }

        // Players and held items travel to other maps: give them their own mask back.
        private void OnDisable()
        {
            foreach (Moving m in _moving)
                if (m.Renderer != null) m.Renderer.renderingLayerMask = m.Original;
            _moving.Clear();
            _known.Clear();
            foreach (Renderer r in scenery) _known.Add(r);
            _nextScan = 0f;
        }
    }
}
