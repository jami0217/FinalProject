
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using FinalProject.Gym.Core;

public class SquatChallengeManager : MonoBehaviour
{
    [Header("UI References")]
    public TMP_Text titleText;
    public TMP_Text timerText;
    public TMP_Text promptText;

    [Header("Start Panel")]
    public GameObject startPanel;

    [Header("Result Panel")]
    public GameObject resultPanel;
    public TMP_Text resultText;

    [Header("Player")]
    public Transform player;
    public Transform head;
    public Transform body;
    public Transform arms;
    public Transform upperLeg;
    public Transform lowerLeg;

    [Header("Squat Settings")]
    public float transitionSpeed = 8f;
    public float squatDrop = 90f;
    public float upperLegAngle = 35f;
    public float lowerLegAngle = -35f;

    [Header("State")]
    public bool isSquatting;

    [Header("Prompt Colors")]
    public Color standUpColor = new Color(0.15f, 0.55f, 1f);
    public Color squatColor = new Color(1f, 0.2f, 0.25f);

    [Header("Game Time")]
    public float gameDuration = 60f;
    private float remainingTime;

    [Header("Judgment Line")]
    public RectTransform judgmentLine;
    public float judgmentLineY = 210f;
    public float judgmentLineHeight = 10f;

    [Header("Obstacle Settings")]
    public RectTransform obstacleTemplate;
    public float obstacleHeight = 25f;
    public float minObstacleWidth = 50f;
    public float maxObstacleWidth = 180f;
    public float obstacleSpeed = 450f;
    public float minSpawnInterval = 1.5f;
    public float maxSpawnInterval = 3f;
    public float obstacleStartX = 1100f;
    public float obstacleEndX = -1100f;

    [Header("Obstacle Vertical Range")]
    public float obstacleUpperMinY = 260f;
    public float obstacleUpperMaxY = 450f;
    public float obstacleLowerMinY = -100f;
    public float obstacleLowerMaxY = 160f;

    [Header("Scene Settings")]
    public string gymSceneName = "gym";

    private RectTransform obstacleParent;

    private readonly List<RectTransform> obstacles =
        new List<RectTransform>();

    private RectTransform headRect;
    private RectTransform bodyRect;
    private RectTransform armsRect;
    private RectTransform upperLegRect;
    private RectTransform lowerLegRect;

    private Vector3 headStand;
    private Vector3 bodyStand;
    private Vector3 armsStand;
    private Vector3 upperLegStand;
    private Vector3 lowerLegStand;

    private Quaternion upperLegRotation;
    private Quaternion lowerLegRotation;

    private float upperLegLength;
    private float lowerLegLength;

    private float spawnTimer;
    private float nextSpawnTime;

    private bool initialized;
    private bool gameStarted;
    private bool gameOver;
    private bool gameWon;
    private bool squatInput;

    private void Start()
    {
        Initialize();
    }

    private void Initialize()
    {
        headRect = head as RectTransform;
        bodyRect = body as RectTransform;
        armsRect = arms as RectTransform;
        upperLegRect = upperLeg as RectTransform;
        lowerLegRect = lowerLeg as RectTransform;

        if (headRect != null)
            headStand = headRect.localPosition;

        if (bodyRect != null)
            bodyStand = bodyRect.localPosition;

        if (armsRect != null)
            armsStand = armsRect.localPosition;

        if (upperLegRect != null)
        {
            upperLegStand = upperLegRect.localPosition;
            upperLegRotation = upperLegRect.localRotation;
            upperLegLength = upperLegRect.rect.height;
        }

        if (lowerLegRect != null)
        {
            lowerLegStand = lowerLegRect.localPosition;
            lowerLegRotation = lowerLegRect.localRotation;
            lowerLegLength = lowerLegRect.rect.height;
        }

        if (judgmentLine != null)
        {
            Vector2 linePosition = judgmentLine.anchoredPosition;
            linePosition.y = judgmentLineY;
            judgmentLine.anchoredPosition = linePosition;

            Vector2 lineSize = judgmentLine.sizeDelta;
            lineSize.y = judgmentLineHeight;
            judgmentLine.sizeDelta = lineSize;
        }

        if (obstacleTemplate != null)
        {
            obstacleParent = obstacleTemplate.parent as RectTransform;
            obstacleTemplate.gameObject.SetActive(false);
        }

        initialized = true;

        gameStarted = false;
        gameOver = false;
        gameWon = false;
        squatInput = false;
        isSquatting = false;

        remainingTime = gameDuration;

        // 顯示開始面板，不修改面板內文字
        if (startPanel != null)
            startPanel.SetActive(true);

        // 隱藏結果面板
        if (resultPanel != null)
            resultPanel.SetActive(false);

        if (resultText != null)
            resultText.text = "";

        // 清空 Prompt，不再使用原本的提示功能
        if (promptText != null)
            promptText.text = "";

        UpdateTimer();

        if (titleText != null)
            titleText.text = "深蹲障礙挑戰";
    }

