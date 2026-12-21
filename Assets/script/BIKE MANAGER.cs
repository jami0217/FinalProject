
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using FinalProject.Gym.Core;

public class SpinBikeManager : MonoBehaviour
{
    [Header("Start Panel")]
    public GameObject startPanel;
    public TMP_Text startTitleText;

    [Header("UI References")]
    public TMP_Text distanceText;
    public TMP_Text terrainText;
    public TMP_Text warningText;
    public TMP_Text startInstruction;
    public TMP_Text nextTerrainText;
    public TMP_Text speedText;

    [Header("Speed Status Bar")]
    public Image speedStatusBar;
    public float slowSpeedThresholdKmh = 5f;

    [Header("Progress")]
    public Image progressBarFill;

    [Header("Road Visual")]
    public RectTransform roadSurface;
    public RectTransform playerBike;
    public RectTransform roadLine1;
    public RectTransform[] roadDashedLines;

    [Header("Player Bike Movement")]
    public float flatBikeHeight = -150f;
    public float uphillBikeHeight = -200f;
    public float downhillBikeHeight = 0f;
    public float bikeMovementSmoothness = 2f;
    public float bikeRotationSmoothness = 2f;
    public float bikeRotationMultiplier = 1f;

    [Header("Result UI")]
    public GameObject resultPanel;
    public TMP_Text resultText;
    public TMP_Text resultInstruction;

    [Header("Game Settings")]
    public float totalDistance = 3000f;

    [Header("Terrain Speed Limits")]
    public float maxUphillSpeedKmh = 15f;
    public float maxFlatSpeedKmh = 35f;
    public float downhillWarningSpeedKmh = 60f;
    public float downhillRedSpeedKmh = 45f;

    [Header("Downhill Warning Settings")]
    public float downhillWarningDuration = 10f;

    [Header("Brake Settings")]
    public float brakeDeceleration = 12f;

    [Header("Road Movement")]
    public float roadMarkingSpeed = 45f;

    [Header("Speed Settings")]
    public float flatAcceleration = 1.8f;
    public float uphillPedalPower = 1.2f;
    public float downhillPedalPower = 0.9f;
    public float gravityAcceleration = 8.5f;
    public float rollingResistance = 0.45f;
    public float maxReverseSpeed = 3.5f;

    [Header("Uphill Difficulty")]
    public float gentleUphillPowerMultiplier = 0.45f;
    public float steepUphillPowerMultiplier = 0.20f;
    public float gentleUphillResistance = 1.2f;
    public float steepUphillResistance = 2.8f;

    [Header("Terrain Settings")]
    public float minTerrainDuration = 8f;
    public float maxTerrainDuration = 16f;

    [Header("Terrain Visual")]
    public float gentleSlopeAngle = 5f;
    public float steepSlopeAngle = 11f;

    private enum TerrainType
    {
        UphillGentle,
        UphillSteep,
        Flat,
        DownhillGentle,
        DownhillSteep
    }

    private TerrainType currentTerrain;
    private TerrainType nextTerrain;

    private float currentSlopeAngle;

    private float distance;
    private float gameSpeed;

    private float cadence;
    private float targetCadence;

    private float terrainTimer;
    private float terrainChangeInterval;

    private float downhillWarningTimer;

    private bool gameStarted;
    private bool gameFinished;
    private bool collisionFailure;

    private bool downhillWarningActive;
    private bool distanceDecreasedThisFrame;

    private KeyCode lastPedalKey = KeyCode.None;

    private readonly List<float> pedalTimes = new List<float>();

    private void Start()
    {
        if (resultPanel != null)
            resultPanel.SetActive(false);

        if (startPanel != null)
            startPanel.SetActive(true);

        if (startTitleText != null)
            startTitleText.text = "SPIN BIKE CHALLENGE";

        if (warningText != null)
            warningText.text = "";

        gameStarted = false;
        gameFinished = false;
        collisionFailure = false;

        downhillWarningActive = false;
        distanceDecreasedThisFrame = false;
        downhillWarningTimer = 0f;

        distance = 0f;
        gameSpeed = 0f;
        cadence = 0f;

        lastPedalKey = KeyCode.None;
        pedalTimes.Clear();

        RandomTerrain();

        if (startInstruction != null)
        {
            startInstruction.text =
                "按 E 開始訓練\nA、D 交替踩踏\nS 煞車";
        }

        UpdateUI();
    }

