
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AssistedPullUpManager : MonoBehaviour
{
    [Header("UI References")]
    public TMP_Text timerText;
    public TMP_Text stabilityText;
    public TMP_Text scoreText;
    public TMP_Text instructionText;
    public TMP_Text startButtonText;

    public Button startButton;

    public RectTransform balanceTrack;
    public RectTransform balanceMarker;
    public RectTransform safeZone;

    [Header("Game Settings")]
    public float gameDuration = 30f;

    // 滑鼠控制靈敏度（保持不變）
    public float mouseSensitivity = 0.08f;

    // Balance Marker 自動移動速度（降低）
    public float balanceSpeed = 0.1f;

    // 系統干擾強度
    public float disturbanceStrength = 0.3f;

    // 系統干擾變化速度
    public float disturbanceSpeed = 1.0f;

    // 安全區半徑
    public float safeZoneRange = 0.12f;

    [Header("Runtime")]
    public bool isPlaying = false;

    private float remainingTime;
    private float playerPosition;
    private float targetPosition;

    private float safeTime;
    private float maxDeviation;
    private float elapsedTime;

    private float disturbance;

    private bool hasStarted = false;

    private float trackHalfWidth;

    void Start()
    {
        if (startButton != null)
        {
            startButton.onClick.AddListener(StartGame);
        }

        if (balanceTrack != null)
        {
            trackHalfWidth = balanceTrack.rect.width / 2f;
        }

        ResetGame();
    }

    void Update()
    {
        if (!isPlaying)
            return;

        UpdateTimer();
        UpdateBalance();
        UpdateUI();

        if (remainingTime <= 0f)
        {
            EndGame();
        }
    }

    void ResetGame()
    {
        isPlaying = false;
        hasStarted = false;

        remainingTime = gameDuration;

        playerPosition = 0f;
        targetPosition = 0f;

        safeTime = 0f;
        maxDeviation = 0f;
        elapsedTime = 0f;

        disturbance = 0f;

        if (balanceMarker != null)
        {
            balanceMarker.anchoredPosition = Vector2.zero;
        }

        if (safeZone != null)
        {
            safeZone.anchoredPosition = Vector2.zero;
        }

        if (timerText != null)
        {
            timerText.text = gameDuration.ToString("F2");
        }

        if (stabilityText != null)
        {
            stabilityText.text = "STABILITY: 100%";
        }

        if (scoreText != null)
        {
            scoreText.text = "BALANCE: 0";
        }

        if (instructionText != null)
        {
            instructionText.text = "KEEP THE MARKER INSIDE THE GREEN ZONE!";
        }

        if (startButtonText != null)
        {
            startButtonText.text = "START";
        }

        if (startButton != null)
        {
            startButton.gameObject.SetActive(true);
        }
    }

    public void StartGame()
    {
        ResetGame();

        isPlaying = true;
        hasStarted = true;

        if (startButton != null)
        {
            startButton.gameObject.SetActive(false);
        }

        if (instructionText != null)
        {
            instructionText.text = "MOVE MOUSE LEFT AND RIGHT TO BALANCE!";
        }

        Cursor.lockState = CursorLockMode.Confined;
        Cursor.visible = true;
    }

    void UpdateTimer()
    {
        remainingTime -= Time.deltaTime;
        remainingTime = Mathf.Max(0f, remainingTime);

        elapsedTime += Time.deltaTime;

        if (timerText != null)
        {
            timerText.text = remainingTime.ToString("F2");
        }
    }

    void UpdateBalance()
    {
        // 滑鼠水平移動控制玩家位置
        float mouseInput = Input.GetAxisRaw("Mouse X");

        playerPosition += mouseInput * mouseSensitivity;

        // 系統持續產生左右干擾
        disturbance = Mathf.Sin(Time.time * disturbanceSpeed)
                    * disturbanceStrength;

        // 目標平衡位置緩慢漂移
        targetPosition = Mathf.Sin(Time.time * 0.65f) * 0.12f
                       + disturbance * 0.35f;

        // 降低系統干擾造成的 Balance Marker 移動速度
        playerPosition -= disturbance * balanceSpeed * Time.deltaTime;

        // 限制指示器移動範圍
        playerPosition = Mathf.Clamp(playerPosition, -1f, 1f);

        float deviation = Mathf.Abs(playerPosition - targetPosition);

        // 計算最大偏移
        maxDeviation = Mathf.Max(maxDeviation, deviation);

        // 判斷是否在安全區內
        if (deviation <= safeZoneRange)
        {
            safeTime += Time.deltaTime;
        }

        // 更新指示器位置
        if (balanceMarker != null)
        {
            balanceMarker.anchoredPosition =
                new Vector2(playerPosition * trackHalfWidth, 0f);
        }

        // 更新安全區位置
        if (safeZone != null)
        {
            safeZone.anchoredPosition =
                new Vector2(targetPosition * trackHalfWidth, 0f);
        }
    }

    void UpdateUI()
    {
        float stability = 0f;

        if (elapsedTime > 0f)
        {
            stability = safeTime / elapsedTime * 100f;
        }

        stability = Mathf.Clamp(stability, 0f, 100f);

        if (stabilityText != null)
        {
            stabilityText.text =
                "STABILITY: " + stability.ToString("F1") + "%";
        }

        if (scoreText != null)
        {
            scoreText.text =
                "MAX DEVIATION: " + (maxDeviation * 100f).ToString("F0");
        }
    }

    void EndGame()
    {
        isPlaying = false;

        Cursor.lockState = CursorLockMode.None;

        float stability = 0f;

        if (elapsedTime > 0f)
        {
            stability = safeTime / elapsedTime * 100f;
        }

        string grade = GetGrade(stability);

        if (instructionText != null)
        {
            instructionText.text = "CHALLENGE COMPLETED!";
        }

        if (scoreText != null)
        {
            scoreText.text =
                "MAX DEVIATION: " + (maxDeviation * 100f).ToString("F0")
                + "\nGRADE: " + grade;
        }

        if (stabilityText != null)
        {
            stabilityText.text =
                "STABILITY: " + stability.ToString("F1") + "%"
                + "\nTIME IN SAFE ZONE: " + safeTime.ToString("F1") + "s";
        }

        if (startButton != null)
        {
            startButton.gameObject.SetActive(true);
        }

        if (startButtonText != null)
        {
            startButtonText.text = "RETRY";
        }
    }

    string GetGrade(float stability)
    {
        if (stability >= 90f) return "EXCELLENT";
        if (stability >= 80f) return "GREAT";
        if (stability >= 70f) return "GOOD";
        if (stability >= 55f) return "NORMAL";
        if (stability >= 40f) return "POOR";

        return "BAD";
    }

    void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
    }
}
