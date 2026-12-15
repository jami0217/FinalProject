using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FinalProject.Gym.Core
{
    [DefaultExecutionOrder(-125), DisallowMultipleComponent]
    public sealed class AdamTransformationController : MonoBehaviour
    {
        [Header("Existing Player / Visual References")]
        [SerializeField] private Player player;
        [SerializeField] private Transform playerVisualRoot;
        [SerializeField] private SpriteRenderer playerVisualSpriteRenderer;
        [SerializeField] private Animator playerVisualAnimator;
        [Header("Adam Stages (0 / 2 / 4 Different Stations)")]
        [SerializeField] private AdamTransformationStage stage0 = new AdamTransformationStage("初始 Adam") { message = string.Empty };
        [SerializeField] private AdamTransformationStage stage1 = new AdamTransformationStage("初階增肌 Adam");
        [SerializeField] private AdamTransformationStage stage2 = new AdamTransformationStage("進階增肌 Adam") { message = "Adam 又變得更強壯了！" };
        [Header("Presentation")]
        [SerializeField, Tooltip("跳過的器材仍算正式進度。關閉時，只排除使用 SkipStation / Skipped 來源標記的器材。")]
        private bool countSkippedAsCompleted = true;
        [SerializeField, Tooltip("用玩家位置變化驅動 Idle_Down/Run_Down 等方向動畫，並更新存在的 Speed/MoveX/MoveY/IsWalking 參數。有自己的動畫驅動器時可關閉。")]
        private bool driveAnimationFromMovement = true;
        [SerializeField, Min(0f)] private float quietSecondsBeforeEffect = 0.6f;
        [SerializeField, Min(0f)] private float quietSecondsAfterEffect = 0.6f;
        [SerializeField, Range(1f, 1.5f)] private float visualPulseScale = 1.12f;
        [SerializeField] private Vector3 vfxOffset = new Vector3(0f, 0.15f, 0f);
        [SerializeField, Tooltip("選填。必須是玩家底下的專用 AudioSource；留空會在需要音效時建立專用音源。")]
        private AudioSource transformationSfxSource;
        [SerializeField, Range(0f, 1f)] private float transformationSfxVolume = 0.8f;
        [SerializeField] private bool logTransformations = true;
#if UNITY_EDITOR
        [SerializeField] private bool enableEditorPreview = true;
#endif
        private GymGameBridge bridge;
        private AdamGrowthSession session;
        private AdamVisualAppearance visual;
        private AdamTransformationPresentation presentation;
        private bool started, bound, playing, previewing, switched;
        private int playingStage;
        private float quietSince = -1f, nextAllowedTime, elapsed, duration, flashDuration;
        public bool IsPlaying => playing;
        public int CurrentStage => session != null ? session.PresentedStage : 0;
        public int PendingCount => session != null ? session.PendingCount : 0;
        public int EligibleCompletedCount => session != null ? session.EligibleCompletedCount : 0;
        public bool CountSkippedAsCompleted => countSkippedAsCompleted;

        private void Start() { started = true; Bind(); }
        private void OnEnable() { if (Application.isPlaying && started) Bind(); }
        private void Bind()
        {
            if (player == null) player = GetComponentInParent<Player>();
            if (playerVisualSpriteRenderer == null && player != null) playerVisualSpriteRenderer = player.GetComponentInChildren<SpriteRenderer>(true);
            if (player == null || playerVisualSpriteRenderer == null
                || !playerVisualSpriteRenderer.transform.IsChildOf(player.transform))
            {
                Debug.LogWarning("[AdamGrowth] 請指定既有 Player 與其美術 SpriteRenderer，或執行 Tools/Gym/Initialize Adam Transformation (Reuse Existing Player)。", this);
                return;
            }
            if (playerVisualAnimator != null && (playerVisualAnimator.transform == player.transform
                || !playerVisualAnimator.transform.IsChildOf(player.transform)))
            { Debug.LogWarning("[AdamGrowth] Animator 必須位於玩家的純美術子物件；不會停用或修改 Player 根物件的 Animator。", this); return; }
            if (playerVisualRoot == null) playerVisualRoot = playerVisualSpriteRenderer.transform;
            if (!playerVisualRoot.IsChildOf(player.transform))
            { Debug.LogWarning("[AdamGrowth] Visual Root 必須位於既有玩家底下。", this); return; }
            stage0 = stage0 ?? new AdamTransformationStage("初始 Adam");
            stage1 = stage1 ?? new AdamTransformationStage("初階增肌 Adam");
            stage2 = stage2 ?? new AdamTransformationStage("進階增肌 Adam");
            if (visual == null) visual = new AdamVisualAppearance(player, playerVisualSpriteRenderer, playerVisualAnimator,
                playerVisualRoot, new[] { stage0, stage1, stage2 });
            session = AdamGrowthSession.EnsureOn(GymGameManager.EnsureInstance());
            if (!session.RegisterPresenter(this, countSkippedAsCompleted))
            { Debug.LogWarning("[AdamGrowth] 已有另一位玩家負責變身，忽略重複的顯示器。", this); return; }
            session.SessionReset -= OnRoundReset; session.SessionReset += OnRoundReset;
            presentation?.Dispose();
            presentation = new AdamTransformationPresentation(player, visual, transformationSfxSource,
                Mathf.Clamp01(Finite(transformationSfxVolume, 0.8f)), vfxOffset, Mathf.Clamp(Finite(visualPulseScale, 1.12f), 1f, 1.5f));
            bound = true; quietSince = -1f;
            RestoreAppearanceSilently();
        }

        private void Update()
        {
            if (!bound || session == null || player == null)
            { if (playing) EndPresentation(); return; }
            bridge = FindBridge();
            if (!session.isActiveAndEnabled)
            { if (playing) EndPresentation(); return; }
            if (!session.HasPresenter)
            { session.RegisterPresenter(this, countSkippedAsCompleted); RestoreAppearanceSilently(); }
            session.SetCountingPolicy(this, countSkippedAsCompleted);
            if (playing)
            {
                // External scene changes may interrupt the effect, but the committed stage survives.
                if (bridge == null || bridge.IsDialogueOpen || bridge.IsMinigameActive
                    || SceneManager.GetActiveScene() != player.gameObject.scene)
                { EndPresentation(); return; }
                elapsed += Time.unscaledDeltaTime;
                try
                {
                    if (!switched && elapsed >= flashDuration)
                    {
                        visual.Apply(playingStage);
                        presentation.CaptureScaleBase();
                        switched = true;
                    }
                    presentation.Tick(elapsed, duration, flashDuration);
                    if (elapsed >= duration) EndPresentation();
                }
                catch (Exception error) { Debug.LogException(error, this); EndPresentation(); }
                return;
            }
            if (!session.HasPending || !CanPresent() || Time.unscaledTime < nextAllowedTime)
            { quietSince = -1f; return; }
            if (quietSince < 0f) quietSince = Time.unscaledTime;
            if (Time.unscaledTime - quietSince >= Mathf.Max(0f, Finite(quietSecondsBeforeEffect, 0.6f))) PlayTransformationOnce();
        }

        private void LateUpdate() { if (bound && visual != null) visual.DriveAnimation(driveAnimationFromMovement, Time.deltaTime); }
        private GymGameBridge FindBridge()
        {
            GymGameBridge core = GymGameBridge.Instance;
            return core != null && core.gameObject.scene == player.gameObject.scene && core.Player == player ? core : null;
        }
        private bool CanPresent()
        {
            bridge = FindBridge();
            if (playing || bridge == null || !bridge.isActiveAndEnabled || bridge.IsPaused || bridge.IsDialogueOpen
                || bridge.IsMinigameActive || (bridge.Anxiety != null && bridge.Anxiety.HasReflection)
                || bridge.UI == null || !bridge.UI.isActiveAndEnabled || !player.gameObject.activeInHierarchy
                || SceneManager.GetActiveScene() != player.gameObject.scene) return false;
            Canvas canvas = bridge.UI.GetComponent<Canvas>();
            if (canvas == null || !canvas.isActiveAndEnabled) return false;
            GymVeteranNPC visitor = bridge.EncounterOwner;
            if (!bridge.Progress.AllCompleted && visitor != null && visitor.State != VeteranState.Leaving
                && visitor.State != VeteranState.Cooldown && visitor.State != VeteranState.Wandering) return false;
            return true;
        }

        public void RestoreAppearanceSilently()
        { if (visual != null && !playing) visual.Apply(CurrentStage); }
        public bool PlayTransformationOnce()
        {
            if (!bound || !CanPresent() || !session.TryBeginTransformation(this, out int stage)) return false;
            BeginPresentation(stage, false); return true;
        }

        private void BeginPresentation(int stage, bool preview)
        {
            playing = true; previewing = preview; playingStage = stage; switched = false; elapsed = 0f; quietSince = -1f;
            AdamTransformationStage definition = stage == 1 ? stage1 : stage2;
            duration = Mathf.Clamp(Finite(definition.effectDuration, 1.2f), 0.1f, 30f);
            flashDuration = Mathf.Clamp(Finite(definition.flashDuration, 0.18f), 0f, duration * 0.5f);
            bridge.RefreshInteractionLock();
            try
            {
                presentation.Begin(definition, bridge.UI);
                if (flashDuration <= 0f)
                {
                    visual.Apply(stage);
                    presentation.CaptureScaleBase();
                    switched = true;
                }
                if (logTransformations) Debug.Log($"[AdamGrowth] {(preview ? "Preview" : "Transform")} Stage {stage}, official={bridge.Progress.CompletedCount}/5, eligible={EligibleCompletedCount}, effect={duration:F2}s", this);
            }
            catch (Exception error) { Debug.LogException(error, this); EndPresentation(); }
        }

        private void EndPresentation()
        {
            if (!playing) return;
            // Clear the lock in finally even if a user-supplied animation asset fails during application.
            try
            {
                presentation?.End();
                if (previewing || !switched) visual?.Apply(previewing ? CurrentStage : playingStage);
            }
            finally
            {
                playing = false; previewing = false; switched = false;
                session?.ReleasePresentation(this);
                nextAllowedTime = Time.unscaledTime + Mathf.Max(0f, Finite(quietSecondsAfterEffect, 0.6f));
                quietSince = -1f;
                if (bridge != null && bridge.isActiveAndEnabled) bridge.RefreshInteractionLock();
            }
        }
        private void OnRoundReset()
        {
            presentation?.End(); playing = previewing = false; quietSince = -1f;
            session?.ReleasePresentation(this); nextAllowedTime = 0f;
            RestoreAppearanceSilently();
            if (bridge != null && bridge.isActiveAndEnabled) bridge.RefreshInteractionLock();
        }
        private void OnDisable()
        {
            try { EndPresentation(); }
            finally
            {
                presentation?.Dispose(); presentation = null;
                if (session != null) { session.SessionReset -= OnRoundReset; session.UnregisterPresenter(this); }
                bound = false;
                if (bridge != null && bridge.isActiveAndEnabled) bridge.RefreshInteractionLock();
            }
        }
        private void OnDestroy() { visual?.Dispose(); }
        private static float Finite(float value, float fallback)
        { return float.IsNaN(value) || float.IsInfinity(value) ? fallback : value; }

#if UNITY_EDITOR
        public bool PreviewTransformation(int stage)
        {
            if (!Application.isPlaying || !enableEditorPreview || stage < 1 || stage > 2 || !bound || !CanPresent()
                || !session.TryBeginPreview(this)) return false;
            BeginPresentation(stage, true); return true;
        }
        public void ConfigureEditorReferences(Player existingPlayer, Transform root, SpriteRenderer renderer, Animator animator)
        {
            player = existingPlayer; playerVisualRoot = root; playerVisualSpriteRenderer = renderer; playerVisualAnimator = animator;
            if (stage0 == null) stage0 = new AdamTransformationStage("初始 Adam");
            if (stage0.appearanceSprite == null && stage0.animatorController == null && stage0.visualOnlyPrefab == null)
            { stage0.appearanceSprite = renderer.sprite; stage0.animatorController = animator != null ? animator.runtimeAnimatorController : null; }
        }
        public static void CopyRendererForEditor(SpriteRenderer source, SpriteRenderer target) => AdamVisualAppearance.CopyRenderer(source, target);
        public static bool ValidateVisualPrefab(GameObject prefab, out string problem) => AdamVisualAppearance.IsVisualOnly(prefab, out problem);
#endif
    }
}
