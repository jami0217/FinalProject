using FinalProject.Gym.NPC;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FinalProject.Gym.Core
{
    // References to the independent core Canvas; no existing Canvas is repurposed.
    [DisallowMultipleComponent]
    public sealed class GymCoreUI : MonoBehaviour
    {
        public TMP_FontAsset chineseFont;
        public Image anxietyFill;
        public TMP_Text anxietyText;
        public Toggle reduceMotionToggle;
        public TMP_Text progressText;
        public TMP_Text stationStatusText;
        public GameObject progressPanel;
        public GameObject choicePanel;
        public TMP_Text choiceText;
        public Button talkButton;
        public Button ignoreButton;
        public GameObject dialoguePanel;
        public TMP_Text friendlyText;
        public Button dialogueCloseButton;
        public GameObject victoryPanel;
        public Button restartButton;
        public ThoughtBubbleUI thoughtUI;
        public AnxietyVignetteGraphic vignette;
        [Tooltip("Optional before Play: reuses the NPCOverheadDialogueView on this Canvas. The Editor setup tool saves this link.")]
        public NPCOverheadDialogueView overheadDialogue;
        [Tooltip("Apply the non-overlapping layout in Play mode, including an older saved core Canvas.")]
        public bool useResponsiveLayout = true;
        public GameObject interactionPanel;
        public TMP_Text interactionText;
        public GameObject equipmentPanel;
        public TMP_Text equipmentTitle;
        public TMP_Text equipmentDescription;
        public Button equipmentCompleteButton;
        public Button equipmentReturnButton;
        private GymGameBridge bridge;
        private GymGameManager game;
        private bool ownsPresentation;
        private bool previousPrompt;
        private bool previousMinigame;
        private readonly Vector3[] corners = new Vector3[4];

        public void Bind(GymGameBridge context)
        {
            ReleasePresentation();
            bridge = context; game = context.Game;
            EnsureViews();
            if (useResponsiveLayout) ApplyLayout();
            ApplyFont();
            if (overheadDialogue == null) overheadDialogue = GetComponent<NPCOverheadDialogueView>();
            if (overheadDialogue == null) overheadDialogue = gameObject.AddComponent<NPCOverheadDialogueView>();
            if (overheadDialogue.gameObject != gameObject || !overheadDialogue.Bind(this))
                Debug.LogError("NPC overhead UI could not bind. Check FriendlyDialogue, Title, FriendlyText and ContinueButton on this GymCoreCanvas, or run Tools/Gym/Initialize NPC Overhead UI (Reuse Existing).", this);
            previousPrompt = game.UseExternalInteractionPrompt;
            previousMinigame = game.UseExternalMiniGameUI;
            game.UseExternalInteractionPrompt = interactionPanel != null && interactionText != null;
            game.UseExternalMiniGameUI = equipmentPanel != null && equipmentTitle != null && equipmentDescription != null
                && equipmentCompleteButton != null && equipmentReturnButton != null;
            ownsPresentation = true;
            if (equipmentCompleteButton != null) equipmentCompleteButton.onClick.AddListener(CompleteEquipment);
            if (equipmentReturnButton != null) equipmentReturnButton.onClick.AddListener(ReturnEquipment);
            RefreshPresentation();
        }

        private void EnsureViews()
        {
            Color tint = new Color32(19, 36, 51, 245);
            if (interactionPanel == null)
            {
                RectTransform panel = GymCoreFactory.Panel("EquipmentPrompt", transform, new Vector2(0.22f, 0.025f), new Vector2(0.78f, 0.11f), tint);
                interactionPanel = panel.gameObject;
                interactionText = GymCoreFactory.Label("Prompt", panel, string.Empty, new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.98f), 24f);
            }
            if (equipmentPanel == null)
            {
                RectTransform root = GymCoreFactory.Rect("EquipmentMinigame", transform, Vector2.zero, Vector2.one);
                equipmentPanel = root.gameObject;
                AnxietyGameplayBackdrop.EnsureOn(root);
                RectTransform panel = GymCoreFactory.Panel("Panel", root, new Vector2(0.22f, 0.16f), new Vector2(0.78f, 0.82f), tint);
                equipmentTitle = GymCoreFactory.Label("Title", panel, string.Empty, new Vector2(0.05f, 0.74f), new Vector2(0.95f, 0.96f), 34f);
                equipmentDescription = GymCoreFactory.Label("Instructions", panel, string.Empty, new Vector2(0.08f, 0.42f), new Vector2(0.92f, 0.73f), 25f);
                equipmentCompleteButton = GymCoreFactory.Button("Complete", panel, "完成訓練並返回健身房", new Vector2(0.12f, 0.22f), new Vector2(0.88f, 0.36f));
                equipmentReturnButton = GymCoreFactory.Button("Return", panel, "返回健身房", new Vector2(0.12f, 0.045f), new Vector2(0.88f, 0.185f));
                root.SetAsFirstSibling();
            }
        }

        private void ApplyLayout()
        {
            Canvas canvas = GetComponent<Canvas>();
            if (canvas != null) { canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 280; }
            CanvasScaler scaler = GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1280f, 720f); scaler.matchWidthOrHeight = 0.5f;
            }
            Place(progressPanel, new Vector2(0.012f, 0.64f), new Vector2(0.25f, 0.985f));
            Place(choicePanel, new Vector2(0.72f, 0.38f), new Vector2(0.985f, 0.66f));
            Place(interactionPanel, new Vector2(0.22f, 0.025f), new Vector2(0.78f, 0.11f));
            if (thoughtUI != null)
            {
                // A nested Canvas saved at 100x100 must stretch over its parent before anchoring text.
                Place(thoughtUI.gameObject, Vector2.zero, Vector2.one);
                thoughtUI.transform.localScale = Vector3.one;
                Canvas thoughts = thoughtUI.GetComponent<Canvas>();
                if (thoughts != null) thoughts.overrideSorting = false;
                Transform panel = thoughtUI.transform.Find("ThoughtPanel");
                if (panel != null) Place(panel.gameObject, new Vector2(0.26f, 0.15f), new Vector2(0.70f, 0.32f));
            }
            Transform introStory = transform.Find("IntroStory");
            foreach (TMP_Text label in GetComponentsInChildren<TMP_Text>(true))
            {
                label.textWrappingMode = TextWrappingModes.Normal;
                if (introStory == null || !label.transform.IsChildOf(introStory))
                    label.enableAutoSizing = true;
                label.fontSizeMin = Mathf.Min(label.fontSizeMin, 14f);
                label.margin = new Vector4(4f, 3f, 4f, 3f);
                label.raycastTarget = false;
            }
        }

        private static void Place(GameObject target, Vector2 min, Vector2 max)
        {
            if (target == null || !(target.transform is RectTransform rect)) return;
            rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private void LateUpdate() { RefreshPresentation(); }
        private void RefreshPresentation()
        {
            if (!ownsPresentation || bridge == null || !bridge.isActiveAndEnabled || game == null) return;
            bool minigame = bridge.IsMinigameActive;
            bool modal = bridge.IsModal;
            bool legacy = minigame && !game.IsSquatMiniGameOpen;
            if (equipmentPanel != null) equipmentPanel.SetActive(legacy);
            if (legacy)
            {
                if (equipmentTitle != null) equipmentTitle.text = game.ActiveEquipmentName + "訓練";
                if (equipmentDescription != null) equipmentDescription.text = game.ActiveEquipmentDescription;
            }
            if (interactionPanel != null) interactionPanel.SetActive(!minigame && !modal && !string.IsNullOrEmpty(game.InteractionPrompt));
            if (interactionText != null) interactionText.text = game.InteractionPrompt;
            // Final display arbitration after keyboard input: no one-frame flash over a modal/minigame.
            if (minigame || modal)
            {
                if (choicePanel != null) choicePanel.SetActive(false);
                if (thoughtUI != null) thoughtUI.Hide();
                if (progressPanel != null) progressPanel.SetActive(false);
            }
        }

        // World labels yield to reserved readable HUD/message regions, while the E prompt keeps the equipment name.
        public bool OccludesScreenRect(Rect guiRect)
        {
            if (!ownsPresentation) return false;
            return Overlaps(progressPanel, guiRect) || Overlaps(choicePanel, guiRect) || Overlaps(interactionPanel, guiRect)
                || Overlaps(dialoguePanel, guiRect)
                || (overheadDialogue != null && overheadDialogue.FixedControls != null && Overlaps(overheadDialogue.FixedControls.gameObject, guiRect))
                || (anxietyText != null && Overlaps(anxietyText.transform.parent.gameObject, guiRect))
                || (reduceMotionToggle != null && Overlaps(reduceMotionToggle.gameObject, guiRect))
                || (thoughtUI != null && thoughtUI.IsVisible && thoughtUI.transform.Find("ThoughtPanel") != null
                    && Overlaps(thoughtUI.transform.Find("ThoughtPanel").gameObject, guiRect));
        }
        private bool Overlaps(GameObject panel, Rect guiRect)
        {
            if (panel == null || !panel.activeInHierarchy || !(panel.transform is RectTransform rect)) return false;
            rect.GetWorldCorners(corners);
            Rect screen = new Rect(corners[0].x, Screen.height - corners[2].y, corners[2].x - corners[0].x, corners[2].y - corners[0].y);
            return screen.Overlaps(guiRect);
        }
        public void CollectDialogueObstacles(List<RectTransform> results)
        {
            Add(anxietyText != null ? anxietyText.transform.parent : null);
            Add(reduceMotionToggle != null ? reduceMotionToggle.transform : null);
            Add(progressPanel != null ? progressPanel.transform : null);
            Add(choicePanel != null ? choicePanel.transform : null);
            Add(interactionPanel != null ? interactionPanel.transform : null);
            Add(equipmentPanel != null ? equipmentPanel.transform : null);
            Add(victoryPanel != null ? victoryPanel.transform : null);
            if (thoughtUI != null && thoughtUI.IsVisible) Add(thoughtUI.transform.Find("ThoughtPanel"));
            void Add(Transform item) { if (item is RectTransform rect && item.gameObject.activeInHierarchy) results.Add(rect); }
        }
        private void CompleteEquipment() { if (game != null && bridge != null && !bridge.IsPaused) game.CompleteActivePlaceholder(); }
        private void ReturnEquipment() { if (game != null && bridge != null && !bridge.IsPaused) game.ReturnFromPlaceholder(); }
        private void ReleasePresentation()
        {
            if (equipmentCompleteButton != null) equipmentCompleteButton.onClick.RemoveListener(CompleteEquipment);
            if (equipmentReturnButton != null) equipmentReturnButton.onClick.RemoveListener(ReturnEquipment);
            if (ownsPresentation && game != null)
            { game.UseExternalInteractionPrompt = previousPrompt; game.UseExternalMiniGameUI = previousMinigame; }
            ownsPresentation = false;
        }
        private void OnDisable() { ReleasePresentation(); HideWindows(); }
        private void OnEnable()
        {
            if (Application.isPlaying && bridge != null && bridge.isActiveAndEnabled && !ownsPresentation) Bind(bridge);
        }

        public void HideWindows()
        {
            if (choicePanel != null) choicePanel.SetActive(false);
            if (dialoguePanel != null) dialoguePanel.SetActive(false);
            if (overheadDialogue != null) overheadDialogue.HideConversation();
            if (victoryPanel != null) victoryPanel.SetActive(false);
            if (thoughtUI != null) thoughtUI.Hide();
            if (interactionPanel != null) interactionPanel.SetActive(false);
            if (equipmentPanel != null) equipmentPanel.SetActive(false);
        }
        public void ApplyFont()
        {
            TMP_FontAsset font = ChineseFontProvider.Resolve(chineseFont);
            ChineseFontProvider.ApplyToChildren(transform, font);
            if (font != null && thoughtUI != null) thoughtUI.SetFont(font);
        }
    }
}
