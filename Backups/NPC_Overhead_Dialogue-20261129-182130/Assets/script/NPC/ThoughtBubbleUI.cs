using TMPro;
using UnityEngine;

namespace FinalProject.Gym.NPC
{
    [DisallowMultipleComponent]
    public sealed class ThoughtBubbleUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text message;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_FontAsset chineseFont;
        [SerializeField, Min(0.5f)] private float displayDuration = 2.5f;
        [SerializeField, Min(0f)] private float fadeInDuration = 0.12f;
        [SerializeField, Min(0f)] private float fadeOutDuration = 0.4f;
        private bool visible;
        private float elapsed;
        public bool IsVisible => visible && isActiveAndEnabled;
        public bool CanDisplay => isActiveAndEnabled && message != null && group != null;

        public void Configure(TMP_Text text, CanvasGroup canvasGroup) { message = text; group = canvasGroup; Hide(); }
        public void SetFont(TMP_FontAsset font)
        {
            if (font == null) return;
            chineseFont = font;
            FinalProject.Gym.Core.ChineseFontProvider.ApplyToChildren(transform, font);
        }
        private void Awake() { ConfigureFont(); Hide(); }

        public void Show(string text)
        {
            if (message == null || group == null)
            {
                Debug.LogWarning("ThoughtBubbleUI needs Message (TMP) and Canvas Group references.", this);
                return;
            }
            ConfigureFont();
            message.text = text;
            elapsed = 0f;
            visible = true;
            group.alpha = fadeInDuration > 0f ? 0f : 1f;
            group.interactable = group.blocksRaycasts = false;
        }

        private void Update()
        {
            if (!visible || group == null) return;
            elapsed += Time.deltaTime;
            if (elapsed >= displayDuration) { Hide(); return; }
            float fadeIn = fadeInDuration > 0f ? Mathf.Clamp01(elapsed / fadeInDuration) : 1f;
            float fadeOut = fadeOutDuration > 0f ? Mathf.Clamp01((displayDuration - elapsed) / fadeOutDuration) : 1f;
            group.alpha = Mathf.Min(fadeIn, fadeOut);
        }

        public void Hide()
        {
            visible = false;
            if (group != null) { group.alpha = 0f; group.interactable = group.blocksRaycasts = false; }
        }

        private void ConfigureFont()
        {
            FinalProject.Gym.Core.ChineseFontProvider.ApplyToChildren(transform, chineseFont);
        }

        private void OnDisable() { Hide(); }
        private void OnValidate()
        {
            displayDuration = Mathf.Max(0.5f, displayDuration);
            fadeInDuration = Mathf.Clamp(fadeInDuration, 0f, displayDuration * 0.5f);
            fadeOutDuration = Mathf.Clamp(fadeOutDuration, 0f, displayDuration * 0.5f);
        }
    }
}
