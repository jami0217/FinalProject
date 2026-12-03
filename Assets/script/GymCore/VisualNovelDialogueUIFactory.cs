using System;
using FinalProject.Gym.NPC;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FinalProject.Gym.Core
{
    public static class VisualNovelDialogueUIFactory
    {
        public static bool Ensure(VisualNovelDialogueView view)
        {
            // Reject foreign references before creating or changing anything. In particular,
            // a dragged gym RectTransform must never make the repair tool edit that scene.
            foreach (Component item in new Component[] { view.safeArea, view.background, view.portrait,
                view.anxietyFill, view.portraitPlaceholder, view.speakerName, view.dialogueText,
                view.continueHint, view.anxietyText, view.continueButton, view.friendlyButton,
                view.declineButton, view.reduceMotion, view.reflectionUI })
                if (item != null && !item.transform.IsChildOf(view.transform)) return false;
            foreach (GameObject item in new[] { view.npcPanel, view.reflectionPanel, view.choicePanel })
                if (item != null && !item.transform.IsChildOf(view.transform)) return false;
            view.dialogueCanvas = view.GetComponent<Canvas>();
            if (view.dialogueCanvas == null || !(view.transform is RectTransform)) return false;
            view.dialogueCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            view.dialogueCanvas.sortingOrder = 500;
            CanvasScaler scaler = view.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1280f, 720f); scaler.matchWidthOrHeight = 0.5f;
            }
            if (view.background == null) view.background = Picture(view.transform, "GymBackground", Vector2.zero, Vector2.one, new Color(0.035f, 0.065f, 0.09f, 0.65f));
            if (view.safeArea == null) view.safeArea = Rect(view.transform, "SafeArea", Vector2.zero, Vector2.one);
            if (view.portrait == null)
            {
                view.portrait = Picture(view.safeArea, "NPCPortrait", new Vector2(0.2f, 0.34f), new Vector2(0.8f, 0.91f), Color.white);
                view.portrait.preserveAspect = true;
            }
            if (view.portrait.sprite == null) view.portrait.enabled = false;
            if (view.portraitPlaceholder == null)
            {
                RectTransform rect = Rect(view.safeArea, "PortraitPlaceholder", new Vector2(0.30f, 0.34f), new Vector2(0.70f, 0.91f));
                view.portraitPlaceholder = rect.GetComponent<VisualNovelPortraitGraphic>();
                if (view.portraitPlaceholder == null)
                { view.portraitPlaceholder = rect.gameObject.AddComponent<VisualNovelPortraitGraphic>(); view.portraitPlaceholder.color = new Color(0.4f, 0.7f, 0.7f); }
                view.portraitPlaceholder.raycastTarget = false;
            }
            Color paper = new Color32(247, 241, 222, 245);
            if (view.npcPanel == null) view.npcPanel = Picture(view.safeArea, "DialoguePanel", Vector2.zero, new Vector2(1f, 0.33f), paper).gameObject;
            if (view.speakerName == null)
            {
                Image tag = Picture(view.npcPanel.transform, "NamePlate", new Vector2(0.025f, 0.83f), new Vector2(0.43f, 0.99f), new Color32(24, 60, 66, 255));
                view.speakerName = Label(tag.transform, "SpeakerName", "健身老手", Vector2.zero, Vector2.one, 26f, Color.white);
                view.speakerName.alignment = TextAlignmentOptions.MidlineLeft;
            }
            if (view.dialogueText == null) view.dialogueText = Label(view.npcPanel.transform, "DialogueText", string.Empty,
                new Vector2(0.035f, 0.22f), new Vector2(0.965f, 0.79f), 26f, new Color32(33, 44, 46, 255));
            if (view.continueHint == null) view.continueHint = Label(view.npcPanel.transform, "ContinueHint", "E／Space／點擊：繼續",
                new Vector2(0.035f, 0.025f), new Vector2(0.72f, 0.18f), 17f, new Color32(74, 91, 91, 255));
            if (view.continueButton == null) view.continueButton = Button(view.npcPanel.transform, "ContinueButton", "繼續 [E]",
                new Vector2(0.77f, 0.025f), new Vector2(0.97f, 0.18f));
            if (view.choicePanel == null) view.choicePanel = Rect(view.npcPanel.transform, "Choices", new Vector2(0.70f, 0.22f), new Vector2(0.97f, 0.79f)).gameObject;
            if (view.friendlyButton == null) view.friendlyButton = Button(view.choicePanel.transform, "FriendlyReply", "友善回應 [E]", new Vector2(0f, 0.55f), Vector2.one);
            if (view.declineButton == null) view.declineButton = Button(view.choicePanel.transform, "DeclineReply", "先不聊了 [Q]", Vector2.zero, new Vector2(1f, 0.45f));

            if (view.reflectionPanel == null) view.reflectionPanel = Picture(view.safeArea, "ReflectionPanel", Vector2.zero,
                new Vector2(1f, 0.33f), new Color32(20, 45, 59, 248)).gameObject;
            Label(view.reflectionPanel.transform, "InnerThoughtName", "內心話", new Vector2(0.035f, 0.83f), new Vector2(0.45f, 0.99f), 24f, new Color32(245, 214, 147, 255));
            TMP_Text reflectionText = Label(view.reflectionPanel.transform, "ReflectionText", string.Empty,
                new Vector2(0.035f, 0.22f), new Vector2(0.965f, 0.79f), 26f, new Color32(237, 243, 239, 255));
            reflectionText.fontStyle = FontStyles.Italic;
            Label(view.reflectionPanel.transform, "ReflectionHint", "內心話自動播放，讀完後才緩和焦慮。",
                new Vector2(0.035f, 0.025f), new Vector2(0.965f, 0.18f), 17f, new Color32(164, 193, 197, 255));
            if (view.reflectionUI == null)
            {
                view.reflectionUI = view.reflectionPanel.GetComponent<ThoughtBubbleUI>();
                if (view.reflectionUI == null) view.reflectionUI = view.reflectionPanel.AddComponent<ThoughtBubbleUI>();
            }
            CanvasGroup reflectionGroup = view.reflectionPanel.GetComponent<CanvasGroup>();
            if (reflectionGroup == null) reflectionGroup = view.reflectionPanel.AddComponent<CanvasGroup>();
            // Repair the presenter's internal Message/Group references as well as the view.
            view.reflectionUI.Configure(reflectionText, reflectionGroup);
            RectTransform hud = Rect(view.safeArea, "AnxietyHUD", new Vector2(0.02f, 0.925f), new Vector2(0.28f, 0.99f));
            if (view.anxietyText == null) view.anxietyText = Label(hud, "AnxietyText", string.Empty, new Vector2(0f, 0.35f), Vector2.one, 18f, Color.white);
            if (view.anxietyFill == null)
            {
                Image track = Picture(hud, "Track", new Vector2(0f, 0f), new Vector2(1f, 0.22f), new Color32(40, 65, 74, 255));
                view.anxietyFill = Picture(track.transform, "Fill", Vector2.zero, new Vector2(0.2f, 1f), new Color32(83, 197, 142, 255));
            }
            if (view.reduceMotion == null)
            {
                Image panel = Picture(view.safeArea, "ReduceMotion", new Vector2(0.76f, 0.925f), new Vector2(0.98f, 0.99f), new Color32(24, 60, 66, 245));
                panel.raycastTarget = true;
                view.reduceMotion = panel.GetComponent<Toggle>();
                if (view.reduceMotion == null) view.reduceMotion = panel.gameObject.AddComponent<Toggle>();
                view.reduceMotion.targetGraphic = panel;
                view.reduceMotion.graphic = Picture(panel.transform, "Checkmark", new Vector2(0.04f, 0.25f), new Vector2(0.12f, 0.75f), new Color32(83, 197, 142, 255));
                Label(panel.transform, "Label", "減少動態效果", new Vector2(0.16f, 0f), Vector2.one, 18f, Color.white);
                Navigation navigation = view.reduceMotion.navigation; navigation.mode = Navigation.Mode.None; view.reduceMotion.navigation = navigation;
            }
            foreach (Component item in new Component[] { view.speakerName, view.dialogueText, view.continueButton, view.friendlyButton, view.declineButton, view.reflectionUI, view.portrait })
                if (item == null || !item.transform.IsChildOf(view.transform)) return false;
            view.dialogueText.richText = false; view.dialogueText.enableAutoSizing = false;
            view.speakerName.richText = false; view.speakerName.textWrappingMode = TextWrappingModes.NoWrap;
            view.speakerName.overflowMode = TextOverflowModes.Ellipsis; view.speakerName.enableAutoSizing = true;
            view.speakerName.fontSizeMin = 18f; view.speakerName.fontSizeMax = 26f;
            reflectionText.enableAutoSizing = true; reflectionText.fontSizeMin = 18f; reflectionText.fontSizeMax = 26f;
            reflectionText.overflowMode = TextOverflowModes.Ellipsis;
            view.dialogueText.textWrappingMode = TextWrappingModes.Normal; view.dialogueText.overflowMode = TextOverflowModes.Page;
            view.dialogueText.alignment = TextAlignmentOptions.TopLeft;
            ChineseFontProvider.ApplyToChildren(view.transform);
            return true;
        }
        private static RectTransform Rect(Transform parent, string name, Vector2 min, Vector2 max)
        {
            Transform existing = null;
            foreach (Transform child in parent) if (child.name == name)
            { if (existing != null) throw new InvalidOperationException("Duplicate DialogueScene UI: " + name); existing = child; }
            if (existing != null)
            {
                if (!(existing is RectTransform)) throw new InvalidOperationException(name + " must be a RectTransform.");
                return (RectTransform)existing;
            }
            GameObject obj = new GameObject(name, typeof(RectTransform)); obj.layer = parent.gameObject.layer;
            SceneManager.MoveGameObjectToScene(obj, parent.gameObject.scene); obj.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)obj.transform;
            rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }
        private static Image Picture(Transform parent, string name, Vector2 min, Vector2 max, Color color)
        {
            RectTransform rect = Rect(parent, name, min, max);
            Image graphic = rect.GetComponent<Image>();
            if (graphic == null) { graphic = rect.gameObject.AddComponent<Image>(); graphic.color = color; graphic.raycastTarget = false; }
            return graphic;
        }
        private static TMP_Text Label(Transform parent, string name, string words, Vector2 min, Vector2 max, float size, Color color)
        {
            RectTransform rect = Rect(parent, name, min, max);
            TMP_Text label = rect.GetComponent<TMP_Text>();
            if (label == null)
            {
                label = rect.gameObject.AddComponent<TextMeshProUGUI>(); label.font = ChineseFontProvider.Resolve();
                label.text = words; label.fontSize = size; label.color = color; label.raycastTarget = false;
                label.richText = false; label.textWrappingMode = TextWrappingModes.Normal;
                label.alignment = TextAlignmentOptions.MidlineLeft; label.margin = new Vector4(8f, 2f, 8f, 2f);
            }
            return label;
        }
        private static Button Button(Transform parent, string name, string words, Vector2 min, Vector2 max)
        {
            Image image = Picture(parent, name, min, max, new Color32(36, 94, 99, 255)); image.raycastTarget = true;
            Button button = image.GetComponent<Button>();
            if (button == null)
            {
                button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
                Navigation nav = button.navigation; nav.mode = Navigation.Mode.Explicit; button.navigation = nav;
                ColorBlock colors = button.colors; colors.selectedColor = new Color(1f, 0.77f, 0.4f); colors.highlightedColor = new Color(0.9f, 0.9f, 0.7f); button.colors = colors;
            }
            TMP_Text label = Label(image.transform, "Label", words, Vector2.zero, Vector2.one, 20f, Color.white);
            label.alignment = TextAlignmentOptions.Center;
            Outline outline = image.GetComponent<Outline>();
            if (outline == null) { outline = image.gameObject.AddComponent<Outline>(); outline.effectColor = new Color(1f, 0.8f, 0.4f); outline.effectDistance = new Vector2(2f, -2f); }
            outline.enabled = false;
            return button;
        }
    }
}
