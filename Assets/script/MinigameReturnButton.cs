using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using FinalProject.Gym.Core;

/// <summary>Shared voluntary return flow for the five scene based minigames.</summary>
public sealed class MinigameReturnButton : MonoBehaviour
{
    [Header("Pixel button appearance")]
    [SerializeField] private Color buttonColor = new Color(0.12f, 0.28f, 0.32f, 1f);
    [SerializeField] private Color buttonBorderColor = new Color(0.92f, 0.72f, 0.38f, 1f);
    [SerializeField] private Color buttonTextColor = Color.white;
    [SerializeField] private Color buttonPressedColor = new Color(0.78f, 0.48f, 0.22f, 1f);
    [SerializeField] private Vector2 cornerButtonSize = new Vector2(160f, 60f);
    [SerializeField] private Vector2 cornerButtonMargin = new Vector2(20f, 20f);
    [SerializeField] private Vector2 resultButtonSize = new Vector2(220f, 60f);
    [SerializeField] private Vector2 resultButtonOffset = new Vector2(0f, -80f);
    [SerializeField] private string cornerButtonLabel = "返回";
    [SerializeField] private string resultButtonLabel = "回到健身房";
    [SerializeField, Min(8f)] private float buttonFontSize = 24f;
    [SerializeField, Min(1f)] private float borderThickness = 4f;

    private static readonly string[] MinigameScenes =
    {
        "Weightlifting2", "Squat", "Spin Bike", "Treadmill", "Pull-up Balance"
    };

    private Button resultButton;
    private TMP_Text resultText;
    private Canvas canvas;
    private TMP_Text anxietyText;
    private Image anxietyFill;
    private AnxietyManager anxiety;

    public static bool IsMinigameScene(string sceneName)
    {
        foreach (string candidate in MinigameScenes)
            if (candidate == sceneName) return true;
        return false;
    }

    public static void EnsureForScene(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.GetComponent<MinigameReturnButton>() != null) return;