    private void Update()
    {
        if (!initialized)
            return;

        // 通關後按 E 返回健身房
        if (gameWon)
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                SceneManager.LoadScene(gymSceneName);
            }

            return;
        }

        // 失敗後按 E 重新開始
        if (gameOver)
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                StartGame();
            }

            return;
        }

        // 尚未開始時按 E 開始
        if (!gameStarted)
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                StartGame();
            }

            return;
        }

        // 倒數計時
        remainingTime -= Time.deltaTime;

        if (remainingTime <= 0f)
        {
            remainingTime = 0f;
            UpdateTimer();
            WinGame();
            return;
        }

        UpdateTimer();

        // 按住 S 蹲下，放開 S 站起
        squatInput = Input.GetKey(KeyCode.S);

        UpdatePose();
        UpdateJudgment();

        UpdateObstacleSystem();
        CheckObstacleCollision();
    }

    private void StartGame()
    {
        ClearObstacles();

        gameStarted = true;
        gameOver = false;
        gameWon = false;

        squatInput = false;
        isSquatting = false;

        remainingTime = gameDuration;

        spawnTimer = 0f;
        nextSpawnTime = Random.Range(
            minSpawnInterval,
            maxSpawnInterval
        );

        ResetPlayerPose();

        // 隱藏開始面板
        if (startPanel != null)
            startPanel.SetActive(false);

        // 隱藏結果面板
        if (resultPanel != null)
            resultPanel.SetActive(false);

        if (resultText != null)
            resultText.text = "";

        if (promptText != null)
            promptText.text = "";

        if (titleText != null)
            titleText.text = "深蹲障礙挑戰";

        UpdateTimer();
    }

    private void UpdateTimer()
    {
        if (timerText == null)
            return;

        int seconds = Mathf.CeilToInt(remainingTime);

        timerText.text = "剩餘時間：" +
            seconds.ToString("00") + " 秒";
    }

    private void ResetPlayerPose()
    {
        if (headRect != null)
            headRect.localPosition = headStand;

        if (bodyRect != null)
            bodyRect.localPosition = bodyStand;

        if (armsRect != null)
            armsRect.localPosition = armsStand;

        if (upperLegRect != null)
        {
            upperLegRect.localPosition = upperLegStand;
            upperLegRect.localRotation = upperLegRotation;
        }

        if (lowerLegRect != null)
        {
            lowerLegRect.localPosition = lowerLegStand;
            lowerLegRect.localRotation = lowerLegRotation;
        }
    }

    private void UpdatePose()
    {
        float squatBlend = squatInput ? 1f : 0f;

        isSquatting = squatInput;

        if (headRect != null)
        {
            Vector3 target = headStand;
            target.y -= squatDrop * squatBlend;

            headRect.localPosition = Vector3.Lerp(
                headRect.localPosition,
                target,
                Time.deltaTime * transitionSpeed
            );
        }

        if (bodyRect != null)
        {
            Vector3 target = bodyStand;
            target.y -= squatDrop * squatBlend;

            bodyRect.localPosition = Vector3.Lerp(
                bodyRect.localPosition,
                target,
                Time.deltaTime * transitionSpeed
            );
        }

        if (armsRect != null)
        {
            Vector3 target = armsStand;
            target.y -= squatDrop * squatBlend;

            armsRect.localPosition = Vector3.Lerp(
                armsRect.localPosition,
                target,
                Time.deltaTime * transitionSpeed
            );
        }

        UpdateLegs(squatBlend);
    }

    private void UpdateLegs(float blend)
    {
        if (upperLegRect == null || lowerLegRect == null)
            return;

        float upperAngle = upperLegAngle * blend;
        float lowerAngle = lowerLegAngle * blend;

        Quaternion targetUpperRotation =
            upperLegRotation *
            Quaternion.Euler(0f, 0f, upperAngle);

        Quaternion targetLowerRotation =
            lowerLegRotation *
            Quaternion.Euler(0f, 0f, lowerAngle);

        Vector3 hip = new Vector3(
            upperLegStand.x,
            upperLegStand.y + upperLegLength / 2f,
            upperLegStand.z
        );

        Vector3 kneeOffset =
            Quaternion.Euler(0f, 0f, upperAngle) *
            new Vector3(0f, -upperLegLength, 0f);

        Vector3 knee = hip + kneeOffset;

        Vector3 lowerCenterOffset =
            Quaternion.Euler(0f, 0f, lowerAngle) *
            new Vector3(0f, -lowerLegLength / 2f, 0f);

        Vector3 lowerCenter = knee + lowerCenterOffset;

        Vector3 targetLowerPosition = lowerCenter;

        upperLegRect.localRotation = Quaternion.Slerp(
            upperLegRect.localRotation,
            targetUpperRotation,
            Time.deltaTime * transitionSpeed
        );

        lowerLegRect.localRotation = Quaternion.Slerp(
            lowerLegRect.localRotation,
            targetLowerRotation,
            Time.deltaTime * transitionSpeed
        );

        upperLegRect.localPosition = Vector3.Lerp(
            upperLegRect.localPosition,
            upperLegStand,
            Time.deltaTime * transitionSpeed
        );

        lowerLegRect.localPosition = Vector3.Lerp(
            lowerLegRect.localPosition,
            targetLowerPosition,
            Time.deltaTime * transitionSpeed
        );
    }

    private void UpdateJudgment()
    {
        if (headRect == null || judgmentLine == null)
            return;
    }

    private void UpdateObstacleSystem()
    {
        spawnTimer += Time.deltaTime;

        if (spawnTimer >= nextSpawnTime)
        {
            SpawnObstacle();

            spawnTimer = 0f;

            nextSpawnTime = Random.Range(
                minSpawnInterval,
                maxSpawnInterval
            );
        }

        MoveObstacles();
    }

    private void SpawnObstacle()
    {
        if (obstacleTemplate == null || obstacleParent == null)
            return;

        bool spawnAbove = Random.value < 0.5f;

        float spawnY;

        if (spawnAbove)
        {
            spawnY = Random.Range(
                obstacleUpperMinY,
                obstacleUpperMaxY
            );
        }
        else
        {
            spawnY = Random.Range(
                obstacleLowerMinY,
                obstacleLowerMaxY
            );
        }

        RectTransform newObstacle = Instantiate(
            obstacleTemplate,
            obstacleParent
        );

        newObstacle.gameObject.SetActive(true);

        float width = Random.Range(
            minObstacleWidth,
            maxObstacleWidth
        );

        newObstacle.sizeDelta = new Vector2(
            width,
            obstacleHeight
        );

        newObstacle.anchoredPosition = new Vector2(
            obstacleStartX,
            spawnY
        );

        obstacles.Add(newObstacle);
    }

    private void MoveObstacles()
    {
        for (int i = obstacles.Count - 1; i >= 0; i--)
        {
            RectTransform obstacle = obstacles[i];

            if (obstacle == null)
            {
                obstacles.RemoveAt(i);
                continue;
            }

            Vector2 position = obstacle.anchoredPosition;

            position.x -= obstacleSpeed * Time.deltaTime;

            obstacle.anchoredPosition = position;

            if (position.x < obstacleEndX)
            {
                Destroy(obstacle.gameObject);
                obstacles.RemoveAt(i);
            }
        }
    }

    private void CheckObstacleCollision()
    {
        if (headRect == null)
            return;

        Bounds headBounds = GetWorldBounds(headRect);

        RectTransform playerRect = player as RectTransform;

        Bounds playerBounds = playerRect != null
            ? GetWorldBounds(playerRect)
            : headBounds;

        for (int i = 0; i < obstacles.Count; i++)
        {
            RectTransform obstacle = obstacles[i];

            if (obstacle == null)
                continue;

            Bounds obstacleBounds = GetWorldBounds(obstacle);

            bool obstacleAbove =
                obstacle.anchoredPosition.y > judgmentLineY;

            bool requiredSquatting = !obstacleAbove;

            bool horizontalOverlap =
                obstacleBounds.min.x <= playerBounds.max.x &&
                obstacleBounds.max.x >= playerBounds.min.x;

            if (horizontalOverlap)
            {
                if (isSquatting != requiredSquatting)
                {
                    EndGame();
                    return;
                }
            }

            if (headBounds.Intersects(obstacleBounds))
            {
                EndGame();
                return;
            }
        }
    }

    private Bounds GetWorldBounds(RectTransform rect)
    {
        Vector3[] corners = new Vector3[4];

        rect.GetWorldCorners(corners);

        Bounds bounds = new Bounds(
            corners[0],
            Vector3.zero
        );

        for (int i = 1; i < 4; i++)
        {
            bounds.Encapsulate(corners[i]);
        }

        return bounds;
    }

    private void EndGame()
    {
        gameOver = true;
        gameStarted = false;

        squatInput = false;
        isSquatting = false;

        if (timerText != null)
            timerText.text = "挑戰失敗";

        if (resultText != null)
        {
            resultText.text =
                "CHALLENGE FAILED！\n" +
                "挑戰失敗！\n\n" +
                "按 E 重新開始";
        }

        if (resultPanel != null)
            resultPanel.SetActive(true);

        if (promptText != null)
            promptText.text = "";
    }

    private void WinGame()
    {
        GymEquipmentProgress.Instance.MarkEquipmentCompleted("Squat");
        gameWon = true;
        gameStarted = false;

        squatInput = false;
        isSquatting = false;

        if (timerText != null)
            timerText.text = "00:00";

        if (resultText != null)
        {
            resultText.text =
                "CHALLENGE COMPLETE！\n" +
                "挑戰成功！\n\n" +
                "按 E 返回健身房";
        }

        if (resultPanel != null)
            resultPanel.SetActive(true);

        if (promptText != null)
            promptText.text = "";
    }

    private void ClearObstacles()
    {
        for (int i = obstacles.Count - 1; i >= 0; i--)
        {
            if (obstacles[i] != null)
                Destroy(obstacles[i].gameObject);
        }

        obstacles.Clear();
    }
}
