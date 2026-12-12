using System;
using System.IO;
using System.Linq;
using FinalProject.Gym.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class AdamTransformationSetup
{
    public const string MenuPath = "Tools/Gym/Initialize Adam Transformation (Reuse Existing Player)";

    [MenuItem(MenuPath)]
    public static void InitializeSelectedScene()
    {
        try
        {
            Scene scene = Selection.activeGameObject != null ? Selection.activeGameObject.scene : SceneManager.GetActiveScene();
            Require(CanInitialize() && scene.IsValid() && scene.isLoaded, "請停止 Play，開啟 gym Scene 後再執行。");
            Player[] players = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Player>(true)).ToArray();
            GymGameBridge[] cores = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<GymGameBridge>(true)).ToArray();
            Require(cores.Length == 1, "請開啟含一個既有 GymGameBridge 的 gym Scene；工具不會建立新核心。");
            Player player = Selection.activeGameObject != null ? Selection.activeGameObject.GetComponentInParent<Player>() : null;
            if (player == null) { Require(players.Length == 1, "Scene 必須只有一個 Player，或先選取要設定的既有玩家。"); player = players[0]; }
            Player corePlayer = new SerializedObject(cores[0]).FindProperty("player").objectReferenceValue as Player;
            Require(corePlayer == null || corePlayer == player, "選取的 Player 與現有 GymGameBridge.Player 不同，未修改任何物件。");
            AdamTransformationController controller = player.GetComponent<AdamTransformationController>();
            SerializedObject existing = controller != null ? new SerializedObject(controller) : null;
            SpriteRenderer renderer = existing?.FindProperty("playerVisualSpriteRenderer").objectReferenceValue as SpriteRenderer;
            Animator animator = existing?.FindProperty("playerVisualAnimator").objectReferenceValue as Animator;
            Transform root = existing?.FindProperty("playerVisualRoot").objectReferenceValue as Transform;
            if (renderer == null) renderer = player.GetComponentInChildren<SpriteRenderer>(true);
            Require(renderer != null && renderer.transform.IsChildOf(player.transform), "找不到玩家底下的 SpriteRenderer。");
            bool createVisual = renderer.transform == player.transform;
            if (createVisual)
            {
                Require(player.GetComponent<Animator>() == null, "玩家根物件含 Animator，需先確認動畫綁定。請使用純美術子物件，工具不會改寫根物件 Animator。");
                Require(player.transform.Find("AdamVisual") == null, "已存在 AdamVisual，但引用未連接；請先將其 Artwork SpriteRenderer 拖進控制器再重試。");
            }
            else
            {
                if (root == null) root = renderer.transform;
                if (animator == null) animator = renderer.GetComponent<Animator>();
                Require(root != player.transform && root.IsChildOf(player.transform), "Visual Root 必須是玩家的美術子物件。");
                Require(root.GetComponentInChildren<Collider2D>(true) == null && root.GetComponentInChildren<Rigidbody2D>(true) == null
                    && root.GetComponentInChildren<Collider>(true) == null && root.GetComponentInChildren<Rigidbody>(true) == null,
                    "Visual Root 含物理元件，請指定純美術子物件；工具不會移動或刪除碰撞設定。");
                Require(animator == null || (animator.transform != player.transform && animator.transform.IsChildOf(player.transform)), "Animator 不可指向玩家根物件或其他角色。");
            }
            string backup = BackupScene(scene);
            Undo.IncrementCurrentGroup(); int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Initialize Adam Transformation");
            try
            {
                if (controller == null) controller = Undo.AddComponent<AdamTransformationController>(player.gameObject);
                if (createVisual)
                {
                    SpriteRenderer original = renderer;
                    root = CreateChild("AdamVisual", player.transform, original.gameObject.layer).transform;
                    GameObject artwork = CreateChild("Artwork", root, original.gameObject.layer);
                    renderer = Undo.AddComponent<SpriteRenderer>(artwork);
                    AdamTransformationController.CopyRendererForEditor(original, renderer);
                    animator = Undo.AddComponent<Animator>(artwork);
                    animator.enabled = false; animator.applyRootMotion = false;
                    Undo.RecordObject(original, "Keep original renderer as backup"); original.enabled = false;
                }
                Undo.RecordObject(controller, "Connect Adam visual references");
                controller.ConfigureEditorReferences(player, root, renderer, animator);
                EditorUtility.SetDirty(controller); EditorSceneManager.MarkSceneDirty(scene);
                Selection.activeGameObject = player.gameObject;
                Undo.CollapseUndoOperations(undo);
                Debug.Log("Adam 變身系統已連接到既有 " + player.name + "。可重複執行，沒有新增玩家、進度管理器或 Canvas。\n"
                    + "請在 Stage 0 / 1 / 2 拖入自己的素材，再儲存 Scene。原 Scene 未自動覆寫；可 Undo。\n備份：" + backup, player);
            }
            catch { Undo.RevertAllDownToGroup(undo); throw; }
        }
        catch (Exception error) { Debug.LogError("Adam 變身初始化未完成：" + error.Message); }
    }

    [MenuItem(MenuPath, true)]
    private static bool CanInitialize() => !EditorApplication.isPlayingOrWillChangePlaymode
        && PrefabStageUtility.GetCurrentPrefabStage() == null;

    private static GameObject CreateChild(string name, Transform parent, int layer)
    {
        GameObject child = new GameObject(name); child.layer = layer;
        Undo.RegisterCreatedObjectUndo(child, "Create Adam artwork");
        Undo.SetTransformParent(child.transform, parent, "Parent Adam artwork");
        child.transform.localPosition = Vector3.zero; child.transform.localRotation = Quaternion.identity; child.transform.localScale = Vector3.one;
        return child;
    }

    private static string BackupScene(Scene scene)
    {
        string project = Path.GetDirectoryName(Application.dataPath);
        string original = Path.Combine(project, scene.path);
        Require(!string.IsNullOrEmpty(scene.path) && File.Exists(original), "請先將目前 Scene 儲存為 .unity，才能備份。未修改任何物件。");
        string folder = "Backups/AdamTransformationEditor-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff") + "-UTC";
        string absolute = Path.Combine(project, folder), filename = Path.GetFileName(scene.path);
        Directory.CreateDirectory(absolute + "/OnDisk"); Directory.CreateDirectory(absolute + "/InEditor");
        File.Copy(original, absolute + "/OnDisk/" + filename, false);
        if (File.Exists(original + ".meta")) File.Copy(original + ".meta", absolute + "/OnDisk/" + filename + ".meta", false);
        Require(EditorSceneManager.SaveScene(scene, folder + "/InEditor/" + filename, true), "編輯中的 Scene 備份失敗，已停止初始化。");
        File.WriteAllText(absolute + "/README.txt", "Before Adam transformation setup. OnDisk retains the saved file; InEditor retains unsaved Inspector edits. Original scene not automatically saved.\n");
        return absolute;
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}

