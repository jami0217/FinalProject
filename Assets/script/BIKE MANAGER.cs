
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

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
    public float acceleration = 35f;
    public float deceleration = 18f;
    public float maxRPM = 120f;
    public float targetTolerance = 8f;
    public float targetChangeInterval = 12f;
    public float initialTargetRPM = 60f;

    [Header("Runtime")]
    public bool isPlaying = false;

    private float remainingTime;
    private float currentRPM;
    private float targetRPM;

    private float elapsedTime;
    private float stableTime;
    private float totalDeviation;

    private float nextTargetChange;
    private float trackHalfWidth;

    private bool successExitAvailable = false;

    private List<float> rpmHistory = new List<float>();

    void Start()
    {
        if (startButton != null)
            startButton.onClick.AddListener(StartGame);

        if (rpmTrack != null)
            trackHalfWidth = rpmTrack.rect.width / 2f;

        ResetGame();
    }

    void Update()
    {
        if (successExitAvailable && Input.GetKeyDown(KeyCode.E))
        {
            SceneManager.LoadScene("gym");
            return;
        }

        if (!isPlaying)
            return;

        UpdateTimer();
        UpdateRPM();
        UpdateTarget();
        UpdateScore();
        UpdateUI();

        if (remainingTime <= 0f)
            EndGame();
    }

    void ResetGame()
    {
        isPlaying = false;
        successExitAvailable = false;

        remainingTime = gameDuration;
        currentRPM = 0f;
        targetRPM = initialTargetRPM;

        elapsedTime = 0f;
        stableTime = 0f;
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
        if (Input.GetMouseButton(0))
            currentRPM += acceleration * Time.deltaTime;
        else
            currentRPM -= deceleration * Time.deltaTime;

        currentRPM = Mathf.Clamp(currentRPM, 0f, maxRPM);
    }

    void UpdateTarget()
    {
        if (elapsedTime >= nextTargetChange)
        {
            targetRPM = Random.Range(45f, 85f);
            nextTargetChange += targetChangeInterval;
        }

        UpdateTargetZone();
    }

    void UpdateScore()
    {
        float deviation = Mathf.Abs(currentRPM - targetRPM);

        totalDeviation += deviation * Time.deltaTime;

        if (deviation <= targetTolerance)
            stableTime += Time.deltaTime;

        rpmHistory.Add(currentRPM);

        if (rpmHistory.Count > 300)
            rpmHistory.RemoveAt(0);
    }

    void UpdateUI()
    {
        if (rpmText != null)
            rpmText.text = "RPM: " + currentRPM.ToString("F0");

        if (targetRPMText != null)
            targetRPMText.text = "TARGET: " + targetRPM.ToString("F0") + " RPM";

        float stability = 0f;

        if (elapsedTime > 0f)
            stability = stableTime / elapsedTime * 100f;

        stability = Mathf.Clamp(stability, 0f, 100f);

        if (stabilityText != null)
            stabilityText.text = "STABILITY: " + stability.ToString("F1") + "%";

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

        rpmMarker.anchoredPosition = new Vector2(markerX, 0f);
    }

    void UpdateTargetZone()
    {
        if (targetZone == null || rpmTrack == null)
            return;

        float normalizedTarget = targetRPM / maxRPM;

        float zoneX = Mathf.Lerp(
            -trackHalfWidth,
            trackHalfWidth,
            normalizedTarget
        );

        float zoneWidth =
            (targetTolerance * 2f / maxRPM) * rpmTrack.rect.width;

        targetZone.anchoredPosition = new Vector2(zoneX, 0f);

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
            stability = stableTime / elapsedTime * 100f;

        float averageDeviation = 0f;

        if (elapsedTime > 0f)
            averageDeviation = totalDeviation / elapsedTime;

        string grade = GetGrade(stability, averageDeviation);

        bool gradePassed =
            grade == "EXCELLENT" ||
            grade == "GREAT" ||
            grade == "GOOD";

        // 必須同時達到 GOOD 以上及 60% 穩定度
        bool success = gradePassed && stability >= 60f;

        if (success)
        {
            successExitAvailable = true;

            if (instructionText != null)
                instructionText.text = "SUCCESS! PRESS E TO RETURN TO GYM";

            if (resultText != null)
            {
                resultText.text =
                    "CHALLENGE COMPLETE!" +
                    "\nGRADE: " + grade +
                    "\nSTABILITY: " + stability.ToString("F1") + "%" +
                    "\nAVERAGE DEVIATION: " + averageDeviation.ToString("F1") + " RPM";
            }

            if (startButton != null)
                startButton.gameObject.SetActive(false);
        }
        else
        {
            successExitAvailable = false;

            if (instructionText != null)
                instructionText.text = "FAILED! PRESS RETRY TO TRY AGAIN";

            if (resultText != null)
            {
                resultText.text =
                    "CHALLENGE FAILED!" +
                    "\nGRADE: " + grade +
                    "\nSTABILITY: " + stability.ToString("F1") + "%" +
                    "\nAVERAGE DEVIATION: " + averageDeviation.ToString("F1") + " RPM";
            }

            if (startButton != null)
                startButton.gameObject.SetActive(true);

            if (startButtonText != null)
                startButtonText.text = "RETRY";
        }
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

