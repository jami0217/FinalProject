using System;
using UnityEngine;
using UnityEngine.UI;

namespace FinalProject.Gym.Core
{
    [Serializable]
    public sealed class AnxietyThoughtAppearance
    {
        [Tooltip("滿版內心話的文字顏色。字級在 Screen Thoughts / Font Size 設定。")]
        public Color textColor = new Color(1f, 0.93f, 0.89f, 1f);
        [Tooltip("開啟時，長句會縮小以放進格子；關閉時使用 Font Size 的固定字級。")]
        public bool autoSizeText = true;
        [Min(1f)] public float minimumFontSize = 14f;
        [Tooltip("在每句內心話外面顯示方框。")]
        public bool showFrame = true;
        public Color frameColor = new Color(1f, 0.83f, 0.79f, 0.95f);
        [Min(0f), Tooltip("方框線條粗細，單位為 Canvas 像素。")]
        public float frameThickness = 2f;
        [Tooltip("文字與方框之間的左右／上下內距，可改變方框大小；仍限制在原格子內以避免互相重疊。")]
        public Vector2 framePadding = new Vector2(10f, 7f);
        [Tooltip("方框底色。Alpha 設為 0 就是透明底，只保留外框。")]
        public Color backgroundColor = new Color(0.08f, 0.04f, 0.07f, 0.55f);
    }

    // Draws an actual rectangular ring, rather than an outline around the glyphs.
    // No sprites, textures, shared font material edits or extra Canvas are required.
    public sealed class AnxietyThoughtFrameGraphic : MaskableGraphic
    {
        private float thickness = 2f;
        private Color fillColor;

        public void Configure(Color border, float width, Color fill)
        {
            color = border;
            if (thickness != width || fillColor != fill)
            { thickness = width; fillColor = fill; SetVerticesDirty(); }
            raycastTarget = false;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            if (rect.width <= 0f || rect.height <= 0f) return;
            if (fillColor.a > 0f) Quad(mesh, rect.xMin, rect.yMin, rect.xMax, rect.yMax, fillColor);
            float width = Mathf.Clamp(thickness, 0f, Mathf.Min(rect.width, rect.height) * 0.5f);
            if (width <= 0f || color.a <= 0f) return;
            Quad(mesh, rect.xMin, rect.yMin, rect.xMax, rect.yMin + width, color);
            Quad(mesh, rect.xMin, rect.yMax - width, rect.xMax, rect.yMax, color);
            Quad(mesh, rect.xMin, rect.yMin + width, rect.xMin + width, rect.yMax - width, color);
            Quad(mesh, rect.xMax - width, rect.yMin + width, rect.xMax, rect.yMax - width, color);
        }

        private static void Quad(VertexHelper mesh, float left, float bottom, float right, float top, Color tint)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(new Vector2(left, bottom), tint, Vector2.zero);
            mesh.AddVert(new Vector2(left, top), tint, Vector2.zero);
            mesh.AddVert(new Vector2(right, top), tint, Vector2.zero);
            mesh.AddVert(new Vector2(right, bottom), tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
