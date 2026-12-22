// Grab beam: one per holder of a prop, created/destroyed by Grabbable on every copy (host, clients, remote holders alike).
// A cubic Bezier from the holder's hand to the anchor on the prop. Its two inner control points follow the straight line with a
// critically damped spring (SmoothDamp, frame-rate independent) so the beam lags like a soft hose when the camera or prop moves,
// plus a gravity sag that grows with how loaded the holders are. Strain (prop too heavy / stretched) adds jitter, faster pulses
// and a warning color. Look + running light: Resources/GrabBeam.mat (shader FriendSloppy/GrabBeam).
// To extend: tweak the Style fields (per prop, on Grabbable) or the strain rule in ComputeStrain.
using System;
using UnityEngine;

namespace FriendSloppy.Features.Grab
{
    [RequireComponent(typeof(LineRenderer))]
    public class GrabBeam : MonoBehaviour
    {
        /// <summary>Look and feel; serialized on Grabbable ("Beam") so each prop can tune it.</summary>
        [Serializable]
        public class Style
        {
            [Tooltip("Beam width at the hand in meters.")]
            public float width = 0.03f;
            [Tooltip("Width at the object as a fraction of the width at the hand.")]
            public float endWidthScale = 0.55f;
            [Tooltip("Where the beam starts, relative to the holder's view point (right, up, forward) in meters: roughly the right hand.")]
            public Vector3 originOffset = new Vector3(0.25f, -0.25f, 0.35f);
            [Tooltip("Gravity sag in the middle as a fraction of the beam length when the holders are at full load (prop mass = lift capacity).")]
            public float sag = 0.08f;
            [Tooltip("How far the control points are pushed along the holder's view direction, as a fraction of the beam length (bend toward the pull).")]
            public float pull = 0.12f;
            [Tooltip("Spring lag in seconds of the control point near the hand (smaller = stiffer).")]
            public float handLag = 0.07f;
            [Tooltip("Spring lag in seconds of the control point near the object (bigger = floppier tail).")]
            public float objectLag = 0.16f;
            [Tooltip("Jitter size in meters at full strain.")]
            public float strainJitter = 0.05f;
            [Tooltip("Pulse speed multiplier at full strain.")]
            public float strainPulseBoost = 3f;
        }

        private const int Segments = 28;               // points along the beam
        private const float StrainSmoothTime = 0.2f;   // seconds to blend strain in/out
        private const float JitterFrequency = 18f;     // noise speed of the strain jitter
        private const float StretchStart = 0.6f;       // fraction of break distance where stretching starts to count as strain

        private static readonly int PhaseId = Shader.PropertyToID("_Phase");
        private static readonly int StrainId = Shader.PropertyToID("_Strain");
        private static readonly int PulseSpeedId = Shader.PropertyToID("_PulseSpeed");
        private static Material _defaultMaterial;

        private Grabbable _prop;
        private Transform _viewPoint;
        private Vector3 _anchorLocal;
        private Style _style;
        private LineRenderer _line;
        private MaterialPropertyBlock _block;
        private Vector3 _c1, _c1Vel, _c2, _c2Vel;
        private bool _hasState;
        private float _strain, _strainVel, _phase;
        private readonly Vector3[] _points = new Vector3[Segments];

        /// <summary>Creates a beam under the prop for one holder.</summary>
        public static GrabBeam Create(Grabbable prop, Transform viewPoint, Vector3 anchorLocal, Style style)
        {
            var go = new GameObject("GrabBeam");
            go.transform.SetParent(prop.transform, false);
            var beam = go.AddComponent<GrabBeam>();
            beam._prop = prop;
            beam._viewPoint = viewPoint;
            beam._anchorLocal = anchorLocal;
            beam._style = style ?? new Style();
            beam.Setup();
            return beam;
        }

