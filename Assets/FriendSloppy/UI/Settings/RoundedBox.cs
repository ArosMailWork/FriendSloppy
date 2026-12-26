// HUD shape without sprites: a rounded rectangle with a thin outline (Graphic.color) and a fill.
// Extend: add shape options here; a circle is a box whose radius is half its size.
using UnityEngine;
using UnityEngine.UI;

namespace FriendSloppy.UI.Settings
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class RoundedBox : MaskableGraphic
    {
        [SerializeField] private Color fill = Color.clear;
        [SerializeField] private float radius = 12f;    // corner radius
        [SerializeField] private float thickness = 2f;  // outline width

        private const int CornerSteps = 6;   // pieces per corner
        private const float Feather = 1f;    // soft outer edge instead of anti-aliasing

        public void Set(Color outline, Color inside, float cornerRadius, float outlineWidth)
        {
            color = outline;
            fill = inside;
            radius = cornerRadius;
            thickness = outlineWidth;
            raycastTarget = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            float r = Mathf.Min(radius, Mathf.Min(rect.width, rect.height) * 0.5f);
            Color clear = color;
            clear.a = 0f;
            int ring = 4 * (CornerSteps + 1);

            // Rings, outside in: feather, outline outer, outline inner, fill edge.
            Ring(vh, rect, r, -Feather, clear);
            Ring(vh, rect, r, 0f, color);
            Ring(vh, rect, r, thickness, color);
            Ring(vh, rect, r, thickness, fill);
            vh.AddVert(rect.center, fill, Vector2.zero);

            for (int i = 0; i < ring; i++)
            {
                int next = (i + 1) % ring;
                Quad(vh, i, next, ring + next, ring + i);
                Quad(vh, ring + i, ring + next, 2 * ring + next, 2 * ring + i);
                vh.AddTriangle(4 * ring, 3 * ring + i, 3 * ring + next);
            }
        }

        private static void Ring(VertexHelper vh, Rect rect, float r, float inset, Color32 tint)
        {
            float corner = Mathf.Max(0f, r - inset);
            float x0 = rect.xMin + inset + corner, x1 = rect.xMax - inset - corner;
            float y0 = rect.yMin + inset + corner, y1 = rect.yMax - inset - corner;
            for (int c = 0; c < 4; c++) // top right, top left, bottom left, bottom right
            {
                var centre = new Vector2(c == 0 || c == 3 ? x1 : x0, c < 2 ? y1 : y0);
                for (int i = 0; i <= CornerSteps; i++)
                {
                    float angle = (c + i / (float)CornerSteps) * Mathf.PI * 0.5f;
                    vh.AddVert(centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * corner, tint, Vector2.zero);
                }
            }
        }

        private static void Quad(VertexHelper vh, int a, int b, int c, int d)
        {
            vh.AddTriangle(a, b, c);
            vh.AddTriangle(c, d, a);
        }
    }
}
