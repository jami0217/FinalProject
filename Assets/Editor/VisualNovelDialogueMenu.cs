using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FinalProject.Gym.Core;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class VisualNovelDialogueMenu
{
    private const string Menu = "Tools/Gym/Visual Novel/Create or Repair DialogueScene";
    private const string GymPath = "Assets/Scenes/gym.unity";
    [MenuItem(Menu)]
    public static void CreateOrRepair()
    {
        Scene original = SceneManager.GetActiveScene();
        Scene dialogue = default;
        bool opened = false;
        int group = -1;
        try
        {
            string backup = Backup();
            string path = VisualNovelDialogueCoordinator.DefaultScenePath;
            if (File.Exists(path)) AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            dialogue = SceneManager.GetSceneByPath(path);
            if (!dialogue.IsValid() || !dialogue.isLoaded)
            {
                dialogue = File.Exists(path) ? EditorSceneManager.OpenScene(path, OpenSceneMode.Additive)
                    : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                opened = true;
            }
            SceneManager.SetActiveScene(dialogue);
            List<VisualNovelDialogueView> views = dialogue.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<VisualNovelDialogueView>(true)).ToList();
            if (views.Count > 1) throw new InvalidOperationException("DialogueScene 有多份顯示元件，工具不會刪除它們；請先保留一份。");
            Undo.IncrementCurrentGroup(); group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Repair Visual Novel DialogueScene");
            VisualNovelDialogueView view;
            if (views.Count == 1) view = views[0];
            else
            {
                Canvas[] canvases = dialogue.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Canvas>(true)).ToArray();
                if (canvases.Length > 1) throw new InvalidOperationException("有多個 Canvas，請先指定唯一對話 Canvas；未另建重複 Canvas。");
                GameObject root = canvases.Length == 1 ? canvases[0].gameObject
                    : new GameObject("DialogueCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                if (canvases.Length == 0) Undo.RegisterCreatedObjectUndo(root, "Create DialogueCanvas");
                view = Undo.AddComponent<VisualNovelDialogueView>(root);
            }
            Undo.RegisterFullObjectHierarchyUndo(view.gameObject, "Repair DialogueScene UI");
            HashSet<GameObject> beforeObjects = new HashSet<GameObject>(view.GetComponentsInChildren<Transform>(true).Select(t => t.gameObject));
            HashSet<Component> beforeComponents = new HashSet<Component>(view.GetComponentsInChildren<Component>(true));
            if (!view.EnsureUI()) throw new InvalidOperationException("UI 引用不完整或指向其他 Scene；請查看 Console，未改寫 gym。");
            view.ShowEditorPreview();
            foreach (Transform child in view.GetComponentsInChildren<Transform>(true))
                if (!beforeObjects.Contains(child.gameObject) && (child.parent == null || beforeObjects.Contains(child.parent.gameObject)))
                    Undo.RegisterCreatedObjectUndo(child.gameObject, "Create missing dialogue UI");
            foreach (Component component in view.GetComponentsInChildren<Component>(true))
                if (!beforeComponents.Contains(component) && beforeObjects.Contains(component.gameObject))
                    Undo.RegisterCreatedObjectUndo(component, "Create missing dialogue component");
            EditorUtility.SetDirty(view);
            EditorSceneManager.MarkSceneDirty(dialogue);
            if (!EditorSceneManager.SaveScene(dialogue, path)) throw new IOException("DialogueScene 無法儲存；修改前備份在 " + backup);
            EnsureBuildScenes();
            Undo.FlushUndoRecordObjects(); Undo.CollapseUndoOperations(group);
            Selection.activeGameObject = view.gameObject;
            Debug.Log("DialogueScene 已建立／補接，僅儲存 DialogueScene；gym 與器材 Scene 未儲存或重建。\n"
                + "已將 gym 與 DialogueScene 加入目前使用的 Build Scenes，保留其餘清單順序。\n備份：" + backup, view);
        }
        catch (Exception error)
        {
            if (group >= 0) { Undo.FlushUndoRecordObjects(); Undo.RevertAllDownToGroup(group); }
            Debug.LogError("DialogueScene 設定未完成：" + error.Message + "。原 gym 未覆寫；請查看備份與 Scene 狀態。");
        }
        finally
        {
            if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            if (opened && dialogue.IsValid() && dialogue.isLoaded) EditorSceneManager.CloseScene(dialogue, true);
            if (opened) Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(VisualNovelDialogueCoordinator.DefaultScenePath);
        }
    }
    [MenuItem(Menu, true)]
    private static bool CanCreate() => !EditorApplication.isPlayingOrWillChangePlaymode && PrefabStageUtility.GetCurrentPrefabStage() == null;

    private static void EnsureBuildScenes()
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.Select(scene => new EditorBuildSettingsScene(scene.path, scene.enabled)).ToList();
        foreach (string path in new[] { GymPath, VisualNovelDialogueCoordinator.DefaultScenePath })
        {
            EditorBuildSettingsScene existing = scenes.Find(scene => scene.path == path);
            if (existing == null) scenes.Add(new EditorBuildSettingsScene(path, true)); else existing.enabled = true;
        }
        BuildProfile profile = BuildProfile.GetActiveBuildProfile();
        if (profile != null && profile.overrideGlobalScenes)
        {
            Undo.RecordObject(profile, "Add DialogueScene to active Build Profile"); profile.scenes = scenes.ToArray();
            EditorUtility.SetDirty(profile); AssetDatabase.SaveAssetIfDirty(profile);
        }
        else EditorBuildSettings.globalScenes = scenes.ToArray();
    }
    private static string Backup()
    {
        string root = "Backups/DialogueSceneSetup-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff") + "-UTC";
        Directory.CreateDirectory(root);
        List<string> files = new List<string> { GymPath, VisualNovelDialogueCoordinator.DefaultScenePath, "ProjectSettings/EditorBuildSettings.asset" };
        BuildProfile profile = BuildProfile.GetActiveBuildProfile();
        if (profile != null) files.Add(AssetDatabase.GetAssetPath(profile));
        foreach (string path in files)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) continue;
            string copy = Path.Combine(root, path); Directory.CreateDirectory(Path.GetDirectoryName(copy)); File.Copy(path, copy, false);
            if (File.Exists(path + ".meta")) File.Copy(path + ".meta", copy + ".meta", false);
            Scene loaded = SceneManager.GetSceneByPath(path);
            if (path.EndsWith(".unity") && loaded.IsValid() && loaded.isLoaded)
                if (!EditorSceneManager.SaveScene(loaded, Path.Combine(root, "InEditor-" + Path.GetFileName(path)), true))
                    throw new IOException("編輯中的 Scene 備份失敗，停止設定。");
        }
        return Path.GetFullPath(root);
    }
}
