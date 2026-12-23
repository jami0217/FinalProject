using System.Collections.Generic;
using UnityEngine;
using FinalProject.Gym.NPC;

public class NPCRuntimeDebugger : MonoBehaviour
{
    [SerializeField, Tooltip("每隔幾秒印出一次狀態報告")]
    private float reportInterval = 1.0f;

    private float timer;
    private readonly Dictionary<NPCWander2D, int> lastVisualIds = new Dictionary<NPCWander2D, int>();
    private readonly Dictionary<NPCWander2D, int> rebuildCounts = new Dictionary<NPCWander2D, int>();
    private readonly Dictionary<NPCWander2D, float> lastNormalizedTimes = new Dictionary<NPCWander2D, float>();
    private readonly Dictionary<NPCWander2D, string> lastSpriteNames = new Dictionary<NPCWander2D, string>();

    private void Update()
    {
        NPCWander2D[] npcs = FindObjectsByType<NPCWander2D>(FindObjectsSortMode.None);

        // 每一幀偵測 NPC 的視覺子物件有沒有被重新 Instantiate
        foreach (var npc in npcs)
        {
            Animator anim = npc.GetComponentInChildren<Animator>();
            if (anim == null) continue;

            int currentId = anim.gameObject.GetInstanceID();
            if (lastVisualIds.TryGetValue(npc, out int prevId))
            {
                if (currentId != prevId)
                {
                    rebuildCounts[npc] = rebuildCounts.TryGetValue(npc, out int c) ? c + 1 : 1;
                    lastVisualIds[npc] = currentId;
                }
            }
            else
            {
                lastVisualIds[npc] = currentId;
                rebuildCounts[npc] = 0;
            }
        }

        timer += Time.unscaledDeltaTime;
        if (timer < reportInterval) return;
        timer = 0f;

        Debug.Log($"===== [NPC即時監控] Time.timeScale = {Time.timeScale} =====");

        foreach (var npc in npcs)
        {
            Animator anim = npc.GetComponentInChildren<Animator>();
            SpriteRenderer sr = anim != null ? anim.GetComponentInChildren<SpriteRenderer>() : npc.GetComponentInChildren<SpriteRenderer>();

            if (anim == null)
            {
                Debug.LogWarning($"[NPC] {npc.name}：目前底下找不到任何 Animator！");
                continue;
            }

            AnimatorStateInfo state = anim.GetCurrentAnimatorStateInfo(0);
            float normTime = state.normalizedTime;
            string spriteName = (sr != null && sr.sprite != null) ? sr.sprite.name : "NULL";

            int rebuilds = rebuildCounts.TryGetValue(npc, out int r) ? r : 0;
            rebuildCounts[npc] = 0;

            float prevTime = lastNormalizedTimes.TryGetValue(npc, out float pt) ? pt : -1f;
            string prevSprite = lastSpriteNames.TryGetValue(npc, out string ps) ? ps : "";

            bool timeMoved = Mathf.Abs(normTime - prevTime) > 0.001f;
            bool spriteChanged = spriteName != prevSprite;

            lastNormalizedTimes[npc] = normTime;
            lastSpriteNames[npc] = spriteName;

            Debug.Log(
                $"[NPC] {npc.name} | 物件={anim.gameObject.name} | " +
                $"重建次數={rebuilds}次/秒 | " +
                $"Animator.enabled={anim.enabled}, speed={anim.speed}, mode={anim.updateMode} | " +
                $"進度={normTime:F2} (有在跑={timeMoved}) | " +
                $"圖片={spriteName} (有換圖={spriteChanged})"
            );
        }
    }
}
