
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class SquatChallengeManager : MonoBehaviour
{
    private enum GameState
    {
        Ready,
        Playing,
        Failed,
        Success
    }

    [Header("UI References")]
    public TMP_Text titleText;
    public TMP_Text timerText;
    public TMP_Text promptText;

    [Header("Player")]
    public Transform player;
    public SquatChallengeManager playerController;

    [Header("Obstacle")]
    public Transform obstacleSpawner;
    public GameObject obstacleGroupPrefab;

    [Header("Game Settings")]
    public float gameDuration = 30f;
    public float obstacleSpeed = 4.2f;
    public float spawnInterval = 2.8f;
    public float firstSpawnDelay = 0.8f;
    public float promptDistance = 7f;
    public float destroyX = -11f;

    [Header("Obstacle Gap")]
    public float gapHeight = 0.6f;

    [Header("Scene Settings")]
    public string gymSceneName = "gym";

    [Header("Prompt Colors")]
    public Color standUpColor = new Color(0.15f, 0.55f, 1f);
    public Color squatColor = new Color(1f, 0.2f, 0.25f);

    private GameState state = GameState.Ready;

    private float remainingTime;
    private float spawnTimer;

    private readonly List<GameObject> obstacles =
        new List<GameObject>();

    void Start()
    {
        if (player != null && playerController == null)
        {
            playerController =
                player.GetComponent<SquatChallengeManager>();
        }

        if (player != null)
        {
            PlayerCollisionRelay relay =
                player.GetComponent<PlayerCollisionRelay>();

            if (relay == null)
            {
                relay =
                    player.gameObject.AddComponent<PlayerCollisionRelay>();
            }

            relay.manager = this;
        }

        ResetGame();
    }

    void Update()
    {
        HandleInput();

        if (state != GameState.Playing)
            return;

        UpdateTimer();

        if (state != GameState.Playing)
            return;

        UpdateSpawning();
        MoveObstacles();
        UpdatePrompt();
    }

    // E 鍵控制
    void HandleInput()
    {
        if (!Input.GetKeyDown(KeyCode.E))
            return;

        switch (state)
        {
            case GameState.Ready:
                StartGame();
                break;

            case GameState.Failed:
                StartGame();
                break;

            case GameState.Success:
                SceneManager.LoadScene(gymSceneName);
                break;
        }
    }

    // 重設遊戲
    void ResetGame()
    {
        state = GameState.Ready;

        remainingTime = gameDuration;
        spawnTimer = firstSpawnDelay;

        ClearObstacles();

        if (playerController != null)
        {
            playerController.ResetPose();
        }

        if (titleText != null)
            titleText.text = "深蹲挑戰";

        if (timerText != null)
        {
            timerText.text =
                "剩餘時間：" + Mathf.CeilToInt(gameDuration);
        }

        if (promptText != null)
        {
            promptText.text = "按 E 開始遊戲";
            promptText.color = Color.white;
        }
    }

    // 開始遊戲
    void StartGame()
    {
        ResetGame();

        state = GameState.Playing;

        if (titleText != null)
            titleText.text = "深蹲挑戰";

        if (promptText != null)
            promptText.text = "";
    }

    // 倒數計時
    void UpdateTimer()
    {
        remainingTime -= Time.deltaTime;

        if (timerText != null)
        {
            timerText.text =
                "剩餘時間：" +
                Mathf.CeilToInt(Mathf.Max(0f, remainingTime));
        }

        if (remainingTime <= 0f)
        {
            CompleteGame();
        }
    }

    // 障礙物生成計時
    void UpdateSpawning()
    {
        spawnTimer -= Time.deltaTime;

        if (spawnTimer <= 0f)
        {
            SpawnObstacle();
            spawnTimer = spawnInterval;
        }
    }

    // 生成障礙物
    void SpawnObstacle()
    {
        if (obstacleGroupPrefab == null ||
            obstacleSpawner == null ||
            player == null ||
            playerController == null)
        {
            return;
        }

        // true = 必須站起
        // false = 必須深蹲
        bool standRequired = Random.value > 0.5f;

        // 根據要求姿勢取得頭部高度
        float requiredHeadHeight = standRequired
            ? playerController.headStand.y
            : playerController.headSquat.y;

        // 將缺口中心對準要求的頭部高度
        float obstacleY =
            player.position.y + requiredHeadHeight;

        GameObject obstacle = Instantiate(
            obstacleGroupPrefab,
            new Vector3(
                obstacleSpawner.position.x,
                obstacleY,
                0f
            ),
            Quaternion.identity
        );

        // 障礙物碰撞器設為 Trigger
        Collider2D[] colliders =
            obstacle.GetComponentsInChildren<Collider2D>();

        foreach (Collider2D col in colliders)
        {
            col.isTrigger = true;
        }

        SquatObstacleMarker marker =
            obstacle.AddComponent<SquatObstacleMarker>();

        marker.standRequired = standRequired;

        obstacles.Add(obstacle);
    }

    // 障礙物向左移動
    void MoveObstacles()
    {
        for (int i = obstacles.Count - 1; i >= 0; i--)
        {
            GameObject obstacle = obstacles[i];

            if (obstacle == null)
            {
                obstacles.RemoveAt(i);
                continue;
            }

            obstacle.transform.position +=
                Vector3.left * obstacleSpeed * Time.deltaTime;

            if (obstacle.transform.position.x < destroyX)
            {
                Destroy(obstacle);
                obstacles.RemoveAt(i);
            }
        }
    }

    // 顯示姿勢提示
    void UpdatePrompt()
    {
        if (promptText == null || player == null)
            return;

        GameObject nearest = null;
        float nearestDistance = float.MaxValue;

        foreach (GameObject obstacle in obstacles)
        {
            if (obstacle == null)
                continue;

            float distance =
                obstacle.transform.position.x - player.position.x;

            if (distance >= 0f && distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = obstacle;
            }
        }

        if (nearest == null || nearestDistance > promptDistance)
        {
            promptText.text = "";
            return;
        }

        SquatObstacleMarker marker =
            nearest.GetComponent<SquatObstacleMarker>();

        if (marker == null)
            return;

        if (marker.standRequired)
        {
            promptText.text = "站起！";
            promptText.color = standUpColor;
        }
        else
        {
            promptText.text = "蹲下！";
            promptText.color = squatColor;
        }
    }

    // 玩家撞到障礙物
    public void PlayerHitObstacle()
    {
        if (state != GameState.Playing)
            return;

        FailGame();
    }

    // 失敗
    void FailGame()
    {
        state = GameState.Failed;

        ClearObstacles();

        if (promptText != null)
        {
            promptText.text = "撞到了！\n按 E 重新挑戰";
            promptText.color = squatColor;
        }
    }

    // 成功
    void CompleteGame()
    {
        state = GameState.Success;

        ClearObstacles();

        if (promptText != null)
        {
            promptText.text =
                "恭喜完成訓練！\n按 E 返回健身房";

            promptText.color = Color.green;
        }
    }

    // 清除所有障礙物
    void ClearObstacles()
    {
        foreach (GameObject obstacle in obstacles)
        {
            if (obstacle != null)
                Destroy(obstacle);
        }

        obstacles.Clear();
    }
}

// 障礙物姿勢標記
public class SquatObstacleMarker : MonoBehaviour
{
    public bool standRequired;
}

// 玩家碰撞接收器
public class PlayerCollisionRelay : MonoBehaviour
{
    public SquatChallengeManager manager;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (manager == null)
            return;

        // 只接受障礙物的碰撞
        SquatObstacleMarker marker =
            other.GetComponentInParent<SquatObstacleMarker>();

        if (marker != null)
        {
            manager.PlayerHitObstacle();
        }
    }
}