    private void Update()
    {
        if (gameFinished)
        {
            HandleResultInput();
            return;
        }

        if (!gameStarted)
        {
            if (Input.GetKeyDown(KeyCode.E))
                StartGame();

            return;
        }

        HandlePedaling();

        if (Input.GetKey(KeyCode.S))
        {
            ApplyBrake();
        }
        else
        {
            UpdateSpeedDynamics();
        }

        UpdateCadence();
        UpdateTerrain();

        ApplyTerrainSpeedLimit();

        UpdateDistance();

        if (gameFinished)
            return;

        UpdateSpeedWarning();

        if (gameFinished)
            return;

        UpdateRoadMarkings();
        UpdateVisuals();
        UpdateUI();

        if (distance >= totalDistance)
            FinishGame();
    }

    private void StartGame()
    {
        gameStarted = true;

        if (startPanel != null)
            startPanel.SetActive(false);
        else if (startInstruction != null)
            startInstruction.gameObject.SetActive(false);
    }

    private void HandlePedaling()
    {
        bool pressedA = Input.GetKeyDown(KeyCode.A);
        bool pressedD = Input.GetKeyDown(KeyCode.D);

        if (pressedA && pressedD)
            return;

        KeyCode currentKey = KeyCode.None;

        if (pressedA)
            currentKey = KeyCode.A;
        else if (pressedD)
            currentKey = KeyCode.D;

        if (currentKey == KeyCode.None)
            return;

        if (lastPedalKey == KeyCode.None)
        {
            lastPedalKey = currentKey;
            return;
        }

        if (currentKey == lastPedalKey)
            return;

        lastPedalKey = currentKey;

        pedalTimes.Add(Time.time);

        float cutoffTime = Time.time - 5f;
        pedalTimes.RemoveAll(time => time < cutoffTime);
    }

    private void UpdateCadence()
    {
        float cutoffTime = Time.time - 5f;
        pedalTimes.RemoveAll(time => time < cutoffTime);

        cadence = pedalTimes.Count * 12f;
    }

    private void RandomTerrain()
    {
        currentTerrain = (TerrainType)Random.Range(0, 5);
        nextTerrain = GetRandomDifferentTerrain(currentTerrain);

        terrainChangeInterval = Random.Range(
            minTerrainDuration,
            maxTerrainDuration
        );

        terrainTimer = terrainChangeInterval;

        SetTerrainProperties();
    }

    private TerrainType GetRandomDifferentTerrain(TerrainType previous)
    {
        TerrainType result = previous;

        while (result == previous)
        {
            result = (TerrainType)Random.Range(0, 5);
        }

        return result;
    }

    private void UpdateTerrain()
    {
        terrainTimer -= Time.deltaTime;

        if (terrainTimer <= 0f)
        {
            currentTerrain = nextTerrain;

            nextTerrain = GetRandomDifferentTerrain(currentTerrain);

            terrainChangeInterval = Random.Range(
                minTerrainDuration,
                maxTerrainDuration
            );

            terrainTimer = terrainChangeInterval;

            SetTerrainProperties();

            downhillWarningActive = false;
            downhillWarningTimer = 0f;

            if (warningText != null)
                warningText.text = "";
        }
    }

    private void SetTerrainProperties()
    {
        currentSlopeAngle = GetSlopeAngle(currentTerrain);

        switch (currentTerrain)
        {
            case TerrainType.UphillGentle:
                targetCadence = Random.Range(78f, 92f);
                break;

            case TerrainType.UphillSteep:
                targetCadence = Random.Range(90f, 106f);
                break;

            case TerrainType.Flat:
                targetCadence = Random.Range(65f, 81f);
                break;

            case TerrainType.DownhillGentle:
                targetCadence = Random.Range(50f, 66f);
                break;

            case TerrainType.DownhillSteep:
                targetCadence = Random.Range(40f, 56f);
                break;
        }
    }

    private float GetSlopeAngle(TerrainType terrain)
    {
        switch (terrain)
        {
            case TerrainType.UphillGentle:
                return gentleSlopeAngle;

            case TerrainType.UphillSteep:
                return steepSlopeAngle;

            case TerrainType.Flat:
                return 0f;

            case TerrainType.DownhillGentle:
                return -gentleSlopeAngle;

            case TerrainType.DownhillSteep:
                return -steepSlopeAngle;
        }

        return 0f;
    }

