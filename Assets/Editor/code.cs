#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using FinalProject.Gym.NPC;

public static class NPCAnimationDiagnosticTool
{
    private static readonly string[] Directions = { "下 (Down)", "左 (Left)", "右 (Right)", "上 (Up)" };

    [MenuItem("Tools/檢查 NPC 動畫設定")]
    public static void RunDiagnostic()
    {
        NPCSpawner2D spawner = Object.FindFirstObjectByType<NPCSpawner2D>();
        if (spawner == null)
        {
            Debug.LogError("[診斷失敗] 場景中找不到掛有 NPCSpawner2D 的物件！請先打開 gym 場景。");
            return;
        }

        SerializedObject so = new SerializedObject(spawner);
        Debug.Log("========== 開始檢查 NPC 動畫設定 ==========");

        CheckGroup(so, "ameliaIdlePrefabs", "ameliaRunPrefabs", "Amelia");
        CheckGroup(so, "bobIdlePrefabs", "bobRunPrefabs", "Bob");

        Debug.Log("========== 檢查結束 ==========");
    }

    private static void CheckGroup(SerializedObject so, string idlePropName, string runPropName, string characterName)
    {
        SerializedProperty idleProp = so.FindProperty(idlePropName);
        SerializedProperty runProp = so.FindProperty(runPropName);

        if (idleProp == null || runProp == null)
        {
            Debug.LogError($"[{characterName}] 找不到欄位 {idlePropName} 或 {runPropName}，請確認 NPCSpawner2D 變數名稱。");
            return;
        }

        for (int i = 0; i < 4; i++)
        {
            GameObject idleObj = i < idleProp.arraySize ? idleProp.GetArrayElementAtIndex(i).objectReferenceValue as GameObject : null;
            GameObject runObj = i < runProp.arraySize ? runProp.GetArrayElementAtIndex(i).objectReferenceValue as GameObject : null;
            string dir = Directions[i];

            if (idleObj == null)
                Debug.LogError($"[{characterName} - {dir}] Idle Prefab 是空的 (None)！");
            if (runObj == null)
                Debug.LogError($"[{characterName} - {dir}] Run Prefab 是空的 (None)！這會導致整組動畫被跳過。");

            if (idleObj != null && runObj != null)
            {
                if (idleObj == runObj)
                {
                    Debug.LogError($"[{characterName} - {dir}] Run Prefab 跟 Idle Prefab 指派到同一個物件了：{idleObj.name}");
                }
                else if (runObj.name.StartsWith(idleObj.name))
                {
                    Debug.LogWarning($"[{characterName} - {dir}] 名稱前綴重疊！Idle='{idleObj.name}'，Run='{runObj.name}'。在 NPCWander2D 使用 StartsWith 比對時會誤判而不切換動畫！");
                }

                CheckAnimator(runObj, $"{characterName} Run ({dir})");
            }
        }
    }

    private static void CheckAnimator(GameObject prefab, string label)
    {
        Animator animator = prefab.GetComponentInChildren<Animator>(true);
        if (animator == null)
        {
            Debug.LogError($"[{label}] Prefab '{prefab.name}' 裡面沒有 Animator 元件！");
            return;
        }

        if (animator.runtimeAnimatorController == null)
        {
            Debug.LogError($"[{label}] Prefab '{prefab.name}' 的 Animator 沒有指派 Controller！");
            return;
        }

        AnimatorController controller = animator.runtimeAnimatorController as AnimatorController;
        if (controller != null && controller.layers.Length > 0)
        {
            var defaultState = controller.layers[0].stateMachine.defaultState;
            if (defaultState == null)
            {
                Debug.LogError($"[{label}] Controller '{controller.name}' 沒有設定 Default State！");
                return;
            }

            if (defaultState.motion is AnimationClip clip)
            {
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                if (!settings.loopTime)
                {
                    Debug.LogWarning($"[{label}] 動畫片段 '{clip.name}' 沒有勾選 Loop Time！播完一次就會停住。");
                }
                else
                {
                    Debug.Log($"[{label}] 正常 ✅ (Prefab: {prefab.name}, 預設動畫: {clip.name}, LoopTime: 開啟)");
                }
            }
            else
            {
                Debug.LogWarning($"[{label}] Default State '{defaultState.name}' 的 Motion 不是單一 AnimationClip 或為空。");
            }
        }
    }
}
#endif
