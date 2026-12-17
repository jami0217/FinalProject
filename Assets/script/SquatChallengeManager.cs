
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class SquatChallengeManager : MonoBehaviour
{
    [Header("Game Settings")]
    [SerializeField] private float gameDuration = 30f;
    [SerializeField] private float movementThreshold = 100f;

    [Header("UI References")]
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text countText;
    [SerializeField] private TMP_Text stabilityText;
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private TMP_Text instructionText;

    [SerializeField] private Button startButton;
    [SerializeField] private TMP_Text startButtonText;

    private enum MotionState
    {
        WaitingForDown,
        WaitingForUp
    }

    private MotionState motionState;

    private float remainingTime;
    private float squatStartTime;

    private float downMovement;
    private float upMovement;

    private int squatCount;
    private bool isPlaying;

    private readonly List<float> squatTimes = new List<float>();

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

        remainingTime -= Time.deltaTime;

        if (remainingTime <= 0f)
        {
            remainingTime = 0f;
            FinishGame();
            return;
        }

        UpdateTimerUI();

        if (Time.frameCount > startFrame)
        {
            DetectSquatMovement();
        }
    }

    private void DetectSquatMovement()
    {
        float mouseY = Input.GetAxisRaw("Mouse Y");

        if (motionState == MotionState.WaitingForDown)
        {
            if (mouseY < 0f)
            {
                downMovement += -mouseY;
            }

            if (downMovement >= movementThreshold)
            {
                motionState = MotionState.WaitingForUp;

                squatStartTime = Time.time;

                downMovement = 0f;
                upMovement = 0f;

                instructionText.text = "NOW STAND UP!";
            }
        }
        else if (motionState == MotionState.WaitingForUp)
        {
            if (mouseY > 0f)
            {
                upMovement += mouseY;
            }

            if (upMovement >= movementThreshold)
            {
                CompleteSquat();
            }
        }
    }

    private void CompleteSquat()
    {
        float squatTime = Time.time - squatStartTime;

        squatCount++;
        squatTimes.Add(squatTime);

        motionState = MotionState.WaitingForDown;

        downMovement = 0f;
        upMovement = 0f;

        instructionText.text = "MOVE DOWN TO SQUAT!";

        UpdateCountUI();
        UpdateStabilityUI();
    }

    public void StartGame()
    {
        if (isPlaying)
        {
            return;
        }

        successExitAvailable = false;

        squatCount = 0;
        squatTimes.Clear();

        remainingTime = gameDuration;

        downMovement = 0f;
        upMovement = 0f;

        motionState = MotionState.WaitingForDown;

        isPlaying = true;
        startFrame = Time.frameCount;

        resultText.text = "";
        instructionText.text = "MOVE MOUSE DOWN TO SQUAT!";

        startButton.gameObject.SetActive(false);

        UpdateCountUI();
        UpdateTimerUI();
        UpdateStabilityUI();
    }

    private void FinishGame()
    {
        isPlaying = false;

        string countGrade = GetCountGrade(squatCount);
        string stabilityGrade = GetStabilityGrade();

        string finalGrade = GetWorseGrade(
            countGrade,
            stabilityGrade
        );

        bool success =
            finalGrade == "EXCELLENT" ||
            finalGrade == "GREAT" ||
            finalGrade == "GOOD";

        if (success)
        {
            successExitAvailable = true;

            resultText.text =
                "CHALLENGE COMPLETE!\n" +
                "GRADE: " + finalGrade + "\n" +
                "COUNT: " + squatCount + "\n" +
                "COUNT GRADE: " + countGrade +
                " | STABILITY: " + stabilityGrade;

            instructionText.text =
                "SUCCESS! PRESS E TO RETURN TO GYM";

            // 成功後不提供 Retry
            startButton.gameObject.SetActive(false);
        }
        else
        {
            successExitAvailable = false;

            resultText.text =
                "CHALLENGE FAILED!\n" +
                "GRADE: " + finalGrade + "\n" +
                "COUNT: " + squatCount + "\n" +
                "COUNT GRADE: " + countGrade +
                " | STABILITY: " + stabilityGrade;

            instructionText.text =
                "FAILED! PRESS RETRY TO TRY AGAIN";

            // 失敗只能 Retry
            startButton.gameObject.SetActive(true);
            startButtonText.text = "RETRY";
        }

        UpdateTimerUI();
    }

    private string GetCountGrade(int count)
    {
        if (count >= 8 && count <= 10)
            return "EXCELLENT";

        if (count == 7 || count == 11)
            return "GREAT";

        if (count == 6 || count == 12)
            return "GOOD";

        if (count == 5 || count == 13)
            return "NORMAL";

        if ((count >= 3 && count <= 4) ||
            (count >= 14 && count <= 15))
            return "POOR";

        return "BAD";
    }

    private string GetStabilityGrade()
    {
        if (squatTimes.Count < 2)
        {
            return "BAD";
        }

        int startIndex = Mathf.Max(0, squatTimes.Count - 5);

        int sampleCount = squatTimes.Count - startIndex;

        float total = 0f;

        for (int i = startIndex; i < squatTimes.Count; i++)
        {
            total += squatTimes[i];
        }

        float average = total / sampleCount;

        if (average <= 0f)
        {
            return "BAD";
        }

        float variance = 0f;

        for (int i = startIndex; i < squatTimes.Count; i++)
        {
            float difference = squatTimes[i] - average;
            variance += difference * difference;
        }

        variance /= sampleCount;

        float standardDeviation = Mathf.Sqrt(variance);

        float variationPercent =
            standardDeviation / average * 100f;

        if (variationPercent <= 8f)
            return "EXCELLENT";

        if (variationPercent <= 12f)
            return "GREAT";

        if (variationPercent <= 18f)
            return "GOOD";

        if (variationPercent <= 25f)
            return "NORMAL";

        if (variationPercent <= 35f)
            return "POOR";

        return "BAD";
    }

    private string GetWorseGrade(string gradeA, string gradeB)
    {
        int scoreA = GetGradeScore(gradeA);
        int scoreB = GetGradeScore(gradeB);

        return scoreA <= scoreB ? gradeA : gradeB;
    }

    private int GetGradeScore(string grade)
    {
        switch (grade)
        {
            case "EXCELLENT": return 5;
            case "GREAT": return 4;
            case "GOOD": return 3;
            case "NORMAL": return 2;
            case "POOR": return 1;
            default: return 0;
        }
    }

    private void UpdateTimerUI()
    {
        timerText.text = remainingTime.ToString("F2");
    }

    private void UpdateCountUI()
    {
        countText.text = squatCount.ToString("D3");
    }

    private void UpdateStabilityUI()
    {
        stabilityText.text =
            "STABILITY: " + GetStabilityGrade();
    }

    private void ResetGame()
    {
        isPlaying = false;
        successExitAvailable = false;

        squatCount = 0;
        squatTimes.Clear();

        remainingTime = gameDuration;

        downMovement = 0f;
        upMovement = 0f;

        motionState = MotionState.WaitingForDown;

        timerText.text = remainingTime.ToString("F2");
        countText.text = "000";
        stabilityText.text = "STABILITY: --";

        resultText.text = "";
        instructionText.text = "PRESS START TO BEGIN";

        startButton.gameObject.SetActive(true);
        startButtonText.text = "START";
    }

    private void OnDisable()
    {
        // 離開遊戲時不保留任何額外輸入狀態
    }
}
