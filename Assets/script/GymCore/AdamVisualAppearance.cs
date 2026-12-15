using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FinalProject.Gym.Core
{
    [Serializable]
    public sealed class AdamTransformationStage
    {
        public string stageName;
        [Range(1f, 1.5f), Tooltip("主角美術子物件的永久縮放倍率；倍率最高為 1.5。")]
        public float visualScaleMultiplier = 1f;
        [Tooltip("舊版外觀替換欄位，保留場景資料相容；外觀現在沿用玩家原本的 Sprite 與 Animator。")]
        public Sprite appearanceSprite;
        [Tooltip("舊版外觀替換欄位，保留場景資料相容；外觀現在沿用玩家原本的 Sprite 與 Animator。")]
        public RuntimeAnimatorController animatorController;
        [Tooltip("選填，僅限美術 Prefab，不可包含玩家控制、碰撞、音樂管理器或另一個 Canvas。")]
        public GameObject visualOnlyPrefab;
        public GameObject transformationVfxPrefab;
        public AudioClip transformationSfx;
        [Min(0.1f)] public float effectDuration = 1.2f;
        [Min(0f)] public float flashDuration = 0.18f;
        [TextArea(1, 3)] public string message = "Adam 變得更強壯了！";
        public AdamTransformationStage(string name) { stageName = name; }
    }

    // Applies visual scale only. Never changes the Player root, physics, Sprite, or Animator.
    internal sealed class AdamVisualAppearance
    {
        private readonly Player player;
        private readonly SpriteRenderer artwork;
        private readonly Transform visualRoot;
        private readonly Animator animator;
        private readonly Vector3 originalVisualScale;
        private readonly Color originalColor;
        private readonly AdamTransformationStage[] stages;
        private SpriteRenderer activeRenderer;
        private SpriteRenderer[] renderers;
        private Color[] colors;
        private AnimatorControllerParameter[] parameters = Array.Empty<AnimatorControllerParameter>();
        private string direction = "Down";
        private Vector2 facingDirection = Vector2.down;
        private float movingUntil;
        private Vector3 lastPosition;
        public Transform Root => visualRoot;
        public SpriteRenderer Renderer => activeRenderer;
        public bool CanPulse => visualRoot != null && visualRoot != player.transform
            && visualRoot.IsChildOf(player.transform)
            && visualRoot.GetComponentInChildren<Collider2D>(true) == null
            && visualRoot.GetComponentInChildren<Collider>(true) == null
            && visualRoot.GetComponentInChildren<Rigidbody2D>(true) == null
            && visualRoot.GetComponentInChildren<Rigidbody>(true) == null;

        public AdamVisualAppearance(Player owner, SpriteRenderer renderer, Animator visualAnimator,
            Transform root, AdamTransformationStage[] definitions)
        {
            player = owner; artwork = activeRenderer = renderer; animator = visualAnimator;
            visualRoot = root != null ? root : renderer.transform;
            originalVisualScale = visualRoot.localScale;
            originalColor = renderer.color;
            stages = definitions; lastPosition = player.transform.position;
            CacheRenderers();
        }

        public void Apply(int stageIndex)
        {
            if (player == null || artwork == null || visualRoot == null) return;
            RestoreColors();
            int index = stages == null || stages.Length == 0 ? 0 : Mathf.Clamp(stageIndex, 0, stages.Length - 1);
            AdamTransformationStage stage = stages != null && index < stages.Length ? stages[index] : null;
            float multiplier = index == 0 || stage == null
                ? 1f : Mathf.Clamp(Finite(stage.visualScaleMultiplier, 1f), 1f, 1.5f);
            visualRoot.localScale = originalVisualScale * multiplier;
            Debug.Log($"[AdamGrowth] Apply stage={index} ({stage?.stageName ?? "missing"}), multiplier={multiplier:F2}, visualRoot={visualRoot.name}", player);
            activeRenderer = artwork;
            parameters = animator != null && animator.runtimeAnimatorController != null
                ? animator.parameters : Array.Empty<AnimatorControllerParameter>();
            CacheRenderers(); lastPosition = player.transform.position;
        }

        public void DriveAnimation(bool enabled, float deltaTime)
        {
            if (player == null) return;
            Vector3 displacement = player.transform.position - lastPosition;
            lastPosition = player.transform.position;
            bool moving = displacement.sqrMagnitude > 0.00000025f;
            if (moving)
            {
                movingUntil = Time.unscaledTime + 0.1f;
                facingDirection = new Vector2(displacement.x, displacement.y).normalized;
                direction = Mathf.Abs(displacement.x) > Mathf.Abs(displacement.y)
                    ? displacement.x > 0f ? "Right" : "Left" : displacement.y > 0f ? "Up" : "Down";
            }
            if (!enabled || animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null) return;
            bool walking = Time.unscaledTime < movingUntil;
            foreach (AnimatorControllerParameter parameter in parameters)
            {
                if (parameter.type == AnimatorControllerParameterType.Float)
                {
                    if (parameter.name == "Speed") animator.SetFloat(parameter.nameHash, moving ? displacement.magnitude / Mathf.Max(0.0001f, deltaTime) : 0f);
                    else if (parameter.name == "MoveX") animator.SetFloat(parameter.nameHash, facingDirection.x);
                    else if (parameter.name == "MoveY") animator.SetFloat(parameter.nameHash, facingDirection.y);
                }
                else if (parameter.type == AnimatorControllerParameterType.Bool && parameter.name == "IsWalking") animator.SetBool(parameter.nameHash, walking);
            }
            string prefix = walking ? "Run_" : "Idle_";
            int hash = Animator.StringToHash(prefix + direction);
            if (!animator.HasState(0, hash)) hash = Animator.StringToHash(prefix + "Down");
            if (!animator.HasState(0, hash)) hash = Animator.StringToHash(walking ? "Walking" : "Idle");
            if (animator.HasState(0, hash) && animator.GetCurrentAnimatorStateInfo(0).shortNameHash != hash) animator.Play(hash);
        }

        private void CacheRenderers()
        {
            renderers = artwork != null ? new[] { artwork } : Array.Empty<SpriteRenderer>();
            colors = new Color[renderers.Length];
            for (int i = 0; i < colors.Length; i++) colors[i] = renderers[i].color;
        }
        public void Flash(float amount)
        { for (int i = 0; i < renderers.Length; i++) if (renderers[i] != null) renderers[i].color = Color.Lerp(colors[i], Color.white, amount); }
        public void RestoreColors()
        { if (renderers != null) for (int i = 0; i < renderers.Length; i++) if (renderers[i] != null) renderers[i].color = colors[i]; }
        public void Dispose()
        {
            RestoreColors();
            if (visualRoot != null) visualRoot.localScale = originalVisualScale;
            if (artwork != null) artwork.color = originalColor;
        }

        private static float Finite(float value, float fallback)
            => float.IsNaN(value) || float.IsInfinity(value) ? fallback : value;

        public static bool IsVisualOnly(GameObject prefab, out string problem)
        {
            foreach (Component component in prefab.GetComponentsInChildren<Component>(true))
            {
                if (component == null) { problem = prefab.name + " 含 Missing Script"; return false; }
                if (component is Player || component is PlayerGymInteractor || component is GymGameManager
                    || component is GymProgressManager || component is GymGameBridge || component is GymAudioManager || component is AudioController
                    || component is AnxietyManager || component is GymVeteranNPC || component is NPCDialogueController || component is GymEquipmentInteractable
                    || component is AdamTransformationController || component is AdamGrowthSession
                    || component is Collider2D || component is Rigidbody2D || component is Collider || component is Rigidbody
                    || component is Camera || component is AudioListener || component is AudioSource || component is Canvas)
                { problem = prefab.name + " 含 " + component.GetType().Name + "；只接受純美術／粒子 Prefab"; return false; }
            }
            problem = null; return true;
        }

        public static void CopyRenderer(SpriteRenderer source, SpriteRenderer target)
        {
            target.sprite = source.sprite; target.color = source.color;
            target.sharedMaterials = source.sharedMaterials;
            target.sortingLayerID = source.sortingLayerID; target.sortingOrder = source.sortingOrder;
            target.flipX = source.flipX; target.flipY = source.flipY;
            target.drawMode = source.drawMode; target.size = source.size;
            target.maskInteraction = source.maskInteraction; target.spriteSortPoint = source.spriteSortPoint;
            target.enabled = source.enabled;
        }
    }
}