    private void UpdateSpeedDynamics()
    {
        float ratio = targetCadence > 0f
            ? cadence / targetCadence
            : 0f;

        float pedalAcceleration = 0f;

        float slopeRadians = currentSlopeAngle * Mathf.Deg2Rad;

        float gravityEffect =
            -Mathf.Sin(slopeRadians) * gravityAcceleration;

        float terrainResistance = rollingResistance;

        switch (currentTerrain)
        {
            case TerrainType.UphillGentle:
                pedalAcceleration =
                    ratio * uphillPedalPower *
                    gentleUphillPowerMultiplier;

                terrainResistance += gentleUphillResistance;
                break;

            case TerrainType.UphillSteep:
                pedalAcceleration =
                    ratio * uphillPedalPower *
                    steepUphillPowerMultiplier;

                terrainResistance += steepUphillResistance;
                break;

            case TerrainType.Flat:
                pedalAcceleration =
                    ratio * flatAcceleration * 2f;
                break;

            case TerrainType.DownhillGentle:
                pedalAcceleration =
                    ratio * downhillPedalPower;
                break;

            case TerrainType.DownhillSteep:
                pedalAcceleration =
                    ratio * downhillPedalPower;
                break;
        }

        float acceleration =
            pedalAcceleration +
            gravityEffect -
            terrainResistance;

        gameSpeed += acceleration * Time.deltaTime;

        gameSpeed = Mathf.Max(gameSpeed, -maxReverseSpeed);

        if (currentSlopeAngle <= 0f && gameSpeed < 0f)
        {
            gameSpeed = 0f;
        }

        ApplyTerrainSpeedLimit();
    }

    private void ApplyTerrainSpeedLimit()
    {
        float maxSpeed = 0f;

        switch (currentTerrain)
        {
            case TerrainType.UphillGentle:
            case TerrainType.UphillSteep:
                maxSpeed = maxUphillSpeedKmh / 3.6f;
                break;

            case TerrainType.Flat:
                maxSpeed = maxFlatSpeedKmh / 3.6f;
                break;

            case TerrainType.DownhillGentle:
            case TerrainType.DownhillSteep:
                return;
        }

        if (gameSpeed > maxSpeed)
            gameSpeed = maxSpeed;
    }

    private void ApplyBrake()
    {
        gameSpeed = Mathf.MoveTowards(
            gameSpeed,
            0f,
            brakeDeceleration * Time.deltaTime
        );
    }

    private void UpdateDistance()
    {
        float previousDistance = distance;

        distance += gameSpeed * Time.deltaTime;

        distance = Mathf.Min(distance, totalDistance);

        distanceDecreasedThisFrame =
            distance < previousDistance;
    }

    private void UpdateSpeedWarning()
    {
        bool isDownhill =
            currentTerrain == TerrainType.DownhillGentle ||
            currentTerrain == TerrainType.DownhillSteep;

        float speedKmh = gameSpeed * 3.6f;

        if (!isDownhill || speedKmh < downhillWarningSpeedKmh)
        {
            downhillWarningActive = false;
            downhillWarningTimer = 0f;

            if (warningText != null)
                warningText.text = "";

            return;
        }

        if (!downhillWarningActive)
        {
            downhillWarningActive = true;
            downhillWarningTimer = 0f;
        }

        downhillWarningTimer += Time.deltaTime;

        float remainingTime =
            downhillWarningDuration - downhillWarningTimer;

        if (remainingTime <= 0f)
        {
            if (warningText != null)
                warningText.text =
                    "警告時間結束！腳踏車摔倒！";

            FinishCollision();
            return;
        }

        if (warningText != null)
        {
            warningText.text =
                "⚠ 危險！下坡速度達 60 km/h！請立即減速！\n" +
                "剩餘時間：" +
                Mathf.CeilToInt(remainingTime) +
                " 秒";
        }
    }

    private void UpdateSpeedStatusBar()
    {
        if (speedStatusBar == null)
            return;

        float speedKmh = gameSpeed * 3.6f;

        bool isDownhill =
            currentTerrain == TerrainType.DownhillGentle ||
            currentTerrain == TerrainType.DownhillSteep;

        bool isUphill =
            currentTerrain == TerrainType.UphillGentle ||
            currentTerrain == TerrainType.UphillSteep;

        float referenceSpeed;

        if (isUphill)
            referenceSpeed = maxUphillSpeedKmh;
        else if (isDownhill)
            referenceSpeed = downhillWarningSpeedKmh;
        else
            referenceSpeed = maxFlatSpeedKmh;

        speedStatusBar.fillAmount = Mathf.Clamp01(
            Mathf.Abs(speedKmh) / referenceSpeed
        );

        if (gameSpeed < 0f || distanceDecreasedThisFrame)
        {
            speedStatusBar.color = new Color(
                1f, 0.45f, 0f, 1f
            );
        }
        else if (speedKmh >= 0f &&
                 speedKmh <= slowSpeedThresholdKmh)
        {
            speedStatusBar.color = new Color(
                1f, 0.85f, 0f, 1f
            );
        }
        else if (isDownhill &&
                 speedKmh >= downhillRedSpeedKmh)
        {
            speedStatusBar.color = new Color(
                0.9f, 0.12f, 0.12f, 1f
            );
        }
        else
        {
            speedStatusBar.color = new Color(
                0.15f, 0.75f, 0.3f, 1f
            );
        }
    }

