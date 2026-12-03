using UnityEngine;
using UnityEngine.UI;

namespace FinalProject.Gym.Core
{
    // Original geometric placeholder, not borrowed character art. Assign a Sprite to replace it.
    public sealed class VisualNovelPortraitGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            Vector2 P(float x, float y) => new Vector2(rect.xMin + x * rect.width, rect.yMin + y * rect.height);
            void Quad(float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3, Color tint)
            {
                int first = mesh.currentVertCount;
                mesh.AddVert(P(x0, y0), tint, Vector2.zero); mesh.AddVert(P(x1, y1), tint, Vector2.zero);
                mesh.AddVert(P(x2, y2), tint, Vector2.zero); mesh.AddVert(P(x3, y3), tint, Vector2.zero);
                mesh.AddTriangle(first, first + 1, first + 2); mesh.AddTriangle(first, first + 2, first + 3);
            }
            Color skin = Color.Lerp(color, new Color(1f, 0.87f, 0.72f), 0.65f);
            int center = mesh.currentVertCount; mesh.AddVert(P(0.5f, 0.81f), skin, Vector2.zero);
            for (int i = 0; i <= 32; i++)
            {
                float angle = i * Mathf.PI * 2f / 32f;
                mesh.AddVert(P(0.5f + Mathf.Cos(angle) * 0.14f, 0.81f + Mathf.Sin(angle) * 0.15f), skin, Vector2.zero);
                if (i > 0) mesh.AddTriangle(center, center + i, center + i + 1);
            }
            Quad(0.43f, 0.65f, 0.57f, 0.65f, 0.59f, 0.59f, 0.41f, 0.59f, skin);
            Quad(0.30f, 0.62f, 0.70f, 0.62f, 0.76f, 0.08f, 0.24f, 0.08f, color);
            Quad(0.30f, 0.60f, 0.23f, 0.55f, 0.12f, 0.15f, 0.24f, 0.10f, color);
            Quad(0.70f, 0.60f, 0.77f, 0.55f, 0.88f, 0.15f, 0.76f, 0.10f, color);
            Quad(0.29f, 0.08f, 0.48f, 0.08f, 0.46f, 0f, 0.27f, 0f, color * 0.8f);
            Quad(0.52f, 0.08f, 0.71f, 0.08f, 0.73f, 0f, 0.54f, 0f, color * 0.8f);
        }
    }
}
