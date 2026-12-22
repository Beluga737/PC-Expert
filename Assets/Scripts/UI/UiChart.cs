using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PCExpert
{
    /// <summary>
    /// Minimal crisp line chart drawn as a uGUI mesh: one accent polyline + a small point for the latest sample.
    /// Values are normalised to 0..1. Grid, threshold and labels are plain Image/Text elements laid out by the screen.
    /// </summary>
    public class UiLineGraphic : MaskableGraphic
    {
        public readonly List<float> values = new List<float>();
        public float thickness = 2.4f;
        public float headRadius = 3.2f;

        public void SetValues(IList<float> src)
        {
            values.Clear();
            if (src != null)
            {
                for (int i = 0; i < src.Count; i++) values.Add(Mathf.Clamp01(src[i]));
            }
            SetVerticesDirty();
        }

        public void SetFlat(float v)
        {
            values.Clear();
            values.Add(Mathf.Clamp01(v));
            values.Add(Mathf.Clamp01(v));
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (values.Count < 2) return;
            Rect r = GetPixelAdjustedRect();
            float pad = thickness * 0.5f + 1f;
            float w = Mathf.Max(1f, r.width - pad * 2f);
            float h = Mathf.Max(1f, r.height - pad * 2f);
            Color32 col = color;

            Vector2 prev = Vector2.zero;
            for (int i = 0; i < values.Count; i++)
            {
                float k = i / (float)(values.Count - 1);
                Vector2 p = new Vector2(r.xMin + pad + w * k, r.yMin + pad + h * values[i]);
                if (i > 0) AddSegment(vh, prev, p, thickness * 0.5f, col);
                prev = p;
            }

            // latest point: small neutral dot
            if (headRadius > 0.01f)
            {
                float s = headRadius;
                Vector2 p = prev;
                int b = vh.currentVertCount;
                vh.AddVert(new Vector3(p.x, p.y + s), col, Vector2.zero);
                vh.AddVert(new Vector3(p.x + s, p.y), col, Vector2.zero);
                vh.AddVert(new Vector3(p.x, p.y - s), col, Vector2.zero);
                vh.AddVert(new Vector3(p.x - s, p.y), col, Vector2.zero);
                vh.AddTriangle(b, b + 1, b + 2);
                vh.AddTriangle(b, b + 2, b + 3);
            }
        }

        private static void AddSegment(VertexHelper vh, Vector2 a, Vector2 b, float half, Color32 col)
        {
            Vector2 d = b - a;
            if (d.sqrMagnitude < 1e-6f) return;
            d.Normalize();
            Vector2 n = new Vector2(-d.y, d.x) * half;
            int idx = vh.currentVertCount;
            vh.AddVert(new Vector3(a.x + n.x, a.y + n.y), col, Vector2.zero);
            vh.AddVert(new Vector3(b.x + n.x, b.y + n.y), col, Vector2.zero);
            vh.AddVert(new Vector3(b.x - n.x, b.y - n.y), col, Vector2.zero);
            vh.AddVert(new Vector3(a.x - n.x, a.y - n.y), col, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }
    }
}