[CustomEditor(typeof(AdamTransformationController))]
public sealed class AdamTransformationControllerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.HelpBox("Stage 0：0～1 項；Stage 1：2～3 項；Stage 2：4～5 項。Sprite、Controller、純美術 Prefab、VFX、SFX 均可替換或留空。只有 Sprite 時會停用美術 Animator，保留 Player 移動。\n沒有蛋白粉跳過功能；未來請以 GymProgressManager.SkipStation(id) 標記，Count Skipped As Completed 才能辨識來源。", MessageType.Info);
        AdamTransformationController controller = (AdamTransformationController)target;
        if (!Application.isPlaying) return;
        EditorGUILayout.LabelField("目前階段／待播數", controller.CurrentStage + " / " + controller.PendingCount);
        EditorGUILayout.LabelField("納入變身的已完成器材", controller.EligibleCompletedCount.ToString());
        EditorGUILayout.HelpBox("以下僅預覽外觀與演出，不修改正式器材進度或已播放階段。演出結束恢復目前階段。真正 2/5、4/5 可使用既有 GymProgressManager 的模擬完成按鈕。", MessageType.Info);
        using (new EditorGUI.DisabledScope(controller.IsPlaying))
        {
            if (GUILayout.Button("預覽 2/5 變身（不修改進度）")) Preview(controller, 1);
            if (GUILayout.Button("預覽 4/5 變身（不修改進度）")) Preview(controller, 2);
            if (GUILayout.Button("靜默重套目前外觀（不播放特效）")) controller.RestoreAppearanceSilently();
        }
    }
    private static void Preview(AdamTransformationController controller, int stage)
    {
        if (!controller.PreviewTransformation(stage))
            Debug.LogWarning("[AdamGrowth] 請開啟 Enable Editor Preview，回到 gym，並等待小遊戲、對話、反思、NPC 搭話與待播變身結束後再預覽。", controller);
    }
}
