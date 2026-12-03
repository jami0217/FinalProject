using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FinalProject.Gym.Core
{
    [DefaultExecutionOrder(1000), DisallowMultipleComponent]
    public sealed class NPCOverheadDialogueView : MonoBehaviour
    {
        [SerializeField, Tooltip("Optional: uses the anxiety gameplay camera, then Main Camera. An assigned camera is preserved by the setup tool.")]
        private Camera gameplayCamera;
        [SerializeField, Min(180f)] private float maximumWidth = 380f;
        [SerializeField, Range(1, 8)] private int maximumLines = 4;
        [SerializeField, Range(16f, 32f)] private float bodyFontSize = 22f;
        [SerializeField, Min(0f)] private float screenPadding = 12f;
        [SerializeField, Min(0f)] private float headGap = 8f;
        [SerializeField] private bool showSpeakerMarker = true;
        [SerializeField, Tooltip("Optional before Play: bound from GymCoreUI.DialoguePanel (FriendlyDialogue).")]
        private RectTransform speechPanel;
        [SerializeField, Tooltip("Optional before Play: reuses FriendlyDialogue/Title; creates a name label only if absent.")]
        private TMP_Text speakerName;
        [SerializeField, Tooltip("Optional before Play: bound from GymCoreUI.FriendlyText.")]
        private TMP_Text message;
        [SerializeField, Tooltip("Optional before Play: reuses or creates NPCDialogueControls in this same Canvas.")]
        private RectTransform fixedControls;
        private GymCoreUI ui;
        private RectTransform canvasRect;
        private NPCSpeechBubbleGraphic background;
        private RectTransform marker;
        private TMP_Text controlsLabel;
        private TMP_Text buttonLabel;
        private GymVeteranNPC speaker;
        private GymVeteranNPC candidate;
        private string shortcut;
        private string cancelShortcut;
        private TMP_Text noticeLabel;
        private bool bound;
        private int page = 1;
        private int pageCount = 1;
        private float measuredWidth;
        private float measuredCanvasHeight;
        private int measuredLines;
        private readonly List<RectTransform> reserved = new List<RectTransform>();
        private readonly List<NPCDialogueRect> obstacles = new List<NPCDialogueRect>();
        private readonly Vector3[] corners = new Vector3[4];
        public bool IsReady => bound && isActiveAndEnabled && ui != null && canvasRect != null && background != null && marker != null
            && speechPanel != null && speakerName != null && message != null && fixedControls != null;
        public bool IsBound => bound;
        public RectTransform FixedControls => fixedControls;
        public GymVeteranNPC Speaker => speaker;
        public bool HasPresentedCurrentPage { get; private set; }

        public bool Bind(GymCoreUI view)
        {
            bound = false;
            if (view == null || view.gameObject != gameObject) return false;
            ui = view;
            canvasRect = view.transform as RectTransform;
            speechPanel = view.dialoguePanel != null ? view.dialoguePanel.transform as RectTransform : null;
            message = view.friendlyText;
            if (canvasRect == null || speechPanel == null || message == null || view.dialogueCloseButton == null
                || speechPanel == canvasRect || !speechPanel.IsChildOf(canvasRect) || !message.transform.IsChildOf(speechPanel)
                || !view.dialogueCloseButton.transform.IsChildOf(canvasRect)) return false;
            if (speakerName == null)
            {
                Transform title = speechPanel.Find("Title") ?? speechPanel.Find("SpeakerName");
                if (title != null) speakerName = title.GetComponent<TMP_Text>();
                if (title != null && !(title is RectTransform)) return false;
                if (speakerName == null && title != null) speakerName = title.gameObject.AddComponent<TextMeshProUGUI>();
                if (speakerName == null) speakerName = GymCoreFactory.Label("SpeakerName", speechPanel, string.Empty, Vector2.zero, Vector2.one, 20f);
            }
            if (speakerName == message || !speakerName.transform.IsChildOf(speechPanel)) return false;
            Image oldBackground = speechPanel.GetComponent<Image>();
            if (oldBackground != null) { oldBackground.color = Color.clear; oldBackground.raycastTarget = false; }
            if (background == null)
            {
                Transform existing = speechPanel.Find("RoundedSpeechBackground");
                if (existing != null)
                {
                    if (!(existing is RectTransform)) return false;
                    background = existing.GetComponent<NPCSpeechBubbleGraphic>();
                    if (background == null) background = existing.gameObject.AddComponent<NPCSpeechBubbleGraphic>();
                }
            }
            if (background == null)
            {
                RectTransform rect = GymCoreFactory.Rect("RoundedSpeechBackground", speechPanel, Vector2.zero, Vector2.one);
                background = rect.gameObject.AddComponent<NPCSpeechBubbleGraphic>();
                background.color = new Color32(248, 242, 218, 252); background.raycastTarget = false;
                rect.SetAsFirstSibling();
            }
            background.color = new Color32(248, 242, 218, 252); background.raycastTarget = false;
            if (fixedControls == null)
            {
                Transform existing = canvasRect.Find("NPCDialogueControls");
                if (existing != null)
                {
                    if (!(existing is RectTransform)) return false;
                    fixedControls = (RectTransform)existing;
                }
            }
            if (fixedControls == null)
            {
                fixedControls = GymCoreFactory.Panel("NPCDialogueControls", canvasRect,
                    new Vector2(0.32f, 0.025f), new Vector2(0.68f, 0.13f), new Color32(19, 36, 51, 245));
                controlsLabel = GymCoreFactory.Label("SpeakerAndPage", fixedControls, string.Empty,
                    new Vector2(0.02f, 0.73f), new Vector2(0.98f, 0.99f), 16f);
            }
            if (!fixedControls.IsChildOf(canvasRect) || fixedControls.IsChildOf(speechPanel) || fixedControls == canvasRect) return false;
            if (controlsLabel == null)
            {
                Transform existing = fixedControls.Find("SpeakerAndPage");
                if (existing != null)
                {
                    if (!(existing is RectTransform)) return false;
                    controlsLabel = existing.GetComponent<TMP_Text>();
                    if (controlsLabel == null) controlsLabel = existing.gameObject.AddComponent<TextMeshProUGUI>();
                }
                else controlsLabel = GymCoreFactory.Label("SpeakerAndPage", fixedControls, string.Empty,
                    new Vector2(0.02f, 0.73f), new Vector2(0.98f, 0.99f), 16f);
            }
            if (controlsLabel != null) { controlsLabel.margin = Vector4.zero; controlsLabel.fontSizeMin = 14f; }
            view.dialogueCloseButton.transform.SetParent(fixedControls, false);
            Stretch((RectTransform)view.dialogueCloseButton.transform, new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.71f));
            buttonLabel = view.dialogueCloseButton.GetComponentInChildren<TMP_Text>(true);
            if (marker == null)
            {
                Transform existing = canvasRect.Find("NPCSpeakerMarker");
                if (existing != null)
                {
                    if (!(existing is RectTransform)) return false;
                    marker = (RectTransform)existing;
                }
            }
            if (marker == null)
            {
                marker = GymCoreFactory.Rect("NPCSpeakerMarker", canvasRect, canvasRect.pivot, canvasRect.pivot);
            }
            marker.sizeDelta = new Vector2(24f, 32f);
            marker.localRotation = Quaternion.identity;
            Image oldMarker = marker.GetComponent<Image>();
            if (oldMarker != null) oldMarker.enabled = false;
            if (noticeLabel == null && marker.Find("Notice") != null)
            {
                Transform existing = marker.Find("Notice");
                if (!(existing is RectTransform)) return false;
                noticeLabel = existing.GetComponent<TMP_Text>();
                if (noticeLabel == null) noticeLabel = existing.gameObject.AddComponent<TextMeshProUGUI>();
            }
            if (noticeLabel == null) noticeLabel = GymCoreFactory.Label("Notice", marker, "!", Vector2.zero, Vector2.one, 32f);
            noticeLabel.text = "!"; noticeLabel.enableAutoSizing = false; noticeLabel.margin = Vector4.zero;
            noticeLabel.fontStyle = FontStyles.Bold; noticeLabel.color = new Color32(255, 195, 55, 255);
            ChineseFontProvider.ApplyToChildren(marker, ui.chineseFont);
            speechPanel.anchorMin = speechPanel.anchorMax = canvasRect.pivot;
            speechPanel.pivot = Vector2.zero; speechPanel.localScale = Vector3.one;
            speechPanel.localRotation = Quaternion.identity;
            speakerName.alignment = TextAlignmentOptions.MidlineLeft;
            speakerName.fontStyle = FontStyles.Bold;
            speakerName.fontSizeMin = 15f; speakerName.fontSizeMax = 20f; speakerName.enableAutoSizing = true;
            speakerName.textWrappingMode = TextWrappingModes.NoWrap;
            speakerName.overflowMode = TextOverflowModes.Ellipsis;
            speakerName.color = new Color32(99, 66, 17, 255); speakerName.margin = Vector4.zero; speakerName.richText = false;
            speakerName.rectTransform.anchorMin = new Vector2(0f, 1f);
            speakerName.rectTransform.anchorMax = Vector2.one;
            speakerName.rectTransform.offsetMin = new Vector2(16f, -40f);
            speakerName.rectTransform.offsetMax = new Vector2(-16f, -12f);
            message.alignment = TextAlignmentOptions.TopLeft; message.enableAutoSizing = false;
            message.fontSize = bodyFontSize; message.textWrappingMode = TextWrappingModes.Normal;
            message.overflowMode = TextOverflowModes.Page; message.margin = Vector4.zero; message.richText = false;
            message.maxVisibleLines = int.MaxValue; message.color = new Color32(37, 40, 45, 255);
            Stretch(message.rectTransform, Vector2.zero, Vector2.one);
            message.rectTransform.offsetMin = new Vector2(16f, 18f);
            message.rectTransform.offsetMax = new Vector2(-16f, -48f);
            speakerName.raycastTarget = message.raycastTarget = false;
            ChineseFontProvider.ApplyToChildren(speechPanel, ui.chineseFont);
            ChineseFontProvider.ApplyToChildren(fixedControls, ui.chineseFont);
            bound = true;
            HideConversation();
            return true;
        }

        public void SetCandidate(GymVeteranNPC value)
        {
            if (speaker != null) return;
            candidate = value;
            // Waiting only marks the invitation. Dialogue is revealed by ShowConversation
            // after the player accepts; no friendly line is exposed before that choice.
            if (speechPanel != null) speechPanel.gameObject.SetActive(false);
            if (fixedControls != null) fixedControls.gameObject.SetActive(false);
            if (speakerName != null) speakerName.text = string.Empty;
            if (message != null) message.text = string.Empty;
        }
        public bool ShowConversation(GymVeteranNPC owner, string words, string continueShortcut, string declineShortcut = "Q")
        {
            if (!IsReady || owner == null) return false;
            speaker = owner; candidate = null; shortcut = continueShortcut; cancelShortcut = declineShortcut;
            HasPresentedCurrentPage = false;
            speakerName.text = owner.DisplayName;
            message.text = words; message.pageToDisplay = page = 1;
            measuredWidth = 0f;
            speechPanel.gameObject.SetActive(true); fixedControls.gameObject.SetActive(true);
            speechPanel.SetAsLastSibling(); fixedControls.SetAsLastSibling(); marker.SetAsLastSibling();
            Resize(); UpdateControls();
            return true;
        }
        public bool AdvancePage()
        {
            if (speaker == null || page >= pageCount) return false;
            message.pageToDisplay = ++page; HasPresentedCurrentPage = false; UpdateControls(); return true;
        }
        public void HideConversation()
        {
            speaker = null; candidate = null;
            HasPresentedCurrentPage = false;
            if (speechPanel != null) speechPanel.gameObject.SetActive(false);
            if (fixedControls != null) fixedControls.gameObject.SetActive(false);
            if (marker != null) marker.gameObject.SetActive(false);
        }
        private void UpdateControls()
        {
            if (speaker == null) return;
            if (controlsLabel != null) controlsLabel.text = speaker.DisplayName + (pageCount > 1 ? $"　{page}/{pageCount}" : "　友善對話")
                + $"　[{cancelShortcut}/Esc] 離開";
            if (buttonLabel != null) buttonLabel.text = page < pageCount ? $"下一頁 [{shortcut}]" : $"繼續訓練 [{shortcut}]";
        }
        private void Resize()
        {
            float width = Mathf.Min(maximumWidth, canvasRect.rect.width * 0.65f);
            width = Mathf.Min(width, Mathf.Max(100f, canvasRect.rect.width - screenPadding * 2f));
            if (Mathf.Abs(width - measuredWidth) < 0.5f && Mathf.Abs(canvasRect.rect.height - measuredCanvasHeight) < 0.5f
                && measuredLines == maximumLines && Mathf.Approximately(message.fontSize, bodyFontSize)) return;
            measuredWidth = width;
            measuredCanvasHeight = canvasRect.rect.height; measuredLines = maximumLines;
            message.fontSize = bodyFontSize;
            float lineHeight = message.font != null ? message.font.faceInfo.lineHeight / Mathf.Max(1f, message.font.faceInfo.pointSize) * bodyFontSize : bodyFontSize * 1.45f;
            lineHeight = Mathf.Max(bodyFontSize, lineHeight);
            float preferred = message.GetPreferredValues(message.text, width - 32f, Mathf.Infinity).y;
            float bodyHeight = Mathf.Clamp(preferred, lineHeight, Mathf.Max(lineHeight, Mathf.Min(lineHeight * maximumLines, canvasRect.rect.height * 0.45f - 72f)));
            speechPanel.sizeDelta = new Vector2(width, bodyHeight + 72f);
            message.ForceMeshUpdate(true, true);
            pageCount = Mathf.Max(1, message.textInfo.pageCount);
            page = Mathf.Clamp(page, 1, pageCount); message.pageToDisplay = page;
            UpdateControls();
        }

        private void LateUpdate()
        {
            if (!IsReady || ui == null) return;
            GymGameBridge bridge = GymGameBridge.Instance;
            bool suppressed = bridge == null || !bridge.isActiveAndEnabled || !ui.isActiveAndEnabled
                || bridge.IsPaused || bridge.IsMinigameActive || bridge.IsVictoryVisible;
            GymVeteranNPC owner = speaker != null ? speaker : candidate != null ? candidate : bridge != null ? bridge.EncounterOwner : null;
            bool talking = speaker != null;
            fixedControls.gameObject.SetActive(talking && !suppressed);
            if (suppressed || owner == null || !owner.isActiveAndEnabled)
            { HideVisuals(); return; }
            Camera camera = gameplayCamera != null ? gameplayCamera
                : bridge.Effects != null && bridge.Effects.GameplayCamera != null ? bridge.Effects.GameplayCamera : Camera.main;
            if (camera == null || !camera.isActiveAndEnabled) { HideVisuals(); return; }
            // Anxiety effects offset the render matrix only during rendering. In LateUpdate this is
            // the restored, unshaken camera, so the bubble and the fixed controls never inherit shake.
            Vector3 headPixel = camera.WorldToScreenPoint(owner.DialogueHeadPosition);
            if (headPixel.z <= 0f || !camera.pixelRect.Contains(headPixel)) { HideVisuals(); return; }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, headPixel, null, out Vector2 head);
            CollectObstacles();
            NPCDialogueRect noticeRect = new NPCDialogueRect(head.x - 12f, head.y + 3f, 24f, 32f);
            bool markerClear = canvasRect.rect.Contains(new Vector2(noticeRect.X, noticeRect.Y))
                && canvasRect.rect.Contains(new Vector2(noticeRect.Right, noticeRect.Top));
            foreach (NPCDialogueRect obstacle in obstacles) if (obstacle.Overlaps(noticeRect, 3f)) { markerClear = false; break; }
            bool showNotice = showSpeakerMarker && markerClear && !talking && owner.IsAnxietySource;
            marker.gameObject.SetActive(showNotice);
            marker.anchoredPosition = head + new Vector2(0f, 19f);
            if (showNotice) obstacles.Add(noticeRect);
            if (!talking) { speechPanel.gameObject.SetActive(false); return; }
            speakerName.text = owner.DisplayName;
            Resize();
            Rect safePixels = Screen.safeArea;
            if (safePixels.width <= 0f || safePixels.height <= 0f) safePixels = new Rect(0f, 0f, Screen.width, Screen.height);
            Rect pixels = camera.pixelRect;
            Vector2 bottom = Vector2.Max(safePixels.min, pixels.min), top = Vector2.Min(safePixels.max, pixels.max);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, bottom, null, out Vector2 localMin);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, top, null, out Vector2 localMax);
            Vector3 anchorPixel = camera.WorldToScreenPoint(owner.DialogueHeadPosition + owner.DialogueOffset);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, anchorPixel, null, out Vector2 anchor);
            NPCDialogueRect viewport = new NPCDialogueRect(localMin.x, localMin.y, localMax.x - localMin.x, localMax.y - localMin.y);
            if (!NPCDialoguePlacement.TryPlace(anchor.x, anchor.y, speechPanel.sizeDelta.x, speechPanel.sizeDelta.y,
                viewport, obstacles, screenPadding, headGap, out NPCDialogueRect placement))
            { speechPanel.gameObject.SetActive(false); return; }
            speechPanel.gameObject.SetActive(true);
            speechPanel.anchoredPosition = new Vector2(placement.X, placement.Y);
            if (talking) HasPresentedCurrentPage = true;
            bool above = placement.Y + placement.Height * 0.5f >= head.y;
            background.PointAt(head.x - placement.X, !above);
        }
        private void CollectObstacles()
        {
            reserved.Clear(); obstacles.Clear();
            ui.CollectDialogueObstacles(reserved);
            if (fixedControls.gameObject.activeInHierarchy) reserved.Add(fixedControls);
            foreach (RectTransform rect in reserved)
            {
                if (rect == null || !rect.gameObject.activeInHierarchy || rect == speechPanel) continue;
                rect.GetWorldCorners(corners);
                Vector3 min = canvasRect.InverseTransformPoint(corners[0]), max = canvasRect.InverseTransformPoint(corners[2]);
                obstacles.Add(new NPCDialogueRect(min.x, min.y, max.x - min.x, max.y - min.y));
            }
        }
        private void HideVisuals()
        {
            speechPanel.gameObject.SetActive(false);
            if (marker != null) marker.gameObject.SetActive(false);
        }
        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private void OnDisable() { HideConversation(); }
    }
}
