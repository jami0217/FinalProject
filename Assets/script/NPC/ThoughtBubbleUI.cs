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
        private Object managedOwner;
        public bool IsVisible => visible && isActiveAndEnabled;
        public bool CanDisplay
        {
            get
            {
                if (!isActiveAndEnabled || message == null || !message.isActiveAndEnabled || group == null || !group.gameObject.activeInHierarchy) return false;
                Canvas canvas = GetComponentInParent<Canvas>();
                return canvas == null || (canvas.isActiveAndEnabled && canvas.rootCanvas.isActiveAndEnabled);
            }
        }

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
            managedOwner = null; message.maxVisibleCharacters = int.MaxValue;
            message.text = text;
            elapsed = 0f;
            visible = true;
            group.alpha = fadeInDuration > 0f ? 0f : 1f;
            group.interactable = group.blocksRaycasts = false;
            if (Application.isPlaying && CanDisplay && !string.IsNullOrWhiteSpace(text))
                GymAudioManager.Instance?.PlayHeartbeat(this);
        }

        public bool IsManagedBy(Object owner) => CanDisplay && IsVisible && managedOwner == owner && group.alpha > 0f;
        public void ShowManaged(string text, int visibleCharacters, Object owner)
        {
            if (!CanDisplay || owner == null) return;
            bool newThought = !visible || managedOwner != owner || message.text != text;
            if (managedOwner != owner || message.text != text) { ConfigureFont(); message.text = text; }
            managedOwner = owner; visible = true;
            message.richText = false; message.maxVisibleCharacters = visibleCharacters;
            group.alpha = 1f; group.interactable = group.blocksRaycasts = false;
            // ShowManaged refreshes every frame while reflection types in. Start only
            // when the thought itself changes, never on every revealed character.
            if (newThought && Application.isPlaying && !string.IsNullOrWhiteSpace(text))
                GymAudioManager.Instance?.PlayHeartbeat(this);
        }
        public void HideManaged(Object owner) { if (managedOwner == owner) Hide(); }

        private void Update()
        {
            if (!visible || group == null || managedOwner != null) return;
            elapsed += Time.deltaTime;
            if (elapsed >= displayDuration) { Hide(); return; }
            float fadeIn = fadeInDuration > 0f ? Mathf.Clamp01(elapsed / fadeInDuration) : 1f;
            float fadeOut = fadeOutDuration > 0f ? Mathf.Clamp01((displayDuration - elapsed) / fadeOutDuration) : 1f;
            group.alpha = Mathf.Min(fadeIn, fadeOut);
        }

        public void Hide()
        {
            if (Application.isPlaying) GymAudioManager.Instance?.StopHeartbeat(this);
            visible = false;
            managedOwner = null;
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
