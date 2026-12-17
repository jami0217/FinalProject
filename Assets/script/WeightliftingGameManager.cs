

using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class WeightliftingGameManager : MonoBehaviour
{
    [Header("Game Settings")]
    [SerializeField] private float gameDuration = 10f;

    [Header("UI References")]
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text countText;
    [SerializeField] private TMP_Text instructionText;
    [SerializeField] private TMP_Text resultText;

    [SerializeField] private Button startButton;
    [SerializeField] private TMP_Text startButtonText;

    private float remainingTime;
    private int clickCount;

    private bool isPlaying;

    // 避免開始按鈕的點擊被計入遊戲
    private int startFrame;

    // 成功後才允許按 E 返回健身房
    private bool successExitAvailable = false;

    private void Awake()
    {
        if (startButton != null)
        {
            startButton.onClick.AddListener(StartGame);
        }
    }

    private void Start()
    {
        ResetGame();
    }

    private void Update()
    {
        // 成功後按 E 返回 gym
        if (successExitAvailable && Input.GetKeyDown(KeyCode.E))
        {
            SceneManager.LoadScene("gym");
            return;
        }

        if (!isPlaying)
        {
            return;
        }

        // 滑鼠左鍵每次按下都計數
        if (Time.frameCount > startFrame &&
            Input.GetMouseButtonDown(0))
        {
            clickCount++;
            UpdateCountUI();
        }

        // 10 秒倒數
        remainingTime -= Time.deltaTime;

        if (remainingTime <= 0f)
        {
            remainingTime = 0f;
            FinishGame();
            return;
        }

        UpdateTimerUI();
    }

    public void StartGame()
    {
        if (isPlaying)
        {
            return;
        }

        successExitAvailable = false;

        clickCount = 0;
        remainingTime = gameDuration;

        isPlaying = true;
        startFrame = Time.frameCount;

        resultText.text = "";
        instructionText.text = "CLICK LEFT MOUSE BUTTON!";

        startButton.gameObject.SetActive(false);

        UpdateCountUI();
        UpdateTimerUI();
    }

    private void FinishGame()
    {
        isPlaying = false;

        string rating = GetRating(clickCount);

        bool success =
            rating == "EXCELLENT" ||
            rating == "GREAT" ||
            rating == "GOOD";

        if (success)
        {
            successExitAvailable = true;

            resultText.text =
                "CHALLENGE COMPLETE!\n" +
                "GRADE: " + rating + "\n" +
                clickCount + " LIFTS";

            instructionText.text =
                "SUCCESS! PRESS E TO RETURN TO GYM";

            // 成功不提供 Retry
            startButton.gameObject.SetActive(false);
        }
        else
        {
            successExitAvailable = false;

            resultText.text =
                "CHALLENGE FAILED!\n" +
                "GRADE: " + rating + "\n" +
                clickCount + " LIFTS";

            instructionText.text =
                "FAILED! PRESS RETRY TO TRY AGAIN";

            // 失敗只能 Retry
            startButton.gameObject.SetActive(true);
            startButtonText.text = "RETRY";
        }

        UpdateTimerUI();
    }

    private string GetRating(int count)
    {
        if (count >= 80)
        {
            return "EXCELLENT";
        }
        else if (count >= 70)
        {
            return "GREAT";
        }
        else if (count >= 60)
        {
            return "GOOD";
        }
        else if (count >= 50)
        {
            return "NORMAL";
        }
        else if (count >= 40)
        {
            return "POOR";
        }
        else
        {
            return "BAD";
        }
    }

    private void UpdateTimerUI()
    {
        timerText.text = remainingTime.ToString("F2");
    }

    private void UpdateCountUI()
    {
        countText.text = clickCount.ToString("D3");
    }

    private void ResetGame()
    {
        isPlaying = false;
        successExitAvailable = false;

        clickCount = 0;
        remainingTime = gameDuration;

        timerText.text = remainingTime.ToString("F2");
        countText.text = "000";

        resultText.text = "";
        instructionText.text = "PRESS START TO BEGIN";

        startButton.gameObject.SetActive(true);
        startButtonText.text = "START";
    }
}
