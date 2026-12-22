using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FinalProject.Gym.Core
{
    // A character/prop is one sorting unit; child sprite layers/orders stay internal to this group.
    [DefaultExecutionOrder(1000), DisallowMultipleComponent, RequireComponent(typeof(SortingGroup))]
    public sealed class GymDepthSort2D : MonoBehaviour
    {
        [SerializeField, Tooltip("Optional explicit ground contact. Otherwise use the visible sprite's bottom edge.")]
        private Transform groundAnchor;
        [SerializeField, Tooltip("For actors with an offset visual, use its feet instead of the physics root or placeholder art.")]
        private SpriteRenderer footVisual;
        private SortingGroup group;
        private readonly List<SpriteRenderer> sprites = new List<SpriteRenderer>();

        public float GroundY
        {
            get
            {
                if (groundAnchor != null) return groundAnchor.position.y;
                if (IsVisible(footVisual)) return footVisual.bounds.min.y;
                float bottom = float.PositiveInfinity;
                foreach (SpriteRenderer sprite in sprites)
                    if (IsVisible(sprite)) bottom = Mathf.Min(bottom, sprite.bounds.min.y);
                return float.IsPositiveInfinity(bottom) ? transform.position.y : bottom;
            }
        }

        public static GymDepthSort2D Configure(GameObject root, SpriteRenderer feet = null)
        {
            GymDepthSort2D sorting = root.GetComponent<GymDepthSort2D>();
            if (sorting == null) sorting = root.AddComponent<GymDepthSort2D>();
            sorting.footVisual = feet;
            sorting.RefreshSprites();
            sorting.UpdateSorting();
            return sorting;
        }

        private static bool IsVisible(SpriteRenderer sprite) => sprite != null && sprite.enabled
            && sprite.gameObject.activeInHierarchy && sprite.sprite != null && sprite.color.a > 0f;

        private void OnEnable()
        {
            group = GetComponent<SortingGroup>();
            group.sortingLayerName = "playarea";
            RefreshSprites();
            UpdateSorting();
        }

        private void RefreshSprites() => GetComponentsInChildren(true, sprites);
        // NPCWander2D replaces its animated prefab when turning or changing between idle/run.
        private void OnTransformChildrenChanged() => RefreshSprites();
        private void LateUpdate() => UpdateSorting();

        public void UpdateSorting()
        {
            if (group == null) group = GetComponent<SortingGroup>();
            // Smaller world Y is closer to the viewer. Explicit orders also work with the existing URP camera.
            group.sortingOrder = Mathf.Clamp(Mathf.RoundToInt(-GroundY * 100f), -32768, 32767);
        }
    }
}
