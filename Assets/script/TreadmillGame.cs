
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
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
    bool successExitAvailable = false;

    void Start()
    {
        GymGameManager manager = GymGameManager.EnsureInstance();

        if (manager.GetComponent<AnxietyManager>() == null)
            manager.gameObject.AddComponent<AnxietyManager>();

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
        successExitAvailable = false;
    }

    // 給 START 按鈕用
    public void StartGame()
    {
        GymGameManager.Instance?.Progress.StartStation(progressStationId);

        startPanel.SetActive(false);
        isPlaying = true;
        successExitAvailable = false;
    }

    // 給 RETRY 按鈕用
    public void RetryGame()
    {
        ResetValues();
        isPlaying = true;
    }

    void Update()
    {
        // 成功後按 E 返回健身房
        if (successExitAvailable)
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                SceneManager.LoadScene("gym");
            }

            return;
        }

        if (!isPlaying) return;

        if (Time.timeScale <= 0f ||
            (GymGameBridge.Instance != null && GymGameBridge.Instance.IsPaused))
            return;

        AnxietyManager anxiety = AnxietyManager.Current;

        float drainMultiplier = anxiety != null
            ? anxiety.GameplayModifiers.StaminaDrainMultiplier
            : 1f;

        // 正常情況下 5 秒耗盡耐力
        staminaBar.value -= 0.2f * drainMultiplier * Time.deltaTime;

        bool pressedA = Input.GetKeyDown(KeyCode.A);
        bool pressedD = Input.GetKeyDown(KeyCode.D);

        if (anxiety != null &&
            ((pressedA && !pressedD && lastKey == "A") ||
             (pressedD && !pressedA && lastKey == "D")))
        {
            anxiety.ReportGameplayMistake();
        }

        if (pressedA && lastKey != "A")
        {
            Step("A");
        }

        if (pressedD && lastKey != "D")
        {
            Step("D");
        }

        // 完成率達 60% 即成功
        if (progressBar.value >= 0.6f)
        {
            if (anxiety != null)
                anxiety.ReportGameplaySuccess();

            GymGameManager.Instance?.Progress.CompleteStation(progressStationId);

            EndGame("SUCCESS!", true);
        }
        // 耐力耗盡且未達 60% 則失敗
        else if (staminaBar.value <= 0f)
        {
            if (anxiety != null)
                anxiety.ReportGameplayMistake();

            EndGame("FAIL...", false);
        }
    }

    void Step(string key)
    {
        lastKey = key;
        progressBar.value += 0.03f;
        staminaBar.value += 0.01f;
    }

    void EndGame(string message, bool success)
    {
        isPlaying = false;
        resultText.text = message;

        if (success)
        {
            successExitAvailable = true;
            retryButton.SetActive(false);
            resultText.text += "\nPRESS E TO EXIT";
        }
        else
        {
            successExitAvailable = false;
            retryButton.SetActive(true);
        }
    }
}
