
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class SpinBikeManager : MonoBehaviour
{
    [Header("UI References")]
    public TMP_Text distanceText;
    public TMP_Text terrainText;
    public TMP_Text cadenceText;
    public TMP_Text targetCadenceText;
    public TMP_Text warningText;
    public TMP_Text startInstruction;
    public TMP_Text nextTerrainText;

    [Header("Progress Bar")]
    public Image progressBarFill;

    [Header("Road Visuals")]
    public RectTransform roadSurface;
    public RectTransform playerBike;

    [Header("Result UI")]
    public GameObject resultPanel;
    public TMP_Text resultText;
    public TMP_Text resultInstruction;

    [Header("Game Settings")]
    public float totalDistance = 3000f;
    public float collisionWarningDuration = 5f;

    private enum TerrainType
    {
        Uphill,
        Flat,
        Downhill
    }

    private TerrainType currentTerrain;
    private TerrainType nextTerrain;

    private float distance;
    private float segmentDistance;
    private float segmentLength;

    private float cadence;
    private float targetCadence;

    private float elapsedTime;
    private float stableTime;
    private float stability;

    private float warningTimer;
    private float gameSpeed;

    private bool gameStarted;
    private bool gameFinished;
    private bool collisionFailure;

    private readonly Queue<float> pedalTimes = new Queue<float>();

    private void Start()
    {
        gameStarted = false;
        gameFinished = false;

        if (resultPanel != null)
            resultPanel.SetActive(false);

        if (startInstruction != null)
        {
            startInstruction.gameObject.SetActive(true);
            startInstruction.text = "按 E 開始踩踏";
        }

        if (warningText != null)
            warningText.text = "";

        if (distanceText != null)
            distanceText.text = "距離：0 / 3000 m";

        if (progressBarFill != null)
            progressBarFill.fillAmount = 0f;

        if (roadSurface != null)
            roadSurface.localRotation = Quaternion.identity;

        if (playerBike != null)
            playerBike.anchoredPosition =
                new Vector2(playerBike.anchoredPosition.x, -100f);

        GenerateInitialRoute();
        UpdateTerrainUI();
    }

    private void Update()
    {
        if (!gameStarted && !gameFinished)
        {
            if (Input.GetKeyDown(KeyCode.E))
                StartGame();

            return;
        }

        if (gameFinished)
        {
            if (Input.GetKeyDown(KeyCode.E))
                HandleResultInput();

            return;
        }

        HandlePedalInput();
        UpdateCadence();

        elapsedTime += Time.deltaTime;

        UpdateTerrain();
        UpdateGameSpeed();
        UpdateDistance();
        UpdateStability();
        UpdateVisuals();
        UpdateUI();
        CheckDownhillWarning();
    }

    // -------------------------
    // Route Generation
    // -------------------------

    private void GenerateInitialRoute()
    {
        currentTerrain = RandomTerrain();
        nextTerrain = RandomTerrain();

        segmentDistance = 0f;
        segmentLength = Random.Range(300f, 601f);

        targetCadence = GetTargetCadence(currentTerrain);
    }

    private TerrainType RandomTerrain()
    {
        return (TerrainType)Random.Range(0, 3);
    }

    private float GetTargetCadence(TerrainType terrain)
    {
        switch (terrain)
        {
            case TerrainType.Uphill:
                return Random.Range(90f, 106f);

            case TerrainType.Flat:
                return Random.Range(65f, 81f);

            case TerrainType.Downhill:
                return Random.Range(40f, 56f);
        }

        return 70f;
    }

    private void UpdateTerrain()
    {
        if (segmentDistance < segmentLength)
            return;

        segmentDistance = 0f;

        currentTerrain = nextTerrain;
        nextTerrain = RandomTerrain();

        segmentLength = Random.Range(300f, 601f);
        targetCadence = GetTargetCadence(currentTerrain);

        warningTimer = 0f;

        if (warningText != null)
            warningText.text = "";

        UpdateTerrainUI();
    }

    // -------------------------
    // Pedal Input
    // -------------------------

    private void HandlePedalInput()
    {
        if (Input.GetKeyDown(KeyCode.A) ||
            Input.GetKeyDown(KeyCode.D))
        {
            pedalTimes.Enqueue(Time.time);
        }
    }

    private void UpdateCadence()
    {
        while (pedalTimes.Count > 0 &&
               Time.time - pedalTimes.Peek() > 5f)
        {
            pedalTimes.Dequeue();
        }

        cadence = pedalTimes.Count * 12f;
    }

    // -------------------------
    // Game Speed
    // -------------------------

    private void UpdateGameSpeed()
    {
        float ratio = cadence / targetCadence;

        switch (currentTerrain)
        {
            case TerrainType.Uphill:

                if (ratio < 0.55f)
                    gameSpeed = -3f;
                else if (ratio < 0.9f)
                    gameSpeed = 3f + ratio * 3f;
                else
                    gameSpeed = 7f + Mathf.Clamp(ratio - 0.9f, 0f, 0.5f) * 8f;

                break;

            case TerrainType.Flat:

                if (ratio < 0.5f)
                    gameSpeed = 1f;
                else
                    gameSpeed = 6f + Mathf.Clamp(ratio - 0.7f, 0f, 0.5f) * 8f;

                break;

            case TerrainType.Downhill:

                if (cadence > targetCadence + 20f)
                    gameSpeed = 8f;
                else
                    gameSpeed = 7f + Mathf.Clamp(ratio - 0.5f, 0f, 0.5f) * 5f;

                break;
        }
    }

    private void UpdateDistance()
    {
        distance += gameSpeed * Time.deltaTime;

        distance = Mathf.Max(0f, distance);
        segmentDistance += gameSpeed * Time.deltaTime;

        segmentDistance = Mathf.Max(0f, segmentDistance);

        if (distance >= totalDistance)
        {
            distance = totalDistance;
            FinishAtDestination();
        }
    }

    // -------------------------
    // Stability
    // -------------------------

    private void UpdateStability()
    {
        float difference = Mathf.Abs(cadence - targetCadence);

        if (difference <= targetCadence * 0.2f)
            stableTime += Time.deltaTime;

        if (elapsedTime > 0f)
            stability = stableTime / elapsedTime * 100f;
    }

    // -------------------------
    // Downhill Warning
    // -------------------------

    private void CheckDownhillWarning()
    {
        if (currentTerrain != TerrainType.Downhill)
        {
            warningTimer = 0f;

            if (warningText != null)
                warningText.text = "";

            return;
        }

        if (cadence > targetCadence + 20f)
        {
            warningTimer += Time.deltaTime;

            if (warningText != null)
            {
                if (warningTimer < 2f)
                    warningText.text = "請放慢踩踏速度！";

                else if (warningTimer < collisionWarningDuration)
                    warningText.text = "危險！踩踏速度過快！";

                else
                    warningText.text = "踏板即將撞擊小腿！";
            }

            if (warningTimer >= collisionWarningDuration)
            {
                FinishCollision();
            }
        }
        else
        {
            warningTimer = 0f;

            if (warningText != null)
                warningText.text = "";
        }
    }

    // -------------------------
    // Visuals
    // -------------------------

    private void UpdateVisuals()
    {
        float slopeAngle = 0f;
        float bikeHeight = -100f;

        switch (currentTerrain)
        {
            case TerrainType.Uphill:
                slopeAngle = 7f;
                bikeHeight = -80f;
                break;

            case TerrainType.Flat:
                slopeAngle = 0f;
                bikeHeight = -100f;
                break;

            case TerrainType.Downhill:
                slopeAngle = -6f;
                bikeHeight = -110f;
                break;
        }

        if (roadSurface != null)
        {
            Quaternion targetRotation =
                Quaternion.Euler(0f, 0f, slopeAngle);

            roadSurface.localRotation = Quaternion.Lerp(
                roadSurface.localRotation,
                targetRotation,
                Time.deltaTime * 2f
            );
        }

        if (playerBike != null)
        {
            Vector2 targetPosition =
                new Vector2(playerBike.anchoredPosition.x, bikeHeight);

            playerBike.anchoredPosition = Vector2.Lerp(
                playerBike.anchoredPosition,
                targetPosition,
                Time.deltaTime * 2f
            );
        }
    }

    // -------------------------
    // UI
    // -------------------------

    private void UpdateTerrainUI()
    {
        if (terrainText != null)
            terrainText.text = "目前地形：" + GetTerrainName(currentTerrain);

        if (targetCadenceText != null)
        {
            targetCadenceText.text =
                "目標踩踏頻率：" + Mathf.RoundToInt(targetCadence) + " 次／分鐘";
        }

        if (nextTerrainText != null)
        {
            nextTerrainText.text =
                "前方地形：" + GetTerrainName(nextTerrain);
        }
    }

    private void UpdateUI()
    {
        if (distanceText != null)
        {
            distanceText.text =
                "距離：" + Mathf.FloorToInt(distance) +
                " / " + Mathf.RoundToInt(totalDistance) + " m";
        }

        if (cadenceText != null)
        {
            cadenceText.text =
                "目前踩踏頻率：" + Mathf.RoundToInt(cadence) + " 次／分鐘";
        }

        if (progressBarFill != null)
            progressBarFill.fillAmount = distance / totalDistance;
    }

    private string GetTerrainName(TerrainType terrain)
    {
        switch (terrain)
        {
            case TerrainType.Uphill:
                return "上坡";

            case TerrainType.Flat:
                return "平路";

            case TerrainType.Downhill:
                return "下坡";
        }

        return "平路";
    }

    // -------------------------
    // Start Game
    // -------------------------

    private void StartGame()
    {
        gameStarted = true;

        if (startInstruction != null)
            startInstruction.gameObject.SetActive(false);

        if (warningText != null)
            warningText.text = "";
    }

    // -------------------------
    // Results
    // -------------------------

    private void FinishAtDestination()
    {
        stability = elapsedTime > 0f
            ? stableTime / elapsedTime * 100f
            : 0f;

        if (stability >= 60f)
        {
            FinishGame(
                "挑戰完成！",
                "穩定度：" + Mathf.RoundToInt(stability) +
                "%\n按 E 返回健身房",
                false
            );
        }
        else
        {
            FinishGame(
                "挑戰失敗",
                "穩定度不足：" + Mathf.RoundToInt(stability) +
                "%\n按 E 重新挑戰",
                false
            );
        }
    }

    private void FinishCollision()
    {
        collisionFailure = true;

        FinishGame(
            "挑戰未完成",
            "下坡踩踏過快，踏板撞擊小腿！\n按 E 返回健身房",
            true
        );
    }

    private void FinishGame(
        string title,
        string instruction,
        bool collision
    )
    {
        gameFinished = true;
        collisionFailure = collision;

        if (warningText != null)
            warningText.text = "";

        if (resultPanel != null)
            resultPanel.SetActive(true);

        if (resultText != null)
            resultText.text = title;

        if (resultInstruction != null)
            resultInstruction.text = instruction;
    }

    private void HandleResultInput()
    {
        if (collisionFailure)
        {
            SceneManager.LoadScene("gym");
        }
        else if (stability >= 60f && distance >= totalDistance)
        {
            SceneManager.LoadScene("gym");
        }
        else
        {
            SceneManager.LoadScene(
                SceneManager.GetActiveScene().name
            );
        }
    }
}
