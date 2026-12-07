using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace FinalProject.Gym.Core
{
    // A pooled text layer on the existing GymCoreCanvas. Never creates a Canvas or input handler.
    [DisallowMultipleComponent]
    public sealed class AnxietyThoughtFloodView : MonoBehaviour
    {
        private readonly AnxietyThoughtFloodModel model = new AnxietyThoughtFloodModel();
        private readonly List<TextMeshProUGUI> labels = new List<TextMeshProUGUI>();
        private readonly List<int> revisions = new List<int>();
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

        public void Tick(float anxiety, float deltaTime, string[] thoughts, AnxietyThoughtFloodSettings settings)
        {
            model.Tick(anxiety, deltaTime, thoughts, settings);
            EnsurePool();
            if (lastCapacity != model.Slots.Count || lastSize != root.rect.size) Layout();
            float fontSize = float.IsNaN(settings.fontSize) || float.IsInfinity(settings.fontSize)
                ? 28f : Mathf.Clamp(settings.fontSize, 14f, 60f);
            for (int i = 0; i < labels.Count; i++)
            {
                TextMeshProUGUI label = labels[i];
                bool visible = i < model.Slots.Count && model.Slots[i].Visible;
                if (label.gameObject.activeSelf != visible) label.gameObject.SetActive(visible);
                if (!visible) continue;
                AnxietyThoughtFloodModel.Slot slot = model.Slots[i];
                if (revisions[i] != slot.Revision) { label.text = slot.Text; revisions[i] = slot.Revision; }
                label.fontSizeMax = fontSize * (0.9f + i % 5 * 0.05f);
                label.fontSizeMin = Mathf.Min(14f, label.fontSizeMax);
                float fade = Mathf.Min(Mathf.Clamp01(slot.Age / 0.15f), Mathf.Clamp01((slot.Duration - slot.Age) / 0.3f));
                label.color = new Color(1f, 0.93f, 0.89f, Mathf.Lerp(0.65f, 1f, model.Intensity) * fade);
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
            foreach (TextMeshProUGUI label in labels) if (label != null) label.gameObject.SetActive(false);
            if (group != null) group.alpha = 0f;
            ReleaseHeartbeat();
        }
        private void ReleaseHeartbeat()
        { if (audioOwner != null) audioOwner.StopHeartbeat(this); audioOwner = null; }
        private void OnDisable() { Hide(); }

        private void EnsurePool()
        {
            while (labels.Count < model.Slots.Count)
            {
                var obj = new GameObject("Thought_" + (labels.Count + 1).ToString("00"), typeof(RectTransform));
                obj.layer = gameObject.layer;
                obj.transform.SetParent(transform, false);
                TextMeshProUGUI label = obj.AddComponent<TextMeshProUGUI>();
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
                labels.Add(label); revisions.Add(-1);
                obj.SetActive(false);
            }
        }
        private void Layout()
        {
            lastSize = root.rect.size; lastCapacity = model.Slots.Count;
            for (int i = 0; i < lastCapacity; i++)
            {
                AnxietyThoughtCell cell = AnxietyThoughtFloodLayout.Cell(i, lastCapacity, lastSize.x, lastSize.y);
                RectTransform rect = labels[i].rectTransform;
                rect.anchorMin = new Vector2(cell.MinX, cell.MinY);
                rect.anchorMax = new Vector2(cell.MaxX, cell.MaxY);
                rect.offsetMin = new Vector2(5f, 4f); rect.offsetMax = new Vector2(-5f, -4f);
            }
        }
    }
}
