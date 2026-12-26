// Shadows only near the player: the few lamps closest to the camera, in its room or the rooms next to it, cast
// shadows and fade in and out. How many comes from the graphics setting "Lamp shadows". Lamps come from the builder.
using System;
using System.Collections.Generic;
using FriendSloppy.Settings;
using UnityEngine;

namespace FriendSloppy.Samples.Mansion
{
    [RequireComponent(typeof(RoomLights))]
    public class NearLampShadows : MonoBehaviour
    {
        private const float FadeSeconds = 0.3f;    // a shadow appears and disappears over this time
        private const float KeepBonus = 1.5f;      // metres: a casting lamp stays until another is this much nearer

        [SerializeField] private Light[] lamps = Array.Empty<Light>();
        [SerializeField] private int[] lampRooms = Array.Empty<int>(); // room of each lamp, index into RoomLights.Rooms

        private RoomLights _rooms;
        private float[] _strength, _distance;
        private bool[] _eligible, _wanted;
        private readonly List<int> _picked = new List<int>();

        public void Configure(Light[] sceneLamps, int[] rooms)
        {
            lamps = sceneLamps;
            lampRooms = rooms;
        }

        /// <summary>The <paramref name="count"/> nearest eligible lamps; casting ones count as <see cref="KeepBonus"/>
        /// nearer, so two lamps at about the same distance do not take turns.</summary>
        public static void Pick(IReadOnlyList<float> distance, IReadOnlyList<bool> eligible, IReadOnlyList<float> strength,
            int count, List<int> picked)
        {
            picked.Clear();
            float Score(int i) => distance[i] - (strength[i] > 0f ? KeepBonus : 0f);
            for (int i = 0; i < distance.Count; i++)
            {
                if (!eligible[i]) continue;
                int at = picked.Count;
                while (at > 0 && Score(i) < Score(picked[at - 1])) at--;
                if (at >= count) continue;
                picked.Insert(at, i);
                if (picked.Count > count) picked.RemoveAt(count);
            }
        }

        /// <summary>One frame of fading. At most <paramref name="count"/> lamps cast at any time: a new one waits until
        /// a leaving one has faded out, which also bounds the size of the shadow atlas.</summary>
        public static void Fade(float[] strength, IReadOnlyList<bool> wanted, int count, float step)
        {
            int casting = 0;
            for (int i = 0; i < strength.Length; i++)
            {
                if (strength[i] <= 0f) continue;
                strength[i] = Mathf.Clamp01(strength[i] + (wanted[i] ? step : -step));
                if (strength[i] > 0f) casting++;
            }

            for (int i = 0; i < strength.Length && casting < count; i++)
                if (wanted[i] && strength[i] <= 0f && step > 0f)
                {
                    strength[i] = Mathf.Min(1f, step);
                    casting++;
                }
        }

        private void Awake()
        {
            _rooms = GetComponent<RoomLights>();
            _strength = new float[lamps.Length];
            _distance = new float[lamps.Length];
            _eligible = new bool[lamps.Length];
            _wanted = new bool[lamps.Length];
        }

        private void LateUpdate()
        {
            Camera view = Camera.main;
            if (view == null) return;

            Vector3 eye = view.transform.position;
            int room = RoomLights.RoomAt(_rooms.Rooms, eye);
            for (int i = 0; i < lamps.Length; i++)
            {
                _distance[i] = Vector3.Distance(eye, lamps[i].transform.position);
                _eligible[i] = room < 0 || lampRooms[i] == room || Array.IndexOf(_rooms.Rooms[room].neighbours, lampRooms[i]) >= 0;
                _wanted[i] = false;
            }

            int count = GraphicsSettingsGroup.LampShadows;
            Pick(_distance, _eligible, _strength, count, _picked);
            foreach (int i in _picked) _wanted[i] = true;
            Fade(_strength, _wanted, count, Time.unscaledDeltaTime / FadeSeconds);

            for (int i = 0; i < lamps.Length; i++)
            {
                LightShadows shadows = _strength[i] > 0f ? LightShadows.Soft : LightShadows.None;
                if (lamps[i].shadows != shadows) lamps[i].shadows = shadows;
                if (shadows != LightShadows.None) lamps[i].shadowStrength = _strength[i];
            }
        }
    }
}