        private void Setup()
        {
            if (_defaultMaterial == null)
            {
                _defaultMaterial = Resources.Load<Material>("GrabBeam");
                if (_defaultMaterial == null) _defaultMaterial = new Material(Shader.Find("Sprites/Default")); // beam asset missing: plain fallback
            }
            _line = GetComponent<LineRenderer>();
            _line.useWorldSpace = true;
            _line.positionCount = Segments;
            _line.textureMode = LineTextureMode.Stretch;   // uv.x along the beam for the pulse shader
            _line.numCapVertices = 2;
            _line.widthMultiplier = _style.width;
            _line.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, _style.endWidthScale));
            _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _line.receiveShadows = false;
            _line.sharedMaterial = _defaultMaterial;
            _block = new MaterialPropertyBlock();
        }

        private void LateUpdate()
        {
            if (_prop == null || _viewPoint == null) return;
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);

            Vector3 start = _viewPoint.TransformPoint(_style.originOffset);
            Vector3 end = _prop.transform.TransformPoint(_anchorLocal);
            Vector3 along = end - start;
            float length = along.magnitude;

            UpdateStrain(start, end, dt);

            // Where the control points would sit without inertia: on the line at 1/3 and 2/3, pushed along the view and sagged by load.
            float load = _prop.Body.mass / Mathf.Max(_prop.LiftCapacity, 0.01f);
            Vector3 offset = _viewPoint.forward * (length * _style.pull) + Vector3.down * (length * _style.sag * Mathf.Clamp(load, 0.1f, 2f));
            Vector3 target1 = start + along / 3f + offset;
            Vector3 target2 = start + along * (2f / 3f) + offset;

            if (!_hasState || (_c2 - target2).sqrMagnitude > (length + 1f) * (length + 1f)) // first frame or teleport: no lag
            {
                _c1 = target1; _c2 = target2; _c1Vel = _c2Vel = Vector3.zero; _hasState = true;
            }
            _c1 = Vector3.SmoothDamp(_c1, target1, ref _c1Vel, Mathf.Max(_style.handLag, 0.001f), Mathf.Infinity, dt);
            _c2 = Vector3.SmoothDamp(_c2, target2, ref _c2Vel, Mathf.Max(_style.objectLag, 0.001f), Mathf.Infinity, dt);

            // Two directions across the beam for the jitter.
            Vector3 dir = length > 0.0001f ? along / length : Vector3.forward;
            Vector3 side = Vector3.Cross(dir, Vector3.up);
            if (side.sqrMagnitude < 0.0001f) side = Vector3.Cross(dir, Vector3.right);
            side.Normalize();
            Vector3 up = Vector3.Cross(side, dir);
            float jitter = _style.strainJitter * _strain;
            float time = Time.time * JitterFrequency;

            for (int i = 0; i < Segments; i++)
            {
                float t = i / (Segments - 1f);
                Vector3 p = Bezier(start, _c1, _c2, end, t);
                if (jitter > 0f)
                {
                    float envelope = Mathf.Sin(t * Mathf.PI);   // ends stay glued to the hand and the prop
                    float nx = Mathf.PerlinNoise(t * 7f, time) - 0.5f;
                    float ny = Mathf.PerlinNoise(t * 7f + 31.7f, time) - 0.5f;
                    p += (side * nx + up * ny) * (2f * jitter * envelope);
                }
                _points[i] = p;
            }
            _line.SetPositions(_points);

            // Pulses run from the hand to the object; phase is integrated so speed changes are smooth.
            float baseSpeed = _line.sharedMaterial.HasProperty(PulseSpeedId) ? _line.sharedMaterial.GetFloat(PulseSpeedId) : 1.5f;
            _phase += baseSpeed * Mathf.Lerp(1f, _style.strainPulseBoost, _strain) * dt;
            _phase -= Mathf.Floor(_phase); // keep it small: float precision
            _line.GetPropertyBlock(_block);
            _block.SetFloat(PhaseId, _phase);
            _block.SetFloat(StrainId, _strain);
            _line.SetPropertyBlock(_block);
        }

        // Strain 0..1: prop too heavy for its holders = full strain; otherwise grows as the prop gets pulled away from where the holder aims.
        private void UpdateStrain(Vector3 start, Vector3 end, float dt)
        {
            float target = 0f;
            if (_prop.IsTooHeavy) target = 1f;
            else
            {
                // The aim ray point at the same depth as the anchor approximates the holder's target (clients do not know the real one).
                Vector3 eye = _viewPoint.position;
                Vector3 ideal = eye + _viewPoint.forward * Vector3.Dot(end - eye, _viewPoint.forward);
                float stretch = (end - ideal).magnitude / Mathf.Max(_prop.BreakDistance, 0.01f);
                target = Mathf.InverseLerp(StretchStart, 1f, stretch);
            }
            _strain = Mathf.SmoothDamp(_strain, Mathf.Clamp01(target), ref _strainVel, StrainSmoothTime, Mathf.Infinity, dt);
        }

        private static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float u = 1f - t;
            return u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
        }
    }
}