    private void UpdateRoadMarkings()
    {
        if (roadDashedLines == null ||
            roadDashedLines.Length == 0)
            return;

        if (roadSurface == null)
            return;

        float roadWidth = roadSurface.rect.width;

        if (roadWidth <= 0f)
            return;

        float movement =
            -gameSpeed * roadMarkingSpeed * Time.deltaTime;

        float rightLimit = roadWidth * 0.5f;
        float leftLimit = -rightLimit;

        foreach (RectTransform dash in roadDashedLines)
        {
            if (dash == null)
                continue;

            Vector2 position = dash.anchoredPosition;

            position.x += movement;

            while (position.x < leftLimit)
                position.x += roadWidth;

            while (position.x > rightLimit)
                position.x -= roadWidth;

            dash.anchoredPosition = position;
        }
    }

    // 道路與 PlayerBike 視覺
    private void UpdateVisuals()
    {
        if (roadSurface != null)
        {
            Quaternion targetRotation =
                Quaternion.Euler(0f, 0f, currentSlopeAngle);

            roadSurface.localRotation = Quaternion.Lerp(
                roadSurface.localRotation,
                targetRotation,
                Time.deltaTime * 2f
            );
        }

        if (playerBike != null)
        {
            float slopeRatio = Mathf.Clamp01(
                Mathf.Abs(currentSlopeAngle) / steepSlopeAngle
            );

            float targetY = flatBikeHeight;

            if (currentSlopeAngle > 0f)
            {
                targetY = Mathf.Lerp(
                    flatBikeHeight,
                    uphillBikeHeight,
                    slopeRatio
                );
            }
            else if (currentSlopeAngle < 0f)
            {
                targetY = Mathf.Lerp(
                    flatBikeHeight,
                    downhillBikeHeight,
                    slopeRatio
                );
            }

            Vector2 position = playerBike.anchoredPosition;

            position.y = Mathf.Lerp(
                position.y,
                targetY,
                Time.deltaTime * bikeMovementSmoothness
            );

            playerBike.anchoredPosition = position;

            Quaternion targetBikeRotation =
                Quaternion.Euler(
                    0f,
                    0f,
                    currentSlopeAngle * bikeRotationMultiplier
                );

            playerBike.localRotation = Quaternion.Lerp(
                playerBike.localRotation,
                targetBikeRotation,
                Time.deltaTime * bikeRotationSmoothness
            );
        }
    }

    private void UpdateUI()
    {
        if (distanceText != null)
        {
            distanceText.text =
                "距離：" + Mathf.FloorToInt(distance) + " m";
        }

        if (terrainText != null)
        {
            terrainText.text =
                "目前地形：" + GetTerrainName(currentTerrain);
        }

        if (speedText != null)
        {
            float speedKmh = gameSpeed * 3.6f;

            speedText.text =
                Mathf.RoundToInt(speedKmh) + " km/h";
        }

        if (progressBarFill != null)
        {
            progressBarFill.fillAmount =
                Mathf.Clamp01(distance / totalDistance);
        }

        if (nextTerrainText != null)
        {
            nextTerrainText.text =
                "下一段：" + GetTerrainName(nextTerrain) +
                "\n地形變更：" + Mathf.CeilToInt(
                    Mathf.Max(0f, terrainTimer)
                ) + " 秒";
        }

        UpdateSpeedStatusBar();
    }

    private string GetTerrainName(TerrainType terrain)
    {
        switch (terrain)
        {
            case TerrainType.UphillGentle:
                return "緩上坡";

            case TerrainType.UphillSteep:
                return "陡上坡";

            case TerrainType.Flat:
                return "平地";

            case TerrainType.DownhillGentle:
                return "緩下坡";

            case TerrainType.DownhillSteep:
                return "陡下坡";
        }

        return "未知地形";
    }

    private void FinishCollision()
    {
        if (gameFinished)
            return;

        collisionFailure = true;
        FinishGame();
    }

    private void FinishGame()
    {
        if (gameFinished)
            return;

        gameFinished = true;
        if (!collisionFailure) GymEquipmentProgress.Instance.MarkEquipmentCompleted("SpinBike");

        if (resultPanel != null)
            resultPanel.SetActive(true);

        if (resultText != null)
        {
            if (collisionFailure)
            {
                resultText.text =
                    "訓練失敗！\n下坡超速持續 10 秒，腳踏車摔倒！";
            }
            else
            {
                resultText.text = "CHALLENGE COMPLETE！";
            }
        }

        if (resultInstruction != null)
            resultInstruction.text = "按 E 返回健身房";
    }

    private void HandleResultInput()
    {
        if (!Input.GetKeyDown(KeyCode.E))
            return;

        SceneManager.LoadScene("gym");
    }
}
