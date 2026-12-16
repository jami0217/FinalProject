
using TMPro;
using UnityEngine;
using UnityEngine.UI;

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

    private void Awake()
    {
        startButton.onClick.AddListener(StartGame);
    }

    private void Start()
    {
        ResetGame();
    }

    private void Update()
    {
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
        }

        UpdateTimerUI();
    }

    public void StartGame()
    {
        if (isPlaying)
        {
            return;
        }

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

        resultText.text =
            rating + "\n" +
            clickCount + " LIFTS";

        instructionText.text = "CHALLENGE COMPLETE!";

        startButton.gameObject.SetActive(true);
        startButtonText.text = "RETRY";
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
