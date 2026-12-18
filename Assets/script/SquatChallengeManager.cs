
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class SquatChallengeManager : MonoBehaviour
{
    [Header("UI References")]
    public TMP_Text titleText;
    public TMP_Text timerText;
    public TMP_Text countText;
    public TMP_Text stabilityText;
    public TMP_Text resultText;
    public TMP_Text instructionText;

    [Header("Button")]
    public Button actionButton;

    [Header("Frequency Bar")]
    public Image frequencyBar;

    [Header("Game Settings")]
    public float gameDuration = 30f;
    public float movementStep = 25f;
    public float maxFrequencyInputs = 15f;

    [Header("Scene Settings")]
    public string gymSceneName = "gym";

    private float elapsedTime;
    private float movementProgress;

    private int squatCount;

    private bool isCrouching;
    private bool gameStarted;
    private bool gameFinished;
    private bool success;

    private float currentRepStartTime;

    private readonly List<float> repTimes = new List<float>();
    private readonly List<float> inputTimes = new List<float>();

    private void Start()
    {
        SetupButton();
        ResetGame();
    }

    private void Update()
    {
        if (gameFinished)
        {
            HandleResultInput();
            return;
        }

        if (!gameStarted)
        {
            if (Input.GetKeyDown(KeyCode.E))
                StartGame();

            return;
        }

        elapsedTime += Time.deltaTime;

        HandleMovement();
        UpdateFrequencyBar();
        UpdateTimer();

        if (elapsedTime >= gameDuration)
            EndGame();
    }

    // =====================================
    // 初始化
    // =====================================

    private void SetupButton()
    {
        if (actionButton != null)
        {
            actionButton.onClick.RemoveAllListeners();
            actionButton.onClick.AddListener(OnButtonPressed);
        }
    }

    private void ResetGame()
    {
        elapsedTime = 0f;
        movementProgress = 0f;

        squatCount = 0;

        isCrouching = false;
        gameStarted = false;
        gameFinished = false;
        success = false;

        repTimes.Clear();
        inputTimes.Clear();

        if (timerText != null)
            timerText.text = gameDuration.ToString("F0");

        if (countText != null)
            countText.text = "次數：0";

        if (stabilityText != null)
            stabilityText.text = "穩定度：--";

        if (resultText != null)
            resultText.text = "";

        if (titleText != null)
            titleText.text = "深蹲訓練";

        if (instructionText != null)
            instructionText.text = "按 E 或按下按鈕開始訓練";

        if (frequencyBar != null)
            frequencyBar.fillAmount = 0f;

        if (actionButton != null)
        {
            actionButton.gameObject.SetActive(true);
            SetButtonText("開始訓練");
        }
    }

    // =====================================
    // 開始遊戲
    // =====================================

    private void StartGame()
    {
        ResetGame();

        gameStarted = true;

        currentRepStartTime = 0f;

        if (instructionText != null)
            instructionText.text = "S：蹲下    W：站起";

        if (actionButton != null)
            actionButton.gameObject.SetActive(false);
    }

    // =====================================
    // 深蹲操作
    // =====================================

    private void HandleMovement()
    {
        if (Input.GetKeyDown(KeyCode.S))
        {
            if (!isCrouching)
            {
                movementProgress += movementStep;

                inputTimes.Add(elapsedTime);

                if (movementProgress >= 100f)
                {
                    movementProgress = 100f;
                    isCrouching = true;
                }
            }
        }

        if (Input.GetKeyDown(KeyCode.W))
        {
            if (isCrouching)
            {
                movementProgress -= movementStep;

                inputTimes.Add(elapsedTime);

                if (movementProgress <= 0f)
                {
                    movementProgress = 0f;
                    isCrouching = false;

                    RegisterSquat();
                }
            }
        }

        UpdateCountUI();
    }

    // =====================================
    // 完成一次深蹲
    // =====================================

    private void RegisterSquat()
    {
        squatCount++;

        float repTime = elapsedTime - currentRepStartTime;

        if (squatCount > 1)
            repTimes.Add(repTime);

        currentRepStartTime = elapsedTime;

        UpdateCountUI();
    }

    // =====================================
    // 頻率長條
    // =====================================

    private void UpdateFrequencyBar()
    {
        if (frequencyBar == null)
            return;

        inputTimes.RemoveAll(t => elapsedTime - t > 5f);

        float frequency = inputTimes.Count;

        frequencyBar.fillAmount =
            Mathf.Clamp01(frequency / maxFrequencyInputs);
    }

    // =====================================
    // UI 更新
    // =====================================

    private void UpdateTimer()
    {
        if (timerText == null)
            return;

        float remaining = Mathf.Max(0f, gameDuration - elapsedTime);

        timerText.text = Mathf.CeilToInt(remaining).ToString();
    }

    private void UpdateCountUI()
    {
        if (countText != null)
            countText.text = "次數：" + squatCount;
    }

    // =====================================
    // 穩定度計算
    // =====================================

    private float CalculateStability()
    {
        if (repTimes.Count < 2)
            return 100f;

        int startIndex = Mathf.Max(0, repTimes.Count - 5);

        float sum = 0f;
        int count = 0;

        for (int i = startIndex; i < repTimes.Count; i++)
        {
            sum += repTimes[i];
            count++;
        }

        float average = sum / count;

        if (average <= 0f)
            return 0f;

        float variance = 0f;

        for (int i = startIndex; i < repTimes.Count; i++)
        {
            float difference = repTimes[i] - average;
            variance += difference * difference;
        }

        variance /= count;

        float standardDeviation = Mathf.Sqrt(variance);

        float coefficient =
            standardDeviation / average * 100f;

        if (coefficient <= 8f) return 100f;
        if (coefficient <= 12f) return 85f;
        if (coefficient <= 18f) return 70f;
        if (coefficient <= 25f) return 55f;
        if (coefficient <= 35f) return 40f;

        return 20f;
    }

    // =====================================
    // 次數評分
    // =====================================

    private int GetCountGrade()
    {
        if (squatCount >= 8 && squatCount <= 10)
            return 5;

        if (squatCount == 7 || squatCount == 11)
            return 4;

        if (squatCount == 6 || squatCount == 12)
            return 3;

        if (squatCount == 5 || squatCount == 13)
            return 2;

        if ((squatCount >= 3 && squatCount <= 4) ||
            (squatCount >= 14 && squatCount <= 15))
            return 1;

        return 0;
    }

    // =====================================
    // 穩定度評分
    // =====================================

    private int GetStabilityGrade(float stability)
    {
        if (stability >= 100f) return 5;
        if (stability >= 85f) return 4;
        if (stability >= 70f) return 3;
        if (stability >= 55f) return 2;
        if (stability >= 40f) return 1;

        return 0;
    }

    private string GetGradeName(int grade)
    {
        switch (grade)
        {
            case 5: return "EXCELLENT";
            case 4: return "GREAT";
            case 3: return "GOOD";
            case 2: return "NORMAL";
            case 1: return "POOR";
            default: return "BAD";
        }
    }

    // =====================================
    // 結束遊戲
    // =====================================

    private void EndGame()
    {
        gameFinished = true;
        gameStarted = false;

        int countGrade = GetCountGrade();

        float stability = CalculateStability();

        int stabilityGrade = GetStabilityGrade(stability);

        int finalGrade = Mathf.Min(
            countGrade,
            stabilityGrade
        );

        success = finalGrade >= 3;

        string gradeName = GetGradeName(finalGrade);

        if (timerText != null)
            timerText.text = "0";

        if (stabilityText != null)
        {
            stabilityText.text =
                "穩定度：" + stability.ToString("F0") + "%";
        }

        if (resultText != null)
        {
            resultText.text =
                (success ? "CHALLENGE COMPLETE!" : "CHALLENGE FAILED!") +
                "\n\n次數：" + squatCount +
                "\n穩定度：" + stability.ToString("F0") + "%" +
                "\n最終評級：" + gradeName;
        }

        if (instructionText != null)
        {
            instructionText.text = success
                ? "按 E 返回健身房"
                : "訓練失敗！請按 Retry";
        }

        if (actionButton != null)
        {
            actionButton.gameObject.SetActive(!success);

            if (!success)
                SetButtonText("Retry");
        }
    }

    // =====================================
    // 按鈕操作
    // =====================================

    private void OnButtonPressed()
    {
        if (gameFinished && !success)
        {
            StartGame();
            return;
        }

        if (!gameStarted && !gameFinished)
        {
            StartGame();
        }
    }

    private void SetButtonText(string value)
    {
        if (actionButton == null)
            return;

        TMP_Text buttonText =
            actionButton.GetComponentInChildren<TMP_Text>();

        if (buttonText != null)
            buttonText.text = value;
    }

    // =====================================
    // 結算輸入
    // =====================================

    private void HandleResultInput()
    {
        if (success && Input.GetKeyDown(KeyCode.E))
        {
            SceneManager.LoadScene(gymSceneName);
        }
    }
}
