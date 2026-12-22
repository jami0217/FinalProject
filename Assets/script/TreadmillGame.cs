
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using FinalProject.Gym.Core;

public class TreadmillGame : MonoBehaviour
{
    private enum GameState
    {
        Ready,
        Playing,
        Failed,
        Success
    }

    private class KeyNoteData
    {
        public RectTransform rect;
        public string key;
    }

    [Header("UI - Panels")]
    public GameObject startPanel;
    public GameObject resultPanel;
    public TMP_Text resultText;

    [Header("Legacy UI Compatibility")]
    [HideInInspector]
    public GameObject retryButton;

    [Header("UI - Bars")]
    public Slider staminaBar;
    public Slider progressBar;

    [Header("UI - Text")]
    public TMP_Text timerText;
    public TMP_Text speedText;
    public TMP_Text distanceText;
    public TMP_Text comboText;

    [Header("UI - Rhythm")]
    public RectTransform keySequence;
    public GameObject keyNotePrefab;

    [Header("Gameplay Settings")]
    public float initialSpeed = 1f;
    public float maximumSpeed = 2.5f;
    public float minimumSpeed = 0.65f;

    public float noteSpeed = 650f;
    public float spawnInterval = 0.9f;

    public float judgmentPerfectRange = 35f;
    public float judgmentGoodRange = 85f;

    [Min(1), Tooltip("Consecutive successful notes required to complete this equipment.")]
    public int targetCombo = 15;

    [Header("Stamina Settings")]
    public float baseStaminaDrain = 0.018f;
    public float missStaminaPenalty = 0.02f;

    [Header("Distance Settings")]
    public float baseDistancePerSecond = 4f;

    [Header("Gym Progress")]
    [SerializeField]
    private string progressStationId = "Treadmill";

    private GameState gameState = GameState.Ready;

    private readonly List<KeyNoteData> activeNotes =
        new List<KeyNoteData>();

    private string nextKey = "A";

    private float currentSpeed;
    private float stamina;
    private float distance;

    // 累計遊戲耗時，從 0 開始
    private float elapsedTime;

    private float spawnTimer;

    private int combo;
    private int bestCombo;

    private bool resultKeyAvailable;

    private AnxietyManager anxiety;

    private const float TrackHalfWidth = 800f;
    private const float JudgmentPosition = 0f;
    private int ComboGoal => Mathf.Max(1, targetCombo);

    private void Start()
    {
        GymGameManager manager = GymGameManager.EnsureInstance();

        if (manager.GetComponent<AnxietyManager>() == null)
        {
            manager.gameObject.AddComponent<AnxietyManager>();
        }

        AnxietyEffectsController.EnsureInstance(manager);
        anxiety = AnxietyManager.Current;

        ResetGame();

        if (startPanel != null)
            startPanel.SetActive(true);

        if (resultPanel != null)
            resultPanel.SetActive(false);

        if (retryButton != null)
            retryButton.SetActive(false);
    }

    private void Update()
    {
        if (gameState == GameState.Ready)
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                StartGame();
            }

