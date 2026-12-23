// UI graphic: a thin anti-aliased arc around its centre (dark outline + dim track + coloured fill, round ends). No sprite needed.
// Angles are clockwise from the top; the arc is centred on the bottom and fills left to right. Restyle with the fields below.
using UnityEngine;
using UnityEngine.UI;

namespace FriendSloppy.Features.ThrowChargeHud
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class ChargeArcGraphic : MaskableGraphic
    {
        [Tooltip("Radius of the arc's centre line (canvas units).")]
        [SerializeField] private float radius = 34f;
        [Tooltip("Stroke width.")]
        [SerializeField] private float thickness = 5f;
        [Tooltip("Opening of the arc (deg).")]
        [SerializeField] private float sweep = 130f;
        [Tooltip("Width of the dark rim around the stroke.")]
        [SerializeField] private float outline = 1.5f;
        [Tooltip("Soft edge used for anti-aliasing.")]
        [SerializeField] private float feather = 1f;
        [SerializeField] private Color outlineColor = new Color(0f, 0f, 0f, 0.6f);
        [SerializeField] private Color trackColor = new Color(1f, 1f, 1f, 0.22f);

        private const int Segments = 48; // along the arc
        private const int CapSegments = 10;

        private float _fill;
        private float _scale = 1f;

        /// <summary>Fill 0..1, fill colour and radius scale (pulse).</summary>
        public void Show(float fill, Color fillColor, float scale)
        {
            if (fill == _fill && fillColor == color && scale == _scale) return;
            _fill = Mathf.Clamp01(fill);
            _scale = scale;
            color = fillColor;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float start = 180f + sweep * 0.5f; // left end
            AddStroke(vh, start, start - sweep, thickness + outline * 2f, outlineColor);
            AddStroke(vh, start, start - sweep, thickness, trackColor);
            if (_fill > 0f) AddStroke(vh, start, start - sweep * _fill, thickness, color);
        }

        private void AddStroke(VertexHelper vh, float from, float to, float width, Color stroke)
        {
            float half = width * 0.5f, r = radius * _scale;
            Color clear = stroke;
            clear.a = 0f;

            // Band: four vertices per step (soft edge, solid, solid, soft edge).
            int first = vh.currentVertCount;
            for (int i = 0; i <= Segments; i++)
            {
                Vector2 dir = Direction(Mathf.Lerp(from, to, i / (float)Segments));
                Add(vh, dir * (r - half - feather), clear);
                Add(vh, dir * (r - half), stroke);
                Add(vh, dir * (r + half), stroke);
                Add(vh, dir * (r + half + feather), clear);
                if (i == 0) continue;
                for (int lane = 0; lane < 3; lane++)
                {
                    int a = first + (i - 1) * 4 + lane, b = a + 4;
                    vh.AddTriangle(a, a + 1, b + 1);
                    vh.AddTriangle(a, b + 1, b);
                }
            }

            // Round ends: half discs bulging past each end.
            float way = Mathf.Sign(to - from);
            AddCap(vh, Direction(from), -way, r, half, stroke, clear);
            AddCap(vh, Direction(to), way, r, half, stroke, clear);
        }

        private void AddCap(VertexHelper vh, Vector2 normal, float way, float r, float half, Color stroke, Color clear)
        {
            var tangent = new Vector2(normal.y, -normal.x) * way; // direction of increasing clockwise angle, times way
            Vector2 centre = normal * r;
            int c = vh.currentVertCount;
            Add(vh, centre, stroke);
            for (int i = 0; i <= CapSegments; i++)
            {
                float a = Mathf.PI * i / CapSegments;
                Vector2 dir = normal * Mathf.Cos(a) + tangent * Mathf.Sin(a);
                Add(vh, centre + dir * half, stroke);
                Add(vh, centre + dir * (half + feather), clear);
                if (i == 0) continue;
                int p = c + 1 + (i - 1) * 2, q = p + 2;
                vh.AddTriangle(c, p, q);
                vh.AddTriangle(p, p + 1, q + 1);
                vh.AddTriangle(p, q + 1, q);
            }
        }

        private static Vector2 Direction(float degrees) =>
            new Vector2(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad));

        private static void Add(VertexHelper vh, Vector2 position, Color color) => vh.AddVert(position, color, Vector2.zero);
    }
}
