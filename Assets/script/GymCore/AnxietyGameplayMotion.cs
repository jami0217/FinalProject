using UnityEngine;

namespace FinalProject.Gym.Core
{
    // Attach only to a gameplay bar/content rect, never to its Canvas or fixed controls.
    [DefaultExecutionOrder(900), DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    public sealed class AnxietyGameplayMotion : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float strength = 0.5f;
        private RectTransform rect;
        private Vector2 origin, applied;
        private bool hasOffset;
        public bool Suspended { get; set; }
        public static AnxietyGameplayMotion EnsureOn(RectTransform target)
        {
            if (target == null) return null;
            AnxietyGameplayMotion motion = target.GetComponent<AnxietyGameplayMotion>();
            return motion != null ? motion : target.gameObject.AddComponent<AnxietyGameplayMotion>();
        }
        private void LateUpdate()
        {
            if (rect == null) rect = transform as RectTransform;
            Restore();
            AnxietyEffectsController effects = AnxietyEffectsController.Instance;
            if (rect == null || Suspended || effects == null) return;
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null || !canvas.enabled) return;
            Canvas root = canvas.rootCanvas;
            float scale = root != null ? ((RectTransform)root.transform).rect.height / 720f : 1f;
            origin = rect.anchoredPosition;
            Vector2 offset = Vector2.ClampMagnitude(effects.OffsetAt720Pixels, 32f) * strength * Mathf.Max(0.1f, scale);
            applied = origin + offset; rect.anchoredPosition = applied; hasOffset = true;
        }
        private void Restore()
        {
            // A layout system can deliberately replace the position; don't overwrite that update.
            if (hasOffset && rect != null && (rect.anchoredPosition - applied).sqrMagnitude < 0.0001f)
                rect.anchoredPosition = origin;
            hasOffset = false;
        }
        private void OnDisable() { Restore(); }
    }
}