        GameObject host = new GameObject("MinigameReturnButtons");
        SceneManager.MoveGameObjectToScene(host, scene);
        host.AddComponent<MinigameReturnButton>();
    }

    private void Awake()
    {
        Canvas existing = FindFirstObjectByType<Canvas>();
        canvas = existing != null ? existing : CreateCanvas();
        CreateAnxietyHUD();
        CreateButton("BackToGymButton", cornerButtonLabel, Vector2.one, Vector2.one,
            new Vector2(-cornerButtonMargin.x, -cornerButtonMargin.y), cornerButtonSize, Vector2.one);

        resultText = FindResultText();
        RectTransform resultRect = resultText != null ? resultText.rectTransform : null;
        Vector2 anchorMin = resultRect != null ? resultRect.anchorMin : new Vector2(0.5f, 0.5f);
        Vector2 anchorMax = resultRect != null ? resultRect.anchorMax : anchorMin;
        Vector2 position = resultRect != null ? resultRect.anchoredPosition : Vector2.zero;
        resultButton = CreateButton("ResultBackToGymButton", resultButtonLabel, anchorMin, anchorMax,
            position + resultButtonOffset, resultButtonSize, null);
        resultButton.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (anxiety == null) BindAnxiety();
        if (resultButton != null && resultText != null)
            resultButton.gameObject.SetActive(!string.IsNullOrWhiteSpace(resultText.text));
    }

    private void CreateAnxietyHUD()
    {
        GameObject panel = new GameObject("MinigameAnxietyHUD", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.015f, 0.915f);
        panelRect.anchorMax = new Vector2(0.30f, 0.99f);
        panelRect.offsetMin = panelRect.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color32(19, 36, 51, 238);

        anxietyText = CreateAnxietyLabel(panel.transform, "AnxietyText", new Vector2(0.03f, 0.4f), new Vector2(0.97f, 0.98f));
        RectTransform track = CreateAnxietyRect(panel.transform, "Track", new Vector2(0.04f, 0.12f), new Vector2(0.96f, 0.31f));
        track.gameObject.AddComponent<Image>().color = new Color32(58, 72, 86, 255);
        RectTransform fill = CreateAnxietyRect(track, "Fill", Vector2.zero, new Vector2(0.2f, 1f));
        anxietyFill = fill.gameObject.AddComponent<Image>();
        BindAnxiety();
    }

    private void BindAnxiety()
    {
        anxiety = AnxietyManager.Current;
        if (anxiety == null) return;
        anxiety.OnAnxietyChanged -= RefreshAnxiety;
        anxiety.OnAnxietyChanged += RefreshAnxiety;
        RefreshAnxiety(anxiety.Value);
    }

    private void RefreshAnxiety(float value)
    {
        if (anxiety == null) return;
        anxietyText.text = $"焦慮 {Mathf.FloorToInt(value)}/100　{anxiety.LevelLabel}";
        anxietyFill.rectTransform.anchorMax = new Vector2(anxiety.AnxietyNormalized, 1f);
        anxietyFill.rectTransform.offsetMin = anxietyFill.rectTransform.offsetMax = Vector2.zero;
        anxietyFill.color = value < anxiety.Settings.tenseThreshold ? new Color32(83, 197, 142, 255)
            : value < anxiety.Settings.anxiousThreshold ? new Color32(238, 195, 91, 255)
            : value < anxiety.Settings.highThreshold ? new Color32(235, 149, 77, 255) : new Color32(225, 110, 98, 255);
    }

    private static RectTransform CreateAnxietyRect(Transform parent, string objectName, Vector2 min, Vector2 max)
    {
        RectTransform rect = (RectTransform)new GameObject(objectName, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static TMP_Text CreateAnxietyLabel(Transform parent, string objectName, Vector2 min, Vector2 max)
    {
        TMP_Text label = CreateAnxietyRect(parent, objectName, min, max).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = ChineseFontProvider.Resolve();
        label.fontSize = 22f;
        label.enableAutoSizing = true;
        label.fontSizeMin = 14f;
        label.fontSizeMax = 22f;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;
        return label;
    }

    private void OnDestroy()
    {
        if (anxiety != null) anxiety.OnAnxietyChanged -= RefreshAnxiety;
    }

    public static void ReturnToGym()
    {
        string sceneName = PlayerGymInteractor.ReturnSceneName;
        if (string.IsNullOrEmpty(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("Cannot return to gym: the source gym scene is unknown or is not in Build Settings.");
            return;
        }

        SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
    }

    private Button CreateButton(string objectName, string label, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 anchoredPosition, Vector2 size, Vector2? customPivot)
    {
        GameObject buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(canvas.transform, false);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = customPivot ?? new Vector2(anchorMin.x == 0f ? 0f : 0.5f, anchorMax.y == 1f ? 1f : 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        Image image = buttonObject.GetComponent<Image>();
        image.color = buttonColor;
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = button.colors;
        colors.normalColor = buttonColor;
        colors.highlightedColor = Color.Lerp(buttonColor, Color.white, 0.16f);
        colors.pressedColor = buttonPressedColor;
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(buttonColor.r, buttonColor.g, buttonColor.b, 0.5f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.05f;
        button.colors = colors;

        // Layered rectangular strokes create a crisp pixel frame without rounded sprites.
        AddPixelBorder(buttonObject.transform, buttonBorderColor, borderThickness);
        button.onClick.AddListener(ReturnToGym);

        GameObject textObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(buttonObject.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(6f, 2f);
        textRect.offsetMax = new Vector2(-6f, -2f);
        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = label;
        text.alignment = TextAlignmentOptions.Center;
        text.font = FinalProject.Gym.Core.ChineseFontProvider.Resolve();
        text.fontSize = buttonFontSize;
        text.color = buttonTextColor;
        text.fontStyle = FontStyles.Bold;
        text.enableWordWrapping = false;
        text.raycastTarget = false;
        return button;
    }

    private static void AddPixelBorder(Transform parent, Color color, float thickness)
    {
        AddBorderStrip(parent, "BorderTop", color, new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0f, -thickness * 0.5f), new Vector2(0f, thickness));
        AddBorderStrip(parent, "BorderBottom", color, Vector2.zero, new Vector2(1f, 0f),
            new Vector2(0f, thickness * 0.5f), new Vector2(0f, thickness));
        AddBorderStrip(parent, "BorderLeft", color, Vector2.zero, new Vector2(0f, 1f),
            new Vector2(thickness * 0.5f, 0f), new Vector2(thickness, 0f));
        AddBorderStrip(parent, "BorderRight", color, new Vector2(1f, 0f), Vector2.one,
            new Vector2(-thickness * 0.5f, 0f), new Vector2(thickness, 0f));
    }

    private static void AddBorderStrip(Transform parent, string name, Color color,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
    {
        GameObject strip = new GameObject(name, typeof(RectTransform), typeof(Image));
        strip.transform.SetParent(parent, false);
        RectTransform rect = strip.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = strip.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    private Canvas CreateCanvas()
    {
        GameObject canvasObject = new GameObject("MinigameReturnCanvas", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        SceneManager.MoveGameObjectToScene(canvasObject, gameObject.scene);
        Canvas newCanvas = canvasObject.GetComponent<Canvas>();
        newCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        newCanvas.sortingOrder = 100;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;
        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        return newCanvas;
    }

    private static TMP_Text FindResultText()
    {
        TMP_Text[] texts = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (TMP_Text text in texts)
            if (text.gameObject.name == "ResultText") return text;
        return null;
    }
}
