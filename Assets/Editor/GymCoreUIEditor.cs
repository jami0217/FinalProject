using FinalProject.Gym.Core;
using TMPro;
using UnityEditor;
using UnityEngine;

// Edits the existing TMP text directly: no duplicate ending settings or runtime replacement strings.
[CustomEditor(typeof(GymCoreUI))]
public sealed class GymCoreUIEditor : Editor
{
    public override void OnInspectorGUI()
    {
        GymCoreUI ui = (GymCoreUI)target;
        EditorGUILayout.LabelField("結局文字（自行填寫）", EditorStyles.boldLabel);
        DrawText(FindText(ui, "Title"), "結局標題", 1, 2);
        DrawText(FindText(ui, "Message"), "結局內容", 4, 10);
        TMP_Text restart = ui.restartButton != null ? ui.restartButton.GetComponentInChildren<TMP_Text>(true) : null;
        if (restart == null) restart = FindText(ui, "RestartButton/Label");
        DrawText(restart, "重新開始按鈕文字", 1, 2);
        EditorGUILayout.HelpBox("直接修改既有 VictoryPanel 的文字；可按 Enter 換行，也能清空。請在停止 Play 時編輯並儲存 Scene，之後通關會顯示你填寫的內容。按鈕文字不影響原本重新開始功能。", MessageType.Info);
        if (Application.isPlaying)
            EditorGUILayout.HelpBox("目前為 Play 模式，修改只供預覽。請停止 Play 後重新填寫並儲存，才能保留設定。", MessageType.Warning);
        EditorGUILayout.Space();
        DrawDefaultInspector();
    }

    private static TMP_Text FindText(GymCoreUI ui, string path)
    {
        Transform child = ui.victoryPanel != null ? ui.victoryPanel.transform.Find(path) : null;
        return child != null ? child.GetComponent<TMP_Text>() : null;
    }

    private static void DrawText(TMP_Text text, string label, int minLines, int maxLines)
    {
        if (text == null)
        {
            EditorGUILayout.HelpBox(label + "：找不到既有文字物件。請檢查下方 Victory Panel／Restart Button 的引用；不會另建 UI。", MessageType.Warning);
            return;
        }
        var owner = new SerializedObject(text);
        owner.UpdateIfRequiredOrScript();
        SerializedProperty content = owner.FindProperty("m_text");
        EditorGUILayout.LabelField(label);
        EditorGUI.BeginChangeCheck();
        string next = EditorGUILayout.TextArea(content.stringValue,
            GUILayout.MinHeight(EditorGUIUtility.singleLineHeight * minLines),
            GUILayout.MaxHeight(EditorGUIUtility.singleLineHeight * maxLines));
        if (!EditorGUI.EndChangeCheck()) return;
        content.stringValue = next;
        owner.ApplyModifiedProperties(); // Retains Undo, Scene dirty tracking and Prefab instance overrides.
        text.havePropertiesChanged = true;
        text.SetAllDirty();
        EditorApplication.QueuePlayerLoopUpdate();
        SceneView.RepaintAll();
    }
}
