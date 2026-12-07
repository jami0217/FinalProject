using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace FinalProject.Gym.Core
{
    // A pooled text layer on the existing GymCoreCanvas. Never creates a Canvas or input handler.
    [DisallowMultipleComponent]
    public sealed class AnxietyThoughtFloodView : MonoBehaviour
    {
        private sealed class ThoughtItem
        {
            public RectTransform Rect;
            public CanvasGroup Group;
            public TextMeshProUGUI Label;
            public AnxietyThoughtFrameGraphic Frame;
            public int Revision = -1;
        }
        private readonly AnxietyThoughtFloodModel model = new AnxietyThoughtFloodModel();
        private readonly List<ThoughtItem> items = new List<ThoughtItem>();
        private readonly AnxietyThoughtAppearance defaultAppearance = new AnxietyThoughtAppearance();
        private RectTransform root;
        private CanvasGroup group;
        private TMP_FontAsset font;
        private Vector2 lastSize;
        private int lastCapacity;
        private GymAudioManager audioOwner;
        public bool IsVisible => isActiveAndEnabled && model.ActiveCount > 0;

        public static AnxietyThoughtFloodView Create(GymCoreUI ui)
        {
            var obj = new GameObject("AnxietyThoughtFlood", typeof(RectTransform), typeof(CanvasGroup));
            obj.hideFlags = HideFlags.DontSave;
            obj.layer = ui.gameObject.layer;
            RectTransform rect = (RectTransform)obj.transform;
            rect.SetParent(ui.transform, false);
            rect.SetAsFirstSibling(); // Keep the anxiety HUD and E/Q invitation controls above the thoughts.
            rect.anchorMin = new Vector2(0.015f, 0.02f);
            rect.anchorMax = new Vector2(0.985f, 0.98f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var view = obj.AddComponent<AnxietyThoughtFloodView>();
            view.root = rect;
            view.group = obj.GetComponent<CanvasGroup>();
            view.group.interactable = view.group.blocksRaycasts = false;
            view.font = ChineseFontProvider.Resolve(ui.chineseFont);
            view.Hide();
            return view;
        }

        public void Tick(float anxiety, float deltaTime, string[] thoughts, AnxietyThoughtFloodSettings settings,
            AnxietyThoughtAppearance appearance)
        {
            appearance = appearance ?? defaultAppearance;
            model.Tick(anxiety, deltaTime, thoughts, settings);
            EnsurePool();
            bool layoutChanged = lastCapacity != model.Slots.Count || lastSize != root.rect.size;
            if (layoutChanged) Layout();
            float fontSize = Mathf.Clamp(Finite(settings.fontSize, 28f), 1f, 200f);
            float minimumSize = Mathf.Clamp(Finite(appearance.minimumFontSize, 14f), 1f, fontSize);
            float thickness = Mathf.Clamp(Finite(appearance.frameThickness, 2f), 0f, 32f);
            Vector2 requestedPadding = appearance.showFrame
                ? new Vector2(Mathf.Clamp(Finite(appearance.framePadding.x, 10f), 0f, 200f) + thickness,
                    Mathf.Clamp(Finite(appearance.framePadding.y, 7f), 0f, 200f) + thickness)
                : new Vector2(4f, 3f);
            for (int i = 0; i < items.Count; i++)
            {
                ThoughtItem item = items[i];
                TextMeshProUGUI label = item.Label;
                bool visible = i < model.Slots.Count && model.Slots[i].Visible;
                if (item.Rect.gameObject.activeSelf != visible) item.Rect.gameObject.SetActive(visible);
                if (!visible) continue;
                AnxietyThoughtFloodModel.Slot slot = model.Slots[i];
                bool contentChanged = item.Revision != slot.Revision;
                if (contentChanged) { label.text = slot.Text; item.Revision = slot.Revision; }
                bool fontChanged = label.enableAutoSizing != appearance.autoSizeText
                    || label.fontSizeMax != fontSize || label.fontSizeMin != minimumSize
                    || (!appearance.autoSizeText && label.fontSize != fontSize);
                label.enableAutoSizing = appearance.autoSizeText;
                label.fontSizeMax = fontSize;
                label.fontSizeMin = minimumSize;
                if (!appearance.autoSizeText) label.fontSize = fontSize;
                label.color = appearance.textColor;
                Vector2 cellSize = item.Rect.rect.size;
                Vector2 padding = new Vector2(Mathf.Min(requestedPadding.x, Mathf.Max(0f, cellSize.x * 0.45f)),
                    Mathf.Min(requestedPadding.y, Mathf.Max(0f, cellSize.y * 0.45f)));
                bool paddingChanged = label.rectTransform.offsetMin != padding;
                label.rectTransform.offsetMin = padding;
                label.rectTransform.offsetMax = -padding;
                item.Frame.Configure(appearance.frameColor, thickness, appearance.backgroundColor);
                if (item.Frame.gameObject.activeSelf != appearance.showFrame)
                    item.Frame.gameObject.SetActive(appearance.showFrame);
                if (contentChanged || fontChanged || paddingChanged || layoutChanged) FitFrame(item, padding);
                float fade = Mathf.Min(Mathf.Clamp01(slot.Age / 0.15f), Mathf.Clamp01((slot.Duration - slot.Age) / 0.3f));
                item.Group.alpha = Mathf.Lerp(0.65f, 1f, model.Intensity) * fade;
            }
            group.alpha = model.ActiveCount > 0 ? 1f : 0f;
        }

        public void MaintainHeartbeat()
        {
            GymAudioManager current = GymAudioManager.Instance;
            if (!IsVisible || current == null || !current.IsReady) return;
            if (audioOwner != current)
            {
                ReleaseHeartbeat(); audioOwner = current; audioOwner.PlayHeartbeat(this);
            }
            else if (audioOwner.HeartbeatSource != null && !audioOwner.HeartbeatSource.isPlaying)
                audioOwner.PlayHeartbeat(this); // Let each clip finish; never restart on every word popup.
        }

        public void Hide()
        {
            model.Clear();
            foreach (ThoughtItem item in items) if (item.Rect != null) item.Rect.gameObject.SetActive(false);
            if (group != null) group.alpha = 0f;
            ReleaseHeartbeat();
        }
        private void ReleaseHeartbeat()
        { if (audioOwner != null) audioOwner.StopHeartbeat(this); audioOwner = null; }
        private void OnDisable() { Hide(); }

        private void EnsurePool()
        {
            while (items.Count < model.Slots.Count)
            {
                var obj = new GameObject("Thought_" + (items.Count + 1).ToString("00"), typeof(RectTransform), typeof(CanvasGroup));
                obj.layer = gameObject.layer;
                obj.transform.SetParent(transform, false);
                var frameObject = new GameObject("Frame", typeof(RectTransform), typeof(AnxietyThoughtFrameGraphic));
                frameObject.layer = gameObject.layer;
                frameObject.transform.SetParent(obj.transform, false);
                RectTransform frameRect = (RectTransform)frameObject.transform;
                frameRect.anchorMin = frameRect.anchorMax = new Vector2(0.5f, 0.5f);
                var textObject = new GameObject("Text", typeof(RectTransform));
                textObject.layer = gameObject.layer;
                textObject.transform.SetParent(obj.transform, false);
                TextMeshProUGUI label = textObject.AddComponent<TextMeshProUGUI>();
                label.rectTransform.anchorMin = Vector2.zero;
                label.rectTransform.anchorMax = Vector2.one;
                if (font != null) { label.font = font; label.fontSharedMaterial = font.material; }
                label.richText = false;
                label.raycastTarget = false;
                label.alignment = TextAlignmentOptions.Center;
                label.textWrappingMode = TextWrappingModes.Normal;
                label.enableAutoSizing = true;
                label.overflowMode = TextOverflowModes.Ellipsis;
                label.margin = new Vector4(4f, 3f, 4f, 3f);
                label.outlineColor = new Color32(32, 15, 20, 230);
                label.outlineWidth = 0.16f;
                CanvasGroup itemGroup = obj.GetComponent<CanvasGroup>();
                itemGroup.interactable = itemGroup.blocksRaycasts = false;
                items.Add(new ThoughtItem { Rect = (RectTransform)obj.transform, Group = itemGroup,
                    Label = label, Frame = frameObject.GetComponent<AnxietyThoughtFrameGraphic>() });
                obj.SetActive(false);
            }
        }
        private void Layout()
        {
            lastSize = root.rect.size; lastCapacity = model.Slots.Count;
            for (int i = 0; i < lastCapacity; i++)
            {
                AnxietyThoughtCell cell = AnxietyThoughtFloodLayout.Cell(i, lastCapacity, lastSize.x, lastSize.y);
                RectTransform rect = items[i].Rect;
                rect.anchorMin = new Vector2(cell.MinX, cell.MinY);
                rect.anchorMax = new Vector2(cell.MaxX, cell.MaxY);
                rect.offsetMin = new Vector2(5f, 4f); rect.offsetMax = new Vector2(-5f, -4f);
            }
        }

        private static void FitFrame(ThoughtItem item, Vector2 padding)
        {
            // Use the actual wrapped/autosized glyph bounds so each box follows its sentence.
            item.Label.ForceMeshUpdate();
            Bounds bounds = item.Label.textBounds;
            Vector2 cellSize = new Vector2(Mathf.Max(0f, item.Rect.rect.width), Mathf.Max(0f, item.Rect.rect.height));
            Vector2 size = new Vector2(Mathf.Clamp(Finite(bounds.size.x, 0f) + padding.x * 2f, 0f, cellSize.x),
                Mathf.Clamp(Finite(bounds.size.y, 0f) + padding.y * 2f, 0f, cellSize.y));
            Vector2 travel = (cellSize - size) * 0.5f;
            RectTransform frame = item.Frame.rectTransform;
            frame.sizeDelta = size;
            frame.anchoredPosition = new Vector2(Mathf.Clamp(Finite(bounds.center.x, 0f), -travel.x, travel.x),
                Mathf.Clamp(Finite(bounds.center.y, 0f), -travel.y, travel.y));
        }
        private static float Finite(float value, float fallback)
        { return float.IsNaN(value) || float.IsInfinity(value) ? fallback : value; }
    }
}
