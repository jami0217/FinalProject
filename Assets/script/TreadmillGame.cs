using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FinalProject.Gym.Core;

public class TreadmillGame : MonoBehaviour
{
    public Slider progressBar;
    public Slider staminaBar;
    public TMP_Text resultText;
    public GameObject startPanel;
    public GameObject retryButton;
    [SerializeField, Tooltip("沿用 GymProgressManager 的既有器材 ID，成功時只回報一次；不改變小遊戲操作與分數。")]
    private string progressStationId = "Treadmill";

    string lastKey = "";
    bool isPlaying = false;

    void Start()
    {
        GymGameManager manager = GymGameManager.EnsureInstance();
        if (manager.GetComponent<AnxietyManager>() == null) manager.gameObject.AddComponent<AnxietyManager>();
        AnxietyEffectsController.EnsureInstance(manager);
        ResetValues();
        startPanel.SetActive(true);
    }

    void ResetValues()
    {
        progressBar.value = 0f;
        staminaBar.value = 1f;
        resultText.text = "";
        lastKey = "";
        retryButton.SetActive(false);
    }

    // 給 START 按鈕用
    public void StartGame()
    {
        GymGameManager.Instance?.Progress.StartStation(progressStationId);
        startPanel.SetActive(false);
        isPlaying = true;
    }

    // 給 RETRY 按鈕用
    public void RetryGame()
    {
        ResetValues();
        isPlaying = true;
    }

    void Update()
    {
        if (!isPlaying) return;
        if (Time.timeScale <= 0f || (GymGameBridge.Instance != null && GymGameBridge.Instance.IsPaused)) return;

        AnxietyManager anxiety = AnxietyManager.Current;
        float drainMultiplier = anxiety != null ? anxiety.GameplayModifiers.StaminaDrainMultiplier : 1f;
        staminaBar.value -= 0.5f * drainMultiplier * Time.deltaTime;
        bool pressedA = Input.GetKeyDown(KeyCode.A), pressedD = Input.GetKeyDown(KeyCode.D);
        if (anxiety != null && ((pressedA && !pressedD && lastKey == "A") || (pressedD && !pressedA && lastKey == "D")))
            anxiety.ReportGameplayMistake();

        if (pressedA && lastKey != "A")
        {
            Step("A");
        }
        if (pressedD && lastKey != "D")
        {
            Step("D");
        }

        if (progressBar.value >= 1f)
        {
            if (anxiety != null) anxiety.ReportGameplaySuccess();
            GymGameManager.Instance?.Progress.CompleteStation(progressStationId);
            EndGame("SUCCESS!");
        }
        else if (staminaBar.value <= 0f)
        {
            if (anxiety != null) anxiety.ReportGameplayMistake();
            EndGame("FAIL...");
        }
    }

    void Step(string key)
    {
        lastKey = key;
        progressBar.value += 0.03f;
        staminaBar.value += 0.01f;
    }

    void EndGame(string message)
    {
        isPlaying = false;
        resultText.text = message;
        retryButton.SetActive(true);
    }
}
