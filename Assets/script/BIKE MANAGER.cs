
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class SpinBikeManager : MonoBehaviour
{
    [Header("UI References")]
    public TMP_Text timerText;
    public TMP_Text rpmText;
    public TMP_Text targetRPMText;
    public TMP_Text stabilityText;
    public TMP_Text instructionText;
    public TMP_Text resultText;
    public TMP_Text startButtonText;

    public Button startButton;

    public RectTransform rpmTrack;
    public RectTransform rpmMarker;
    public RectTransform targetZone;

    [Header("Game Settings")]
    public float gameDuration = 45f;

    // 每秒增加的 RPM
    public float acceleration = 35f;

    // 停止踩踏後 RPM 下降速度
    public float deceleration = 18f;

    // 最高 RPM
    public float maxRPM = 120f;

    // 目標 RPM 範圍
    public float targetTolerance = 8f;

    // 目標 RPM 改變間隔
    public float targetChangeInterval = 12f;

    // 初始目標 RPM
    public float initialTargetRPM = 60f;

    [Header("Runtime")]
    public bool isPlaying = false;

    private float remainingTime;
    private float currentRPM;
    private float targetRPM;

    private float elapsedTime;
    private float stableTime;

    private float rpmDeviation;
    private float totalDeviation;

    private float nextTargetChange;

    private float trackHalfWidth;

    private List<float> rpmHistory = new List<float>();

    void Start()
    {
        if (startButton != null)
        {
            startButton.onClick.AddListener(StartGame);
        }

        if (rpmTrack != null)
        {
            trackHalfWidth = rpmTrack.rect.width / 2f;
        }

        ResetGame();
    }

    void Update()
    {
        if (!isPlaying)
            return;

        UpdateTimer();
        UpdateRPM();
        UpdateTarget();
        UpdateScore();
        UpdateUI();

        if (remainingTime <= 0f)
        {
            EndGame();
        }
    }

    void ResetGame()
    {
        isPlaying = false;

        remainingTime = gameDuration;

        currentRPM = 0f;
        targetRPM = initialTargetRPM;

        elapsedTime = 0f;
        stableTime = 0f;

        rpmDeviation = 0f;
        totalDeviation = 0f;

        nextTargetChange = targetChangeInterval;

        rpmHistory.Clear();

        if (timerText != null)
            timerText.text = gameDuration.ToString("F2");

        if (rpmText != null)
            rpmText.text = "RPM: 0";

        if (targetRPMText != null)
            targetRPMText.text = "TARGET: " + targetRPM.ToString("F0") + " RPM";

        if (stabilityText != null)
            stabilityText.text = "STABILITY: 100%";

        if (instructionText != null)
            instructionText.text = "PRESS START TO BEGIN";

        if (resultText != null)
            resultText.text = "";

        if (startButtonText != null)
            startButtonText.text = "START";

        if (startButton != null)
            startButton.gameObject.SetActive(true);

        UpdateMarker();
        UpdateTargetZone();
    }

    public void StartGame()
    {
        ResetGame();

        isPlaying = true;

        if (startButton != null)
            startButton.gameObject.SetActive(false);

        if (instructionText != null)
            instructionText.text = "HOLD LEFT MOUSE BUTTON TO PEDAL!";
    }

    void UpdateTimer()
    {
        remainingTime -= Time.deltaTime;
        remainingTime = Mathf.Max(0f, remainingTime);

        elapsedTime += Time.deltaTime;

        if (timerText != null)
            timerText.text = remainingTime.ToString("F2");
    }

    void UpdateRPM()
    {
        // 按住滑鼠左鍵增加轉速
        if (Input.GetMouseButton(0))
        {
            currentRPM += acceleration * Time.deltaTime;
        }
        else
        {
            // 停止踩踏後自然減速
            currentRPM -= deceleration * Time.deltaTime;
        }

        currentRPM = Mathf.Clamp(currentRPM, 0f, maxRPM);
    }

    void UpdateTarget()
    {
        // 定時改變目標 RPM
        if (elapsedTime >= nextTargetChange)
        {
            targetRPM = Random.Range(45f, 85f);

            nextTargetChange += targetChangeInterval;
        }

        // 更新目標轉速區域
        UpdateTargetZone();
    }

    void UpdateScore()
    {
        float deviation = Mathf.Abs(currentRPM - targetRPM);

        totalDeviation += deviation * Time.deltaTime;

        // 判斷目前是否在目標 RPM 範圍
        if (deviation <= targetTolerance)
        {
            stableTime += Time.deltaTime;
        }

        rpmHistory.Add(currentRPM);

        // 限制歷史資料數量
        if (rpmHistory.Count > 300)
        {
            rpmHistory.RemoveAt(0);
        }
    }

    void UpdateUI()
    {
        if (rpmText != null)
        {
            rpmText.text = "RPM: " + currentRPM.ToString("F0");
        }

        if (targetRPMText != null)
        {
            targetRPMText.text =
                "TARGET: " + targetRPM.ToString("F0") + " RPM";
        }

        float stability = 0f;

        if (elapsedTime > 0f)
        {
            stability = stableTime / elapsedTime * 100f;
        }

        stability = Mathf.Clamp(stability, 0f, 100f);

        if (stabilityText != null)
        {
            stabilityText.text =
                "STABILITY: " + stability.ToString("F1") + "%";
        }

        UpdateMarker();
    }

    void UpdateMarker()
    {
        if (rpmMarker == null)
            return;

        float normalizedRPM = currentRPM / maxRPM;

        float markerX = Mathf.Lerp(
            -trackHalfWidth,
            trackHalfWidth,
            normalizedRPM
        );

        rpmMarker.anchoredPosition =
            new Vector2(markerX, 0f);
    }

    void UpdateTargetZone()
    {
        if (targetZone == null)
            return;

        float normalizedTarget = targetRPM / maxRPM;

        float zoneX = Mathf.Lerp(
            -trackHalfWidth,
            trackHalfWidth,
            normalizedTarget
        );

        float zoneWidth =
            (targetTolerance * 2f / maxRPM) * rpmTrack.rect.width;

        targetZone.anchoredPosition =
            new Vector2(zoneX, 0f);

        targetZone.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Horizontal,
            zoneWidth
        );
    }

    void EndGame()
    {
        isPlaying = false;

        float stability = 0f;

        if (elapsedTime > 0f)
        {
            stability = stableTime / elapsedTime * 100f;
        }

        float averageDeviation = 0f;

        if (elapsedTime > 0f)
        {
            averageDeviation = totalDeviation / elapsedTime;
        }

        string grade = GetGrade(stability, averageDeviation);

        if (instructionText != null)
            instructionText.text = "CHALLENGE COMPLETED!";

        if (resultText != null)
        {
            resultText.text =
                "GRADE: " + grade +
                "\nSTABILITY: " + stability.ToString("F1") + "%" +
                "\nAVERAGE DEVIATION: " + averageDeviation.ToString("F1") + " RPM";
        }

        if (startButton != null)
            startButton.gameObject.SetActive(true);

        if (startButtonText != null)
            startButtonText.text = "RETRY";
    }

    string GetGrade(float stability, float averageDeviation)
    {
        if (stability >= 90f && averageDeviation <= 5f)
            return "EXCELLENT";

        if (stability >= 80f && averageDeviation <= 8f)
            return "GREAT";

        if (stability >= 70f && averageDeviation <= 12f)
            return "GOOD";

        if (stability >= 55f && averageDeviation <= 18f)
            return "NORMAL";

        if (stability >= 40f)
            return "POOR";

        return "BAD";
    }
}
