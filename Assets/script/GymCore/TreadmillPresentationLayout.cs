using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FinalProject.Gym.Core
{
    // Presentation only: the existing A/D input, stamina, score, buttons and events remain owned by TreadmillGame.
    [DisallowMultipleComponent, RequireComponent(typeof(TreadmillGame))]
    public sealed class TreadmillPresentationLayout : MonoBehaviour
    {
        private TMP_Text baseTitle;
        private bool baseTitleWasEnabled;
        private TreadmillGame game;
        private TMP_Text anxietyStatus;
        private Toggle reduceMotion;
        private AnxietyVignetteGraphic vignette;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= SceneLoaded;
            SceneManager.sceneLoaded += SceneLoaded;
        }
        private static void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            foreach (TreadmillGame treadmill in FindObjectsByType<TreadmillGame>(FindObjectsSortMode.None))
                if (treadmill.gameObject.scene == scene && treadmill.GetComponent<TreadmillPresentationLayout>() == null)
                    treadmill.gameObject.AddComponent<TreadmillPresentationLayout>();
        }
        private void Start()
        {
            game = GetComponent<TreadmillGame>();
            Canvas canvas = game.resultText != null ? game.resultText.canvas : null;
            if (canvas == null) return;
            AnxietyGameplayBackdrop.EnsureOn(canvas.transform);
            AnxietyGameplayMotion.EnsureOn(game.progressBar != null ? game.progressBar.transform as RectTransform : null);
            AnxietyGameplayMotion.EnsureOn(game.staminaBar != null ? game.staminaBar.transform as RectTransform : null);
            // Reuse the game's own Canvas, keeping its Start/Retry buttons and instructions fixed.
            Transform status = canvas.transform.Find("AnxietyStatus");
            anxietyStatus = status != null ? status.GetComponent<TMP_Text>() : GymCoreFactory.Label("AnxietyStatus", canvas.transform, string.Empty,
                new Vector2(0.72f, 0.015f), new Vector2(0.985f, 0.075f), 18f);
            RectTransform toggleRect = canvas.transform.Find("ReduceMotion") as RectTransform;
            bool createToggle = toggleRect == null;
            if (createToggle) toggleRect = GymCoreFactory.Panel("ReduceMotion", canvas.transform,
                new Vector2(0.015f, 0.015f), new Vector2(0.28f, 0.075f), new Color32(19, 36, 51, 245));
            Image toggleBackground = toggleRect.GetComponent<Image>();
            if (toggleBackground == null) toggleBackground = toggleRect.gameObject.AddComponent<Image>();
            toggleBackground.raycastTarget = true;
            reduceMotion = toggleRect.GetComponent<Toggle>();
            if (reduceMotion == null) reduceMotion = toggleRect.gameObject.AddComponent<Toggle>();
            reduceMotion.targetGraphic = toggleBackground;
            if (createToggle)
            {
                reduceMotion.graphic = GymCoreFactory.Panel("Checkmark", toggleRect,
                    new Vector2(0.02f, 0.2f), new Vector2(0.09f, 0.8f), new Color32(83, 197, 142, 255)).GetComponent<Image>();
                GymCoreFactory.Label("Label", toggleRect, "減少動態效果", new Vector2(0.12f, 0f), Vector2.one, 18f);
            }
            Navigation navigation = reduceMotion.navigation; navigation.mode = Navigation.Mode.None; reduceMotion.navigation = navigation;
            reduceMotion.onValueChanged.AddListener(SetReducedMotion);
            RectTransform overlay = canvas.transform.Find("AnxietyVignette") as RectTransform;
            if (overlay == null) overlay = GymCoreFactory.Rect("AnxietyVignette", canvas.transform, Vector2.zero, Vector2.one);
            vignette = overlay.GetComponent<AnxietyVignetteGraphic>();
            if (vignette == null) vignette = overlay.gameObject.AddComponent<AnxietyVignetteGraphic>();
            vignette.raycastTarget = false;
            foreach (TMP_Text text in canvas.GetComponentsInChildren<TMP_Text>(true))
            {
                text.raycastTarget = false;
                if (text.name == "Treadmill")
                {
                    if (text.transform.parent == canvas.transform) { baseTitle = text; baseTitleWasEnabled = text.enabled; }
                }
            }
        }
        private void LateUpdate()
        {
            AnxietyManager anxiety = AnxietyManager.Current;
            AnxietyEffectsController effects = AnxietyEffectsController.Instance;
            if (anxietyStatus != null) anxietyStatus.text = anxiety != null ? $"焦慮 {Mathf.FloorToInt(anxiety.Value)}/100　{anxiety.LevelLabel}" : string.Empty;
            if (reduceMotion != null && effects != null) reduceMotion.SetIsOnWithoutNotify(effects.ReduceMotion);
            if (vignette != null) vignette.SetIntensity(effects != null ? effects.Intensity : 0f);
            if (baseTitle != null && game != null)
                baseTitle.enabled = baseTitleWasEnabled && !(game.startPanel != null && game.startPanel.activeInHierarchy)
                    && !(game.retryButton != null && game.retryButton.activeInHierarchy);
        }
        private void SetReducedMotion(bool value) { if (AnxietyEffectsController.Instance != null) AnxietyEffectsController.Instance.ReduceMotion = value; }
        private void OnDestroy() { if (reduceMotion != null) reduceMotion.onValueChanged.RemoveListener(SetReducedMotion); }
        private void OnDisable() { if (baseTitle != null) baseTitle.enabled = baseTitleWasEnabled; }
    }
}
