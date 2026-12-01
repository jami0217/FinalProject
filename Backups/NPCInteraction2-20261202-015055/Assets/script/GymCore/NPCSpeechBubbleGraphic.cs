using UnityEngine;
using UnityEngine.UI;

namespace FinalProject.Gym.Core
{
    // Rounded panel and pointer, without adding or replacing any project artwork.
    public sealed class NPCSpeechBubbleGraphic : MaskableGraphic
    {
        private float tailX;
        private bool tailAtTop;
        public void PointAt(float x, bool atTop)
        {
            if (Mathf.Abs(x - tailX) < 0.1f && tailAtTop == atTop) return;
            tailX = x; tailAtTop = atTop; SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            float tail = Mathf.Min(10f, rect.height * 0.12f);
            float bottom = rect.yMin + (tailAtTop ? 0f : tail);
            float top = rect.yMax - (tailAtTop ? tail : 0f);
            float radius = Mathf.Min(12f, rect.width * 0.25f, (top - bottom) * 0.25f);
            Vector2 center = new Vector2(rect.center.x, (bottom + top) * 0.5f);
            mesh.AddVert(center, color, Vector2.zero);
            for (int corner = 0; corner < 4; corner++)
            {
                Vector2 pivot = new Vector2(corner == 0 || corner == 3 ? rect.xMax - radius : rect.xMin + radius,
                    corner < 2 ? top - radius : bottom + radius);
                for (int step = 0; step <= 6; step++)
                {
                    float angle = (corner * 90f + step * 15f) * Mathf.Deg2Rad;
                    mesh.AddVert(pivot + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, color, Vector2.zero);
                }
            }
            for (int i = 1; i <= 28; i++) mesh.AddTriangle(0, i, i == 28 ? 1 : i + 1);
            float pointer = Mathf.Clamp(tailX, rect.xMin + radius + 9f, rect.xMax - radius - 9f);
            int start = mesh.currentVertCount;
            float baseY = tailAtTop ? top : bottom;
            mesh.AddVert(new Vector3(pointer - 8f, baseY), color, Vector2.zero);
            mesh.AddVert(new Vector3(pointer + 8f, baseY), color, Vector2.zero);
            mesh.AddVert(new Vector3(pointer, tailAtTop ? rect.yMax : rect.yMin), color, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
        }
    }
}