            return;
        }

        if (gameState == GameState.Success ||
            gameState == GameState.Failed)
        {
            if (resultKeyAvailable &&
                Input.GetKeyDown(KeyCode.E))
            {
                if (gameState == GameState.Success)
                {
                    SceneManager.LoadScene("gym");
                }
                else
                {
                    RetryGame();
                }
            }

            return;
        }

        if (gameState != GameState.Playing)
            return;

        if (Time.timeScale <= 0f ||
            (GymGameBridge.Instance != null &&
             GymGameBridge.Instance.IsPaused))
        {
            return;
        }

        UpdateGameplay();
    }

    private void ResetGame()
    {
        currentSpeed = initialSpeed;

        stamina = 1f;
        distance = 0f;

        // 每次開始或重試都從 0 秒開始
        elapsedTime = 0f;

        spawnTimer = 0f;

        combo = 0;
        bestCombo = 0;

        nextKey = "A";
        resultKeyAvailable = false;

        foreach (KeyNoteData note in activeNotes)
        {
            if (note.rect != null)
                Destroy(note.rect.gameObject);
        }

        activeNotes.Clear();

        if (staminaBar != null)
            staminaBar.value = 1f;

        if (progressBar != null)
            progressBar.value = 0f;

        if (retryButton != null)
            retryButton.SetActive(false);

        if (timerText != null)
            timerText.text = "TIME 00:00";

        if (speedText != null)
            speedText.text = "SPEED 1.0x";

        if (distanceText != null)
            distanceText.text = "DISTANCE 0 m";

        if (comboText != null)
            comboText.text = $"COMBO 0/{ComboGoal}";

        if (resultText != null)
            resultText.text = "";
    }

    private void StartGame()
    {
        ResetGame();

        if (startPanel != null)
            startPanel.SetActive(false);

        if (resultPanel != null)
            resultPanel.SetActive(false);

        if (retryButton != null)
            retryButton.SetActive(false);

        gameState = GameState.Playing;

        GymGameManager.Instance?.Progress.StartStation(
            progressStationId
        );
    }

    private void RetryGame()
    {
        ResetGame();

        if (resultPanel != null)
            resultPanel.SetActive(false);

        StartGame();
    }

    private void UpdateGameplay()
    {
        float delta = Time.deltaTime;

        // 累計實際遊戲耗時
        elapsedTime += delta;

        UpdateStamina(delta);
        UpdateDistance(delta);
        UpdateNotes(delta);
        UpdateInput();
        UpdateUI();

        if (combo >= ComboGoal)
        {
            EndGame(true);
            return;
        }

        if (stamina <= 0f)
        {
            EndGame(false);
        }
    }

    private void UpdateStamina(float delta)
    {
        float drainMultiplier = anxiety != null
            ? anxiety.GameplayModifiers.StaminaDrainMultiplier
            : 1f;

        float speedDrain = 0.8f + currentSpeed * 0.35f;

        stamina -= baseStaminaDrain *
                   speedDrain *
                   drainMultiplier *
                   delta;

        stamina = Mathf.Clamp01(stamina);
    }

    private void UpdateDistance(float delta)
    {
        distance += baseDistancePerSecond *
                    currentSpeed *
                    delta;
    }

    private void UpdateNotes(float delta)
    {
        spawnTimer += delta;

        if (spawnTimer >= spawnInterval)
        {
            spawnTimer -= spawnInterval;
            SpawnNote();
        }

        for (int i = activeNotes.Count - 1; i >= 0; i--)
        {
            KeyNoteData note = activeNotes[i];

            if (note.rect == null)
            {
                activeNotes.RemoveAt(i);
                continue;
            }

            Vector2 position = note.rect.anchoredPosition;

            // A 從左側往中央移動
            if (note.key == "A")
            {
                position.x += noteSpeed * delta;
            }
            // D 從右側往中央移動
            else
            {
                position.x -= noteSpeed * delta;
            }

            note.rect.anchoredPosition = position;

            bool missed =
                (note.key == "A" &&
                 position.x > judgmentGoodRange) ||

                (note.key == "D" &&
                 position.x < -judgmentGoodRange);

            if (missed)
            {
                RegisterMiss();

                Destroy(note.rect.gameObject);
                activeNotes.RemoveAt(i);
            }
        }
    }

    private void SpawnNote()
    {
        if (keyNotePrefab == null || keySequence == null)
            return;

        GameObject noteObject = Instantiate(
            keyNotePrefab,
            keySequence
        );

        RectTransform rect =
            noteObject.GetComponent<RectTransform>();

        if (rect == null)
        {
            Destroy(noteObject);
            return;
        }

        Image image = noteObject.GetComponent<Image>();

        TMP_Text label =
            noteObject.GetComponentInChildren<TMP_Text>();

        string key = nextKey;

        if (key == "A")
        {
            rect.anchoredPosition = new Vector2(
                -TrackHalfWidth + 40f,
                0f
            );

            if (image != null)
                image.color = new Color32(57, 139, 239, 255);

            if (label != null)
                label.text = "A";

            nextKey = "D";
        }
        else
        {
            rect.anchoredPosition = new Vector2(
                TrackHalfWidth - 40f,
                0f
            );

            if (image != null)
                image.color = new Color32(239, 68, 68, 255);

            if (label != null)
                label.text = "D";

            nextKey = "A";
        }

        activeNotes.Add(
            new KeyNoteData
            {
                rect = rect,
                key = key
            }
        );
    }

    private void UpdateInput()
    {
        bool pressedA = Input.GetKeyDown(KeyCode.A);
        bool pressedD = Input.GetKeyDown(KeyCode.D);

        if (!pressedA && !pressedD)
            return;

        if (pressedA && pressedD)
        {
            RegisterMiss();
            return;
        }

        string pressedKey = pressedA ? "A" : "D";

        int nearestIndex = -1;
        float nearestDistance = float.MaxValue;

        for (int i = 0; i < activeNotes.Count; i++)
        {
            KeyNoteData note = activeNotes[i];

            if (note.rect == null)
                continue;

            float noteDistance = Mathf.Abs(
                note.rect.anchoredPosition.x -
                JudgmentPosition
            );

            if (noteDistance < nearestDistance)
            {
                nearestDistance = noteDistance;
                nearestIndex = i;
            }
        }

        if (nearestIndex < 0 ||
            nearestDistance > judgmentGoodRange)
        {
            RegisterMiss();
            return;
        }

        KeyNoteData targetNote = activeNotes[nearestIndex];

        if (targetNote.key != pressedKey)
        {
            RegisterMiss();

            Destroy(targetNote.rect.gameObject);
            activeNotes.RemoveAt(nearestIndex);

            return;
        }

        RegisterHit(
            nearestDistance <= judgmentPerfectRange
        );

        Destroy(targetNote.rect.gameObject);
        activeNotes.RemoveAt(nearestIndex);
    }

    private void RegisterHit(bool perfect)
    {
        combo++;

        if (combo > bestCombo)
            bestCombo = combo;

        currentSpeed += perfect ? 0.045f : 0.025f;

        currentSpeed = Mathf.Clamp(
            currentSpeed,
            minimumSpeed,
            maximumSpeed
        );
    }

    private void RegisterMiss()
    {
        combo = 0;

        currentSpeed -= 0.18f;

        currentSpeed = Mathf.Clamp(
            currentSpeed,
            minimumSpeed,
            maximumSpeed
        );

        stamina -= missStaminaPenalty;
        stamina = Mathf.Clamp01(stamina);

        if (anxiety != null)
            anxiety.ReportGameplayMistake();
    }

    private void UpdateUI()
    {
        if (staminaBar != null)
            staminaBar.value = stamina;

        // 連續命中的完成進度；失誤時 combo 歸零，進度條也重新計算。
        if (progressBar != null)
        {
            progressBar.value = Mathf.Clamp01((float)combo / ComboGoal);
        }

        // 累計時間：由 0 向上計時
        int totalSeconds = Mathf.FloorToInt(elapsedTime);

        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        if (timerText != null)
        {
            timerText.text =
                $"TIME {minutes:00}:{seconds:00}";
        }

        if (speedText != null)
            speedText.text = $"SPEED {currentSpeed:0.0}x";

        if (distanceText != null)
            distanceText.text = $"DISTANCE {distance:0} m";

        if (comboText != null)
            comboText.text = $"COMBO {combo}/{ComboGoal}";
    }

    private void EndGame(bool success)
    {
        gameState = success
            ? GameState.Success
            : GameState.Failed;

        resultKeyAvailable = true;

        if (retryButton != null)
            retryButton.SetActive(false);

        // 結算耗時
        int totalSeconds = Mathf.FloorToInt(elapsedTime);

        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        string finalTime = $"{minutes:00}:{seconds:00}";

        if (success)
        {
            GymEquipmentProgress.Instance.MarkEquipmentCompleted("Treadmill");
            if (anxiety != null)
                anxiety.ReportGameplaySuccess();

            GymGameManager.Instance?.Progress.CompleteStation(
                progressStationId
            );

            if (resultText != null)
            {
                resultText.text =
                    $"SUCCESS!\n" +
                    $"DISTANCE {distance:0} m\n" +
                    $"TIME {finalTime}\n" +
                    $"BEST COMBO {bestCombo}/{ComboGoal}\n\n" +
                    $"PRESS E TO RETURN";
            }
        }
        else
        {
            if (anxiety != null)
                anxiety.ReportGameplayMistake();

            if (resultText != null)
            {
                resultText.text =
                    $"RUN FINISHED\n" +
                    $"DISTANCE {distance:0} m\n" +
                    $"TIME {finalTime}\n" +
                    $"BEST COMBO {bestCombo}/{ComboGoal}\n\n" +
                    $"PRESS E TO RETRY";
            }
        }

        if (resultPanel != null)
            resultPanel.SetActive(true);
    }
}
