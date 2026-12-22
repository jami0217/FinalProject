using FinalProject.Gym.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SpinBikeManager : MonoBehaviour
{
    [Header("Start Panel")]
    public GameObject startPanel;
    public TMP_Text startTitleText;
    public TMP_Text startInstruction;

    [Header("Ride UI")]
    public TMP_Text distanceText;
    public TMP_Text terrainText;
    public TMP_Text warningText;
    public TMP_Text nextTerrainText;
    public TMP_Text speedText;
    public Image speedStatusBar;
    public Image progressBarFill;

    [Header("Result UI")]
    public GameObject resultPanel;
    public TMP_Text resultText;
    public TMP_Text resultInstruction;

    [Header("Old Scene Text")]
    [Tooltip("拖入場景中獨立放置、仍顯示舊版內容的文字元件。")]
    [SerializeField] private Graphic[] legacyTextToHide;

    [Header("Road Visual")]
    public RectTransform roadSurface;
    public RectTransform playerBike;
    public RectTransform[] roadDashedLines;
    public float roadMarkingSpeed = 45f;
    public float flatBikeHeight = -150f;
    public float uphillBikeHeight = -200f;
    public float downhillBikeHeight = 0f;
    public float bikeMovementSmoothness = 2f;
    public float bikeRotationSmoothness = 2f;
    public float bikeRotationMultiplier = 1f;
    public float steepSlopeAngle = 11f;

    [Header("Easy Ride")]
    [SerializeField, Min(1)] private int distanceGoalMetres = 300;
    [SerializeField, Min(0.1f)] private float pedalImpulse = 2.2f;
    public float maxUphillSpeedKmh = 15f;
    public float maxFlatSpeedKmh = 35f;
    [SerializeField, Min(1f)] private float maxDownhillSpeedKmh = 40f;
    public float brakeDeceleration = 12f;

    private const float KmhPerMetrePerSecond = 3.6f;
    private const float TerrainCycleSeconds = 25f;
    private const float ClimbStart = 8f / 25f;
    private const float DescentStart = 16f / 25f;

    private enum Screen { Ready, Riding, Result }
    private enum Terrain { Flat, Climb, Descent }

    private Screen screen;
    private Terrain terrain;
    private KeyCode lastPedal;
    private int goal;
    private float elapsed;
    private float distance;
    private float speed;
    private bool equipmentRecorded;

    private void Start()
    {
        ResetRide();
        ShowScreen(Screen.Ready);
        SetLabel(startTitleText != null ? startTitleText : terrainText, "健身車挑戰");
        SetLabel(startInstruction != null ? startInstruction : warningText,
            $"按 E 開始｜騎滿 {goal} m 即完成\nA、D 交替踩踏｜S 煞車");
    }

    private void Update()
    {
        switch (screen)
        {
            case Screen.Ready:
                if (Input.GetKeyDown(KeyCode.E))
                    BeginRide();
                break;

            case Screen.Riding:
                Ride();
                break;

            case Screen.Result:
                if (Input.GetKeyDown(KeyCode.E))
                    SceneManager.LoadScene("gym");
                else if (Input.GetKeyDown(KeyCode.R))
                    BeginRide();
                break;
        }
    }

    private void BeginRide()
    {
        ResetRide();
        ShowScreen(Screen.Riding);
        UpdateRideUI();
    }

    private void ResetRide()
    {
        goal = Mathf.Max(1, distanceGoalMetres);
        elapsed = 0f;
        distance = 0f;
        speed = 0f;
        terrain = Terrain.Flat;
        lastPedal = KeyCode.None;
        UpdateVisuals(1f);
    }

    private void Ride()
    {
        float step = Time.deltaTime;
        if (step <= 0f)
            return;

        Terrain currentTerrain = terrain;
        float limit = GetSpeedLimit(currentTerrain) / KmhPerMetrePerSecond;
        speed = Mathf.Min(speed, limit);

        bool braking = Input.GetKey(KeyCode.S);
        if (!braking)
            ReadPedal(currentTerrain, limit);

        // Uphill loses speed faster. On the descent the bike keeps rolling longer.
        float resistance = braking ? Mathf.Max(1f, brakeDeceleration)
            : currentTerrain == Terrain.Climb ? 1.15f
            : currentTerrain == Terrain.Descent ? 0.45f : 0.85f;
        float previousSpeed = speed;
        speed = Mathf.MoveTowards(speed, 0f, resistance * step);
        float travelled = (previousSpeed + speed) * 0.5f * step;
        distance += travelled;
        elapsed += step;

        // Keep the original flat/climb/descent sequence cycling without a ride deadline.
        float fraction = Mathf.Repeat(elapsed, TerrainCycleSeconds) / TerrainCycleSeconds;
        terrain = fraction < ClimbStart ? Terrain.Flat
            : fraction < DescentStart ? Terrain.Climb : Terrain.Descent;

        MoveRoadMarkings(travelled);
        UpdateVisuals(step);

        if (distance >= goal)
            FinishRide();
        else
            UpdateRideUI();
    }

    private void ReadPedal(Terrain currentTerrain, float limit)
    {
        bool left = Input.GetKeyDown(KeyCode.A);
        bool right = Input.GetKeyDown(KeyCode.D);
        if (left == right)
            return;

        KeyCode key = left ? KeyCode.A : KeyCode.D;
        if (key == lastPedal)
            return;

        lastPedal = key;
        float impulse = Mathf.Max(0.1f, pedalImpulse);
        if (currentTerrain == Terrain.Climb)
            impulse *= 0.8f;
        speed = Mathf.Min(limit, speed + impulse);
    }

    private float GetSpeedLimit(Terrain currentTerrain)
    {
        float limit = currentTerrain == Terrain.Climb ? maxUphillSpeedKmh
            : currentTerrain == Terrain.Descent ? maxDownhillSpeedKmh : maxFlatSpeedKmh;
        return Mathf.Max(1f, limit);
    }

    private void UpdateRideUI()
    {
        string terrainName = terrain == Terrain.Climb ? "上坡"
            : terrain == Terrain.Descent ? "下坡" : "平路";
        SetLabel(terrainText, terrainName);
        SetLabel(distanceText, $"{Mathf.FloorToInt(distance)} / {goal} m");
        SetLabel(nextTerrainText, $"騎乘 {Mathf.FloorToInt(elapsed)} 秒");
        SetLabel(speedText, $"{Mathf.RoundToInt(speed * KmhPerMetrePerSecond)} km/h");
        SetLabel(warningText, "");

        if (progressBarFill != null)
            progressBarFill.fillAmount = Mathf.Clamp01(distance / goal);
        if (speedStatusBar != null)
            speedStatusBar.fillAmount =
                Mathf.Clamp01(speed * KmhPerMetrePerSecond / GetSpeedLimit(terrain));
    }

    private void FinishRide()
    {
        bool passed = distance >= goal;
        ShowScreen(Screen.Result);

        string title = passed ? "訓練完成" : "再試一次";
        SetLabel(resultText != null ? resultText : warningText,
            $"{title}\n騎了 {Mathf.FloorToInt(distance)} m｜目標 {goal} m");
        SetLabel(resultInstruction != null ? resultInstruction : nextTerrainText,
            "R 再玩一次｜E 返回健身房");

        if (passed && !equipmentRecorded)
        {
            GymEquipmentProgress.Instance.MarkEquipmentCompleted("SpinBike");
            equipmentRecorded = true;
        }
    }

    private void ShowScreen(Screen next)
    {
        screen = next;
        if (startPanel != null)
            startPanel.SetActive(next == Screen.Ready);
        if (resultPanel != null)
            resultPanel.SetActive(next == Screen.Result);

        // Clear labels individually because some scenes place them outside their panels.
        SetLabel(startTitleText, "");
        SetLabel(startInstruction, "");
        SetLabel(resultText, "");
        SetLabel(resultInstruction, "");
        SetLabel(distanceText, "");
        SetLabel(terrainText, "");
        SetLabel(warningText, "");
        SetLabel(nextTerrainText, "");
        SetLabel(speedText, "");

        bool riding = next == Screen.Riding;
        if (speedStatusBar != null)
            speedStatusBar.enabled = riding;
        if (progressBarFill != null)
            progressBarFill.enabled = riding;

        if (legacyTextToHide == null)
            return;

        foreach (Graphic label in legacyTextToHide)
        {
            if (label != null)
                label.enabled = false;
        }
    }

    private static void SetLabel(TMP_Text label, string value)
    {
        if (label == null)
            return;

        label.text = value;
        label.enabled = value.Length > 0;
    }

    private void MoveRoadMarkings(float travelled)
    {
        if (roadSurface == null || roadDashedLines == null || travelled <= 0f)
            return;

        float width = roadSurface.rect.width;
        if (width <= 0f)
            return;

        float halfWidth = width * 0.5f;
        foreach (RectTransform dash in roadDashedLines)
        {
            if (dash == null)
                continue;

            Vector2 position = dash.anchoredPosition;
            position.x = Mathf.Repeat(position.x - travelled * roadMarkingSpeed + halfWidth, width)
                - halfWidth;
            dash.anchoredPosition = position;
        }
    }

    private void UpdateVisuals(float deltaTime)
    {
        float slope = terrain == Terrain.Climb ? Mathf.Abs(steepSlopeAngle)
            : terrain == Terrain.Descent ? -Mathf.Abs(steepSlopeAngle) : 0f;
        if (roadSurface != null)
        {
            roadSurface.localRotation = Quaternion.Lerp(roadSurface.localRotation,
                Quaternion.Euler(0f, 0f, slope), deltaTime * 2f);
        }

        if (playerBike == null)
            return;

        float height = terrain == Terrain.Climb ? uphillBikeHeight
            : terrain == Terrain.Descent ? downhillBikeHeight : flatBikeHeight;
        Vector2 position = playerBike.anchoredPosition;
        position.y = Mathf.Lerp(position.y, height, deltaTime * bikeMovementSmoothness);
        playerBike.anchoredPosition = position;
        playerBike.localRotation = Quaternion.Lerp(playerBike.localRotation,
            Quaternion.Euler(0f, 0f, slope * bikeRotationMultiplier), deltaTime * bikeRotationSmoothness);
    }
}
