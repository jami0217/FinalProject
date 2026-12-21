
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using FinalProject.Gym.Core;

public class WeightliftingManager : MonoBehaviour
{
    private enum GameState
    {
        Ready,
        Playing,
        Failed,
        Success
    }

    [Header("Arm References")]
    public RectTransform elbow;
    public RectTransform forearm;

    [Header("UI References")]
    public TMP_Text titleText;
    public TMP_Text timerText;
    public TMP_Text countText;

    [Header("Start Panel")]
    public GameObject startPanel;

    [Header("Result Panel")]
    public GameObject resultPanel;
    public TMP_Text resultText;

    [Header("Game Settings")]
    public float gameDuration = 15f;
    public int targetCount = 75;
    public float maximumAngle = 90f;

    private GameState gameState = GameState.Ready;

    private float remainingTime;
    private int currentCount;

    private float initialForearmAngle;

    private void Start()
    {
        if (forearm != null)
        {
            initialForearmAngle = forearm.localEulerAngles.z;
        }

        ResetGame();
    }

    private void Update()
    {
        switch (gameState)
        {
            case GameState.Ready:
                if (Input.GetKeyDown(KeyCode.E))
                {
                    StartGame();
                }
                break;

            case GameState.Playing:
                UpdateGame();
                break;

            case GameState.Failed:
                if (Input.GetKeyDown(KeyCode.E))
                {
                    StartGame();
                }
                break;

            case GameState.Success:
                if (Input.GetKeyDown(KeyCode.E))
                {
                    SceneManager.LoadScene("gym");
                }
                break;
        }
    }

    private void ResetGame()
    {
        gameState = GameState.Ready;

        remainingTime = gameDuration;
        currentCount = 0;

        SetForearmAngle(0f);

        if (titleText != null)
            titleText.text = "啞鈴訓練";

        if (timerText != null)
            timerText.text = gameDuration.ToString("F1");

        if (countText != null)
            countText.text = "0 / " + targetCount;

        // 顯示開始面板
        if (startPanel != null)
            startPanel.SetActive(true);

        // 隱藏結果面板
        if (resultPanel != null)
            resultPanel.SetActive(false);

        if (resultText != null)
            resultText.text = "";
    }

    private void StartGame()
    {
        gameState = GameState.Playing;

        remainingTime = gameDuration;
        currentCount = 0;

        SetForearmAngle(0f);

        if (titleText != null)
            titleText.text = "啞鈴訓練";

        // 隱藏開始面板
        if (startPanel != null)
            startPanel.SetActive(false);

        // 隱藏結果面板
        if (resultPanel != null)
            resultPanel.SetActive(false);

        if (resultText != null)
            resultText.text = "";

        UpdateCountDisplay();

        if (timerText != null)
            timerText.text = gameDuration.ToString("F1");
    }

    private void UpdateGame()
    {
        remainingTime -= Time.deltaTime;

        if (remainingTime < 0f)
            remainingTime = 0f;

        if (timerText != null)
            timerText.text = remainingTime.ToString("F1");

        if (Input.GetKeyDown(KeyCode.W))
        {
            AddCount();
        }

        if (currentCount >= targetCount)
        {
            WinGame();
            return;
        }

        if (remainingTime <= 0f)
        {
            FailGame();
        }
    }

    private void AddCount()
    {
        currentCount++;

        UpdateCountDisplay();
        UpdateArmAnimation();
    }

    private void UpdateCountDisplay()
    {
        if (countText != null)
        {
            countText.text = currentCount + " / " + targetCount;
        }
    }

    private void UpdateArmAnimation()
    {
        int cyclePosition = currentCount % 10;

        float angle;

        if (cyclePosition <= 5)
        {
            angle = (cyclePosition / 5f) * maximumAngle;
        }
        else
        {
            angle = ((10 - cyclePosition) / 5f) * maximumAngle;
        }

        SetForearmAngle(angle);
    }

    private void SetForearmAngle(float angle)
    {
        if (forearm == null)
            return;

        forearm.localRotation = Quaternion.Euler(
            0f,
            0f,
            initialForearmAngle + angle
        );
    }

    private void WinGame()
    {
        GymEquipmentProgress.Instance.MarkEquipmentCompleted("Dumbbell");
        gameState = GameState.Success;

        SetForearmAngle(maximumAngle);

        if (titleText != null)
            titleText.text = "訓練完成！";

        if (resultText != null)
        {
            resultText.text =
                "SUCCESS！\n" +
                "訓練成功！\n\n" +
                "按 E 返回健身房";
        }

        // 顯示結果面板
        if (resultPanel != null)
            resultPanel.SetActive(true);
    }

    private void FailGame()
    {
        gameState = GameState.Failed;

        if (resultText != null)
        {
            resultText.text =
                "FAILED！\n" +
                "時間到！訓練失敗\n\n" +
                "按 E 重新挑戰";
        }

        // 顯示結果面板
        if (resultPanel != null)
            resultPanel.SetActive(true);
    }
}
