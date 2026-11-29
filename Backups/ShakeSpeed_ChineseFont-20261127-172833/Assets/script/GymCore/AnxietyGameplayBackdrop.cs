using UnityEngine;
using UnityEngine.UI;

namespace FinalProject.Gym.Core
{
    // Decorative backdrop for overlay-only games. Never offsets timing bars, text or buttons.
    public sealed class AnxietyGameplayBackdrop : MaskableGraphic
    {
        private Vector2 offset;
        protected override void Awake() { base.Awake(); raycastTarget = false; color = new Color32(12, 27, 42, 255); }
        private void LateUpdate()
        {
            AnxietyEffectsController effects = AnxietyEffectsController.Instance;
            Vector2 next = effects != null ? effects.OffsetAt720Pixels : Vector2.zero;
            if ((next - offset).sqrMagnitude < 0.0001f) return;
            offset = next;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            Quad(mesh, rect.xMin, rect.yMin, rect.xMax, rect.yMax, color);
            Canvas root = canvas != null ? canvas.rootCanvas : null;
            float scale = root != null ? ((RectTransform)root.transform).rect.height / 720f : 1f;
            scale = Mathf.Max(0.1f, scale);
            float step = 56f * scale;
            Vector2 shift = offset * scale;
            Color32 grid = new Color32(68, 110, 137, 115);
            for (float x = rect.xMin - step + shift.x; x < rect.xMax; x += step)
                Quad(mesh, Mathf.Max(rect.xMin, x), rect.yMin, Mathf.Min(rect.xMax, x + 2f * scale), rect.yMax, grid);
            for (float y = rect.yMin - step + shift.y; y < rect.yMax; y += step)
                Quad(mesh, rect.xMin, Mathf.Max(rect.yMin, y), rect.xMax, Mathf.Min(rect.yMax, y + 2f * scale), grid);
        }
        private static void Quad(VertexHelper mesh, float x0, float y0, float x1, float y1, Color32 tint)
        {
            if (x1 <= x0 || y1 <= y0) return;
            int start = mesh.currentVertCount;
            mesh.AddVert(new Vector3(x0, y0), tint, Vector2.zero);
            mesh.AddVert(new Vector3(x0, y1), tint, Vector2.zero);
            mesh.AddVert(new Vector3(x1, y1), tint, Vector2.zero);
            mesh.AddVert(new Vector3(x1, y0), tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2); mesh.AddTriangle(start, start + 2, start + 3);
        }
        public static void EnsureOn(Transform background)
        {
            if (background == null || background.Find("AnxietyWorldBackdrop") != null) return;
            RectTransform rect = (RectTransform)new GameObject("AnxietyWorldBackdrop", typeof(RectTransform)).transform;
            rect.SetParent(background, false); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.gameObject.AddComponent<AnxietyGameplayBackdrop>();
            rect.SetAsFirstSibling();
        }
    }
}
