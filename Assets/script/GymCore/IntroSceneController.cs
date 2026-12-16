using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FinalProject.Gym.Core
{
    [DisallowMultipleComponent]
    public sealed class IntroSceneController : MonoBehaviour
    {
        [Header("故事句子（可在 Inspector 編輯）")]
        [SerializeField] private List<string> storyLines = new List<string>
        {
            "Adam 最近覺得生活有些停滯。",
            "每天醒來，他都覺得自己還能做得更好。",
            "可是忙碌的生活，讓他很少照顧自己。",
            "有時候，他也會擔心別人怎麼看他。",
            "這些想法在心裡繞來繞去，讓他感到疲憊。",
            "某個早晨，Adam 決定給自己一個新的開始。",
            "他找出運動鞋，裝好水壺。",
            "出門前，他仍然有一點緊張。",
            "但他提醒自己，不必一次做到完美。",
            "只要先踏出第一步，就已經很不容易。",
            "沿路上，Adam 慢慢調整呼吸。",
            "他開始想像自己可以變得更健康。",
            "今天的目標，是比昨天多照顧自己一點。",
            "帶著這份決心，他來到了健身房。",
            "Adam 深吸一口氣，準備開始新的旅程。"
        };
        [SerializeField, Min(1f)] private float idleFramesPerSecond = 8f;
        [SerializeField] private Sprite[] adamIdleDownFrames;
        private TMP_Text storyText;
        private Image adamImage;
        private int lineIndex, frameIndex;
        private float frameTimer;
        private bool finishing;
        public static bool introSeen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetIntroSeen() => introSeen = false;

        private void Awake() => BuildUI();

        private void Update()
        {
            if (adamIdleDownFrames != null && adamIdleDownFrames.Length > 1 && adamImage != null)
            {
                frameTimer += Time.unscaledDeltaTime;
                float duration = 1f / Mathf.Max(1f, idleFramesPerSecond);
                if (frameTimer >= duration)
                {
                    frameTimer %= duration;
                    frameIndex = (frameIndex + 1) % adamIdleDownFrames.Length;
                    adamImage.sprite = adamIdleDownFrames[frameIndex];
                }
            }

            if (finishing || Keyboard.current == null) return;
            if (Keyboard.current.spaceKey.wasPressedThisFrame) Advance();
        }

        public void Advance()
        {
            if (finishing) return;
            lineIndex++;
            if (storyLines == null || lineIndex >= storyLines.Count) { FinishIntro(); return; }
            storyText.text = storyLines[lineIndex];
        }

        public void FinishIntro()
        {
            if (finishing) return;
            finishing = true;
            introSeen = true;
            SceneManager.LoadScene("gym");
        }

        private void BuildUI()
        {
            GameObject canvasObject = new GameObject("IntroCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f); scaler.matchWidthOrHeight = 0.5f;
            if (EventSystem.current == null)
            {
                GameObject events = new GameObject("EventSystem", typeof(EventSystem));
                events.AddComponent<InputSystemUIInputModule>();
            }

            Image background = MakeImage(canvasObject.transform, "Background", Vector2.zero, Vector2.one, new Color32(24, 39, 48, 255));
            background.raycastTarget = false;
            adamImage = MakeImage(canvasObject.transform, "Adam", new Vector2(0.36f, 0.27f), new Vector2(0.64f, 0.88f), Color.white);
            adamImage.preserveAspect = true; adamImage.raycastTarget = false;
            if (adamIdleDownFrames != null && adamIdleDownFrames.Length > 0) adamImage.sprite = adamIdleDownFrames[0];

            Image panel = MakeImage(canvasObject.transform, "DialoguePanel", Vector2.zero, new Vector2(1f, 0.29f), new Color32(247, 241, 222, 245));
            Button panelClick = panel.gameObject.AddComponent<Button>();
            panelClick.targetGraphic = panel; panelClick.transition = Selectable.Transition.None; panelClick.onClick.AddListener(Advance);
            Image namePlate = MakeImage(panel.transform, "NamePlate", new Vector2(0.025f, 0.78f), new Vector2(0.25f, 0.98f), new Color32(24, 60, 66, 255));
            MakeText(namePlate.transform, "Adam", Vector2.zero, Vector2.one, 25f, Color.white, TextAlignmentOptions.Center);
            storyText = MakeText(panel.transform, "", new Vector2(0.035f, 0.18f), new Vector2(0.965f, 0.75f), 27f, new Color32(33, 44, 46, 255), TextAlignmentOptions.MidlineLeft);
            MakeText(panel.transform, "點擊／Space：繼續", new Vector2(0.035f, 0.015f), new Vector2(0.65f, 0.16f), 17f, new Color32(74, 91, 91, 255), TextAlignmentOptions.MidlineLeft);
            Button next = MakeButton(panel.transform, "ContinueButton", "繼續", new Vector2(0.79f, 0.025f), new Vector2(0.97f, 0.17f));
            next.onClick.AddListener(Advance);
            Button skip = MakeButton(canvasObject.transform, "SkipButton", "跳過", new Vector2(0.88f, 0.92f), new Vector2(0.98f, 0.985f));
            skip.onClick.AddListener(FinishIntro);
            if (storyLines == null) storyLines = new List<string>();
            lineIndex = 0; storyText.text = storyLines.Count > 0 ? storyLines[0] : string.Empty;
        }

        private static RectTransform Rect(Transform parent, string name, Vector2 min, Vector2 max)
        {
            GameObject go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform; rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero; return rect;
        }

        private static Image MakeImage(Transform parent, string name, Vector2 min, Vector2 max, Color color)
        {
            Image image = Rect(parent, name, min, max).gameObject.AddComponent<Image>(); image.color = color; return image;
        }

        private static TMP_Text MakeText(Transform parent, string text, Vector2 min, Vector2 max, float size, Color color, TextAlignmentOptions alignment)
        {
            TextMeshProUGUI label = Rect(parent, "Text", min, max).gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text; label.font = ChineseFontProvider.Resolve(); label.fontSize = size; label.color = color;
            label.alignment = alignment; label.enableAutoSizing = true; label.fontSizeMin = 18f; label.fontSizeMax = size;
            label.textWrappingMode = TextWrappingModes.Normal; label.raycastTarget = false;
            ChineseFontProvider.ApplyToChildren(label.transform); return label;
        }

        private static Button MakeButton(Transform parent, string name, string words, Vector2 min, Vector2 max)
        {
            Image image = MakeImage(parent, name, min, max, new Color32(36, 94, 99, 255)); image.raycastTarget = true;
            Button button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            MakeText(image.transform, words, Vector2.zero, Vector2.one, 20f, Color.white, TextAlignmentOptions.Center);
            return button;
        }
    }
}
