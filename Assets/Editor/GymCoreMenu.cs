using FinalProject.Gym.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class GymCoreMenu
{
    [MenuItem("Tools/Gym/Create Anxiety Core System")]
    private static void Create()
    {
        GymGameBridge existing = Object.FindFirstObjectByType<GymGameBridge>(FindObjectsInactive.Include);
        if (existing != null) { Selection.activeGameObject = existing.gameObject; return; }
        GameObject root = GymCoreFactory.CreateSystem();
        Undo.RegisterCreatedObjectUndo(root, "Create Gym Anxiety Core");
        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
    }
    [MenuItem("Tools/Gym/Create Anxiety Core System", true)]
    private static bool CanCreate() => !Application.isPlaying && PrefabStageUtility.GetCurrentPrefabStage() == null;
}

[CustomEditor(typeof(GymInnerThoughts))]
public sealed class GymInnerThoughtsEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("每句外面的方框：展開 Screen Thought Appearance，可調整 Text Color、Frame Color、Frame Thickness、Frame Padding 和 Background Color（Alpha 0 為透明底）。\n文字大小：Screen Thoughts → Font Size；關閉 Auto Size Text 可使用固定字級。修改後記得在停止 Play 時儲存 Scene。", MessageType.Info);
        EditorGUILayout.HelpBox("內心話由你填寫：展開 Thoughts，每個元素輸入一句。高焦慮文字沿用同一份清單；空白與重複句子會略過，句子不足時會輪替重用。\nScreen Thoughts：Start Anxiety 預設 50（必須超過），Full Anxiety 預設 90，Maximum Visible 預設 30。超過門檻後不需要 NPC 在旁邊。\n對話、反思、小遊戲、暫停與結算時隱藏，避免遮住閱讀和操作。Play 中可在 GymGameManager 的 Anxiety Manager 按 50／51／70／90 驗證；文字請在停止 Play 後編輯並儲存 Scene。", MessageType.Info);
    }
}

[CustomEditor(typeof(AnxietyManager))]
public sealed class AnxietyManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        if (!Application.isPlaying) return;
        AnxietyManager anxiety = (AnxietyManager)target;
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("目前焦慮", anxiety.Value.ToString("F1"));
        EditorGUILayout.LabelField("有效交流次數", anxiety.SuccessfulExchanges.ToString());
        EditorGUILayout.LabelField("反思階段", anxiety.ReflectionPhase.ToString());
        EditorGUILayout.LabelField("操作難度倍率", anxiety.DifficultyModifier.ToString("F2"));
        EditorGUILayout.LabelField("目標震動強度", anxiety.ShakeIntensity.ToString("F2"));
        anxiety.HoldValueForEditorTesting = EditorGUILayout.Toggle("暫時固定焦慮（測試）", anxiety.HoldValueForEditorTesting);
        EditorGUILayout.BeginHorizontal();
        foreach (int value in new[] { 0, 50, 51, 70, 90, 100 })
            if (GUILayout.Button(value.ToString())) { anxiety.HoldValueForEditorTesting = true; anxiety.SetValue(value); }
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.HelpBox("只供 Play 模式驗收。固定只暫停環境焦慮增減，反思後的漸降仍會運作。下方切換沿用現有 Scene，不修改 Build Settings 或器材入口。", MessageType.Info);
        if (GUILayout.Button("測試切換：現有 Treadmill Scene")) LoadForTesting("Assets/Scenes/Treadmill.unity");
        if (GUILayout.Button("測試返回：現有 gym Scene")) LoadForTesting("Assets/Scenes/gym.unity");
    }
    private static void LoadForTesting(string path)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
            EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
        else Debug.LogWarning("找不到既有測試場景：" + path);
    }
}

[CustomEditor(typeof(GymProgressManager))]
public sealed class GymProgressManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        GymProgressManager progress = (GymProgressManager)target;
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("以下測試按鈕只存在 Unity Editor，正式遊戲不會提供模擬完成入口。", MessageType.Info);
        using (new EditorGUI.DisabledScope(!Application.isPlaying || (GymGameManager.Instance != null && GymGameManager.Instance.IsMiniGameOpen)))
        {
            if (!Application.isPlaying) return;
            foreach (GymStationDefinition station in progress.Stations)
                if (GUILayout.Button("模擬完成：" + station.displayName)) { progress.StartStation(station.id); progress.CompleteStation(station.id); }
        }
    }
}

[CustomEditor(typeof(GymVeteranNPC))]
public sealed class GymVeteranNPCEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        if (!Application.isPlaying) return;
        GymVeteranNPC npc = (GymVeteranNPC)target;
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("顯示姓名", npc.DisplayName);
        EditorGUILayout.LabelField("FSM 狀態", npc.State.ToString());
        EditorGUILayout.LabelField("玩家距離", npc.PlayerDistance.ToString("F2"));
        EditorGUILayout.LabelField("可回應 / 焦慮來源", npc.CanTalk + " / " + npc.IsAnxietySource);
        using (new EditorGUI.DisabledScope(!npc.isActiveAndEnabled))
            if (GUILayout.Button("模擬婉拒 / 離開")) npc.Dismiss();
        if (GUILayout.Button("選取核心系統"))
        {
            if (GymGameBridge.Instance != null) Selection.activeGameObject = GymGameBridge.Instance.gameObject;
        }
        Repaint();
    }
}
