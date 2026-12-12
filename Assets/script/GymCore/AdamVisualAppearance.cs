using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FinalProject.Gym.Core
{
    [Serializable]
    public sealed class AdamTransformationStage
    {
        public string stageName;
        public Sprite appearanceSprite;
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

    // Applies artwork and animation only. Never moves/scales the Player root or changes physics.
    internal sealed class AdamVisualAppearance
    {
        private readonly Player player;
        private readonly SpriteRenderer artwork;
        private readonly Transform visualRoot;
        private Animator baseAnimator;
        private readonly Sprite originalSprite;
        private readonly RuntimeAnimatorController originalController;
        private readonly bool originalAnimatorEnabled, originalRendererEnabled;
        private readonly Color originalColor;
        private readonly AdamTransformationStage[] stages;
        private GameObject instance;
        private SpriteRenderer activeRenderer;
        private SpriteRenderer[] renderers;
        private Color[] colors;
        private Animator animator;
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
            player = owner; artwork = activeRenderer = renderer; baseAnimator = visualAnimator;
            visualRoot = root != null ? root : renderer.transform;
            originalSprite = renderer.sprite; originalColor = renderer.color;
            originalRendererEnabled = renderer.enabled;
            originalController = visualAnimator != null ? visualAnimator.runtimeAnimatorController : null;
            originalAnimatorEnabled = visualAnimator != null && visualAnimator.enabled;
            stages = definitions; lastPosition = player.transform.position;
            CacheRenderers();
        }

        public void Apply(int stageIndex)
        {
            if (player == null || artwork == null) return; // A scene may unload between committing a stage and its visual swap.
            RestoreColors();
            bool facingX = activeRenderer != null && activeRenderer.flipX;
            bool facingY = activeRenderer != null && activeRenderer.flipY;
            if (instance != null) { instance.SetActive(false); Object.Destroy(instance); instance = null; }
            artwork.enabled = originalRendererEnabled;
            activeRenderer = artwork; animator = baseAnimator;
            AdamTransformationStage chosen = null;
            for (int i = Mathf.Clamp(stageIndex, 0, 2); i >= 0; i--)
            {
                AdamTransformationStage candidate = stages[i];
                if (candidate == null) continue;
                if (candidate.visualOnlyPrefab != null && !IsVisualOnly(candidate.visualOnlyPrefab, out string problem))
                    Debug.LogWarning("[AdamGrowth] 忽略不安全的角色 Prefab：" + problem, player);
                else if (candidate.visualOnlyPrefab != null)
                { chosen = candidate; break; }
                if (candidate.appearanceSprite != null || candidate.animatorController != null)
                { chosen = candidate; break; }
            }

            if (chosen != null && chosen.visualOnlyPrefab != null && IsVisualOnly(chosen.visualOnlyPrefab, out _))
            {
                if (baseAnimator != null && baseAnimator.transform != player.transform) baseAnimator.enabled = false;
                instance = Object.Instantiate(chosen.visualOnlyPrefab, visualRoot, false);
                instance.name = "StageVisual (" + chosen.stageName + ")";
                activeRenderer = instance.GetComponentInChildren<SpriteRenderer>(true);
                animator = instance.GetComponentInChildren<Animator>(true);
                if (activeRenderer != null)
                {
                    int referenceOrder = activeRenderer.sortingOrder;
                    bool flipDeltaX = activeRenderer.flipX ^ facingX, flipDeltaY = activeRenderer.flipY ^ facingY;
                    foreach (SpriteRenderer sprite in instance.GetComponentsInChildren<SpriteRenderer>(true))
                    {
                        sprite.sortingLayerID = artwork.sortingLayerID;
                        sprite.sortingOrder = artwork.sortingOrder + sprite.sortingOrder - referenceOrder;
                        sprite.flipX ^= flipDeltaX; sprite.flipY ^= flipDeltaY;
                    }
                    artwork.enabled = false;
                }
                if (animator == null && chosen.animatorController != null && activeRenderer != null)
                    animator = activeRenderer.gameObject.AddComponent<Animator>();
                if (chosen.animatorController != null) SetController(animator, chosen.animatorController);
            }
            else
            {
                artwork.color = originalColor; artwork.flipX = facingX; artwork.flipY = facingY;
                artwork.sprite = chosen != null && chosen.appearanceSprite != null ? chosen.appearanceSprite : originalSprite;
                RuntimeAnimatorController controller = chosen != null ? chosen.animatorController : originalController;
                if (controller != null)
                {
                    if (animator == null && artwork.transform != player.transform)
                        animator = baseAnimator = artwork.gameObject.AddComponent<Animator>();
                    if (animator != null && animator.transform != player.transform) SetController(animator, controller);
                    else Debug.LogWarning("[AdamGrowth] 動畫必須放在玩家的美術子物件。請執行 Initialize Adam Transformation。", player);
                }
                else if (animator != null && animator.transform != player.transform)
                {
                    animator.enabled = chosen == null && originalAnimatorEnabled;
                    animator.runtimeAnimatorController = chosen == null ? originalController : null;
                }
            }
            parameters = animator != null && animator.runtimeAnimatorController != null
                ? animator.parameters : Array.Empty<AnimatorControllerParameter>();
            CacheRenderers(); lastPosition = player.transform.position;
        }

        private static void SetController(Animator target, RuntimeAnimatorController controller)
        {
            if (target == null) return;
            var floats = new Dictionary<string, float>();
            var ints = new Dictionary<string, int>();
            var bools = new Dictionary<string, bool>();
            int previousState = 0; float previousTime = 0f;
            if (target.runtimeAnimatorController != null && target.isInitialized)
            {
                foreach (AnimatorControllerParameter parameter in target.parameters)
                {
                    if (parameter.type == AnimatorControllerParameterType.Float) floats[parameter.name] = target.GetFloat(parameter.nameHash);
                    else if (parameter.type == AnimatorControllerParameterType.Int) ints[parameter.name] = target.GetInteger(parameter.nameHash);
                    else if (parameter.type == AnimatorControllerParameterType.Bool) bools[parameter.name] = target.GetBool(parameter.nameHash);
                }
                AnimatorStateInfo state = target.GetCurrentAnimatorStateInfo(0);
                previousState = state.fullPathHash; previousTime = state.normalizedTime;
            }
            target.runtimeAnimatorController = controller; target.enabled = true; target.applyRootMotion = false;
            target.Rebind(); target.Update(0f);
            foreach (AnimatorControllerParameter parameter in target.parameters)
            {
                if (parameter.type == AnimatorControllerParameterType.Float && floats.TryGetValue(parameter.name, out float f)) target.SetFloat(parameter.nameHash, f);
                else if (parameter.type == AnimatorControllerParameterType.Int && ints.TryGetValue(parameter.name, out int i)) target.SetInteger(parameter.nameHash, i);
                else if (parameter.type == AnimatorControllerParameterType.Bool && bools.TryGetValue(parameter.name, out bool b)) target.SetBool(parameter.nameHash, b);
            }
            if (previousState != 0 && target.HasState(0, previousState)) { target.Play(previousState, 0, previousTime); target.Update(0f); }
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
            renderers = instance != null ? instance.GetComponentsInChildren<SpriteRenderer>(true) : new[] { artwork };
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
            if (instance != null) { instance.SetActive(false); Object.Destroy(instance); }
            if (artwork != null) { artwork.enabled = originalRendererEnabled; artwork.sprite = originalSprite; artwork.color = originalColor; }
            if (baseAnimator != null && player != null && baseAnimator.transform != player.transform)
            { baseAnimator.runtimeAnimatorController = originalController; baseAnimator.enabled = originalAnimatorEnabled; }
        }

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
