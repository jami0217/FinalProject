using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FinalProject.Gym.Core;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// This tool only edits the selected scene's existing core UI. It never creates a
// Canvas, core, dialogue controller, EventSystem, player, NPC, or equipment.
public static class NPCOverheadUISetup
{
    public const string MenuPath = "Tools/Gym/Initialize NPC Overhead UI (Reuse Existing)";
    private const string UndoName = "Initialize NPC Overhead UI";

    [MenuItem(MenuPath)]
    public static void InitializeSelectedScene()
    {
        try
        {
            Scene scene = Selection.activeGameObject != null ? Selection.activeGameObject.scene : SceneManager.GetActiveScene();
            Plan plan = Inspect(scene);
            string backup = BackupScene(scene);
            ApplyWithUndo(plan);
            Selection.activeGameObject = plan.ui.gameObject;
            Debug.Log("NPC 頭頂 UI 已連接；可重複執行。沿用 " + PathOf(plan.ui.transform)
                + "，沒有建立 Canvas 或對話管理器。原 Scene 尚未自動儲存，可用 Undo 還原。\n"
                + "修改前備份（磁碟版與編輯中版本）：" + backup, plan.ui);
        }
        catch (Exception error) { Debug.LogError("NPC 頭頂 UI 初始化未完成：" + error.Message); }
    }

    [MenuItem(MenuPath, true)]
    private static bool CanInitialize() => !EditorApplication.isPlayingOrWillChangePlaymode
        && PrefabStageUtility.GetCurrentPrefabStage() == null;

    internal sealed class Plan
    {
        public Scene scene;
        public GymGameBridge core;
        public GymCoreUI ui;
        public NPCOverheadDialogueView view;
        public Camera camera;
        public RectTransform speech, title, message, controls, controlsLabel, close, closeLabel;
        public RectTransform choice, choiceText, talk, talkLabel, ignore, ignoreLabel, background, marker, notice;
        public string talkKey, ignoreKey;
    }

    // Preflight has no mutations: invalid ownership, duplicate names or conflicting
    // references must be resolved before a backup or any object creation begins.
    internal static Plan Inspect(Scene scene)
    {
        Require(CanInitialize(), "請停止 Play，並離開 Prefab Mode 後再執行。");
        Require(scene.IsValid() && scene.isLoaded, "請選取已開啟 Scene 的 GymAnxietyCore 或 GymCoreCanvas。");
        GymGameBridge[] cores = Components<GymGameBridge>(scene);
        Require(cores.Length == 1, "目前 Scene 需要恰好一個 GymGameBridge；找到 " + cores.Length + " 個，未建立新核心。");
        GymGameBridge core = cores[0];
        Require(core.TryFindExistingUI(out GymCoreUI ui, out string error), error);
        Require(ui.GetComponents<GymCoreUI>().Length == 1, "此 Canvas 有重複 GymCoreUI，請先移除重複元件。");
        Require(!PrefabUtility.IsPartOfPrefabInstance(ui.gameObject), "目前 UI 是 Prefab instance。請先在 Prefab 副本處理，工具不會自動 Unpack 或改寫 Prefab。");
        NPCDialogueController[] controllers = core.GetComponents<NPCDialogueController>();
        Require(controllers.Length == 1, "現有 GymAnxietyCore 需要一個 NPCDialogueController；工具不會另建對話管理器。");
        NPCOverheadDialogueView[] views = ui.GetComponents<NPCOverheadDialogueView>();
        Require(views.Length <= 1, "此 Canvas 有重複 NPCOverheadDialogueView，請先保留一份。");
        NPCOverheadDialogueView view = ui.overheadDialogue != null ? ui.overheadDialogue : views.FirstOrDefault();
        Require(view == null || view.gameObject == ui.gameObject, "Overhead Dialogue 必須指向同一個 GymCoreCanvas 的元件。");
        Plan p = new Plan { scene = scene, core = core, ui = ui, view = view };
        RectTransform canvas = (RectTransform)ui.transform;
        p.speech = Resolve(Agree(ui.dialoguePanel, Reference(view, "speechPanel"), "Dialogue Panel / Speech Panel"), canvas, "FriendlyDialogue");
        p.controls = Resolve(Reference(view, "fixedControls"), canvas, "NPCDialogueControls");
        p.choice = Resolve(ui.choicePanel, canvas, "VeteranChoice");
        p.title = Resolve(Reference(view, "speakerName"), p.speech, "Title") ?? Resolve(null, p.speech, "SpeakerName");
        p.message = Resolve(Agree(ui.friendlyText, Reference(view, "message"), "Friendly Text / Message"), p.speech, "FriendlyText");
        p.controlsLabel = Resolve(null, p.controls, "SpeakerAndPage");
        // ContinueButton is under FriendlyDialogue before setup and under controls afterwards.
        RectTransform closeInSpeech = Child(p.speech, "ContinueButton"), closeInControls = Child(p.controls, "ContinueButton");
        Require(closeInSpeech == null || closeInControls == null || closeInSpeech == closeInControls,
            "找到兩個 ContinueButton，請明確保留既有對話按鈕，工具不會刪除其中之一。");
        p.close = ui.dialogueCloseButton != null ? RectOf(ui.dialogueCloseButton) : closeInControls ?? closeInSpeech;
        p.choiceText = Resolve(ui.choiceText, p.choice, "ChoiceText");
        p.talk = Resolve(ui.talkButton, p.choice, "TalkButton");
        p.ignore = Resolve(ui.ignoreButton, p.choice, "IgnoreButton");
        p.closeLabel = ButtonLabel(p.close); p.talkLabel = ButtonLabel(p.talk); p.ignoreLabel = ButtonLabel(p.ignore);
        p.background = Child(p.speech, "RoundedSpeechBackground");
        p.marker = Child(canvas, "NPCSpeakerMarker"); p.notice = Child(p.marker, "Notice");

        foreach (RectTransform panel in new[] { p.speech, p.controls, p.choice, p.marker })
            Under(panel, canvas, "UI 面板");
        Under(p.title, p.speech, "NPC 姓名"); Under(p.message, p.speech, "NPC 訊息");
        Under(p.choiceText, p.choice, "ChoiceText"); Under(p.talk, p.choice, "TalkButton"); Under(p.ignore, p.choice, "IgnoreButton");
        Under(p.controlsLabel, p.controls, "SpeakerAndPage");
        Under(p.background, p.speech, "RoundedSpeechBackground"); Under(p.notice, p.marker, "Notice");
        if (p.close != null)
        {
            Require((p.speech != null && p.close.IsChildOf(p.speech)) || (p.controls != null && p.close.IsChildOf(p.controls)),
                "ContinueButton 必須在 FriendlyDialogue 或 NPCDialogueControls 下，未移動其他 UI 的按鈕。");
            Require(!PrefabUtility.IsPartOfPrefabInstance(p.close.gameObject), "ContinueButton 是 Prefab instance，工具不會強制移動或 Unpack。");
        }
        RectTransform[] roles = { p.speech, p.controls, p.choice, p.title, p.message, p.close, p.choiceText,
            p.talk, p.ignore, p.closeLabel, p.talkLabel, p.ignoreLabel, p.background, p.marker, p.notice, p.controlsLabel };
        Require(roles.Where(x => x != null).Distinct().Count() == roles.Count(x => x != null), "不同對話欄位指向同一物件；請先修正引用，避免覆寫文字或隱藏整個 Canvas。");
        foreach (RectTransform role in roles.Where(x => x != null))
        {
            Require(!PrefabUtility.IsPartOfPrefabInstance(role.gameObject), "對話 UI 內含 Prefab instance，工具不會自動 Unpack 或移動 Prefab。");
            Require(role.gameObject != ui.progressPanel && role.gameObject != ui.victoryPanel
                && role.gameObject != ui.interactionPanel && role.gameObject != ui.equipmentPanel
                && (ui.thoughtUI == null || !role.IsChildOf(ui.thoughtUI.transform)),
                "對話引用指向其他 HUD／小遊戲 UI；工具不會覆蓋那些物件。");
        }
        Require(p.speech == null || p.controls == null || (!p.speech.IsChildOf(p.controls) && !p.controls.IsChildOf(p.speech)),
            "FriendlyDialogue 與 NPCDialogueControls 應各自位於 Canvas 下，不能互相包含。");
        foreach (RectTransform label in new[] { p.title, p.message, p.choiceText, p.closeLabel, p.talkLabel, p.ignoreLabel, p.controlsLabel, p.notice })
            Require(label == null || label.GetComponent<Text>() == null, "既有文字使用 Legacy Text，請先轉成 TMP；工具不會疊加兩份文字。");
        p.camera = Reference(view, "gameplayCamera") as Camera;
        if (p.camera == null)
        {
            Camera[] main = Components<Camera>(scene).Where(x => x.CompareTag("MainCamera")).ToArray();
            if (main.Length == 1) p.camera = main[0];
        }
        SerializedObject keys = new SerializedObject(controllers[0]);
        p.talkKey = ((Key)keys.FindProperty("talkKey").intValue).ToString();
        p.ignoreKey = ((Key)keys.FindProperty("ignoreKey").intValue).ToString();
        return p;
    }

    private static string BackupScene(Scene scene)
    {
        string project = Path.GetDirectoryName(Application.dataPath);
        string source = Path.Combine(project, scene.path);
        Require(!string.IsNullOrEmpty(scene.path) && File.Exists(source), "請先將目前 Scene 儲存為 .unity 檔；工具不會覆寫未命名場景。");
        string folder = "Backups/NPCOverheadUI-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff") + "-UTC";
        string absolute = Path.Combine(project, folder);
        string filename = Path.GetFileName(scene.path);
        Directory.CreateDirectory(absolute + "/OnDisk"); Directory.CreateDirectory(absolute + "/InEditor");
        File.Copy(source, absolute + "/OnDisk/" + filename, false);
        if (File.Exists(source + ".meta")) File.Copy(source + ".meta", absolute + "/OnDisk/" + filename + ".meta", false);
        // saveAsCopy preserves unsaved Inspector edits (including the assigned camera),
        // the original scene path, and its dirty flag. Never call SaveScene(scene) here.
        Require(EditorSceneManager.SaveScene(scene, folder + "/InEditor/" + filename, true),
            "無法備份編輯中的 Scene，已停止初始化；原 Scene 未覆寫。");
        File.WriteAllText(absolute + "/README.txt", "Before NPC UI setup.\nOnDisk: original file.\nInEditor: loaded scene including unsaved edits.\nOriginal scene was not automatically saved.\n");
        return absolute;
    }

    internal static void ApplyWithUndo(Plan p)
    {
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        try
        {
            Transform canvas = p.ui.transform;
            if (p.view == null) p.view = Undo.AddComponent<NPCOverheadDialogueView>(p.ui.gameObject);
            p.speech = EnsureRect(p.speech, "FriendlyDialogue", canvas, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            p.title = EnsureRect(p.title, "Title", p.speech, new Vector2(0f, 0.7f), Vector2.one);
            p.message = EnsureRect(p.message, "FriendlyText", p.speech, Vector2.zero, new Vector2(1f, 0.7f));
            TMP_Text title = EnsureText(p.title, string.Empty, 20f, p.ui);
            TMP_Text message = EnsureText(p.message, string.Empty, 22f, p.ui);
            p.background = EnsureRect(p.background, "RoundedSpeechBackground", p.speech, Vector2.zero, Vector2.one);
            NPCSpeechBubbleGraphic background = EnsureComponent<NPCSpeechBubbleGraphic>(p.background);
            Undo.RecordObject(background, UndoName);
            background.color = new Color32(248, 242, 218, 252); background.raycastTarget = false;
            Undo.RecordObject(p.background, UndoName); p.background.SetAsFirstSibling();
            Image oldBackground = p.speech.GetComponent<Image>();
            if (oldBackground != null) { Undo.RecordObject(oldBackground, UndoName); oldBackground.color = Color.clear; oldBackground.raycastTarget = false; }
            LayoutSpeech(p, title, message);

            p.controls = EnsurePanel(p.controls, "NPCDialogueControls", canvas, new Vector2(0.32f, 0.025f), new Vector2(0.68f, 0.13f));
            p.controlsLabel = EnsureRect(p.controlsLabel, "SpeakerAndPage", p.controls, new Vector2(0.02f, 0.73f), new Vector2(0.98f, 0.99f));
            EnsureText(p.controlsLabel, "友善對話", 16f, p.ui);
            p.close = EnsureRect(p.close, "ContinueButton", p.controls, new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.71f));
            if (p.close.parent != p.controls) Undo.SetTransformParent(p.close, p.controls, UndoName);
            Layout(p.close, new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.71f));
            Button close = EnsureButton(p.close, ref p.closeLabel, "繼續訓練 [" + p.talkKey + "]", p.ui);

            p.choice = EnsurePanel(p.choice, "VeteranChoice", canvas, new Vector2(0.72f, 0.38f), new Vector2(0.985f, 0.66f));
            p.choiceText = EnsureRect(p.choiceText, "ChoiceText", p.choice, new Vector2(0.04f, 0.39f), new Vector2(0.96f, 0.96f));
            TMP_Text choice = EnsureText(p.choiceText, string.Empty, 23f, p.ui);
            p.talk = EnsureRect(p.talk, "TalkButton", p.choice, new Vector2(0.05f, 0.08f), new Vector2(0.47f, 0.31f));
            p.ignore = EnsureRect(p.ignore, "IgnoreButton", p.choice, new Vector2(0.53f, 0.08f), new Vector2(0.95f, 0.31f));
            Button talk = EnsureButton(p.talk, ref p.talkLabel, "回應 [" + p.talkKey + "]", p.ui);
            Button ignore = EnsureButton(p.ignore, ref p.ignoreLabel, "婉拒 [" + p.ignoreKey + "]", p.ui);

            p.marker = EnsureRect(p.marker, "NPCSpeakerMarker", canvas, ((RectTransform)canvas).pivot, ((RectTransform)canvas).pivot);
            Undo.RecordObject(p.marker, UndoName); p.marker.sizeDelta = new Vector2(24f, 32f); p.marker.localRotation = Quaternion.identity;
            Image oldMarker = p.marker.GetComponent<Image>();
            if (oldMarker != null) { Undo.RecordObject(oldMarker, UndoName); oldMarker.enabled = false; }
            p.notice = EnsureRect(p.notice, "Notice", p.marker, Vector2.zero, Vector2.one);
            TMP_Text notice = EnsureText(p.notice, "!", 32f, p.ui);
            Undo.RecordObject(notice, UndoName); notice.text = "!"; notice.enableAutoSizing = false;
            notice.fontStyle = FontStyles.Bold; notice.margin = Vector4.zero; notice.color = new Color32(255, 195, 55, 255);

            Link(p.core, "ui", p.ui);
            Link(p.ui, "overheadDialogue", p.view); Link(p.ui, "dialoguePanel", p.speech.gameObject);
            Link(p.ui, "friendlyText", message); Link(p.ui, "dialogueCloseButton", close);
            Link(p.ui, "choicePanel", p.choice.gameObject); Link(p.ui, "choiceText", choice);
            Link(p.ui, "talkButton", talk); Link(p.ui, "ignoreButton", ignore);
            Link(p.view, "speechPanel", p.speech); Link(p.view, "speakerName", title);
            Link(p.view, "message", message); Link(p.view, "fixedControls", p.controls);
            if (p.camera != null) Link(p.view, "gameplayCamera", p.camera);
            foreach (RectTransform panel in new[] { p.speech, p.controls, p.marker, p.choice })
            { Undo.RecordObject(panel.gameObject, UndoName); panel.gameObject.SetActive(false); }
            Undo.FlushUndoRecordObjects();
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(p.scene);
        }
        catch
        {
            Undo.FlushUndoRecordObjects();
            Undo.RevertAllDownToGroup(group);
            throw;
        }
    }

    private static void LayoutSpeech(Plan p, TMP_Text title, TMP_Text message)
    {
        Undo.RecordObject(p.speech, UndoName);
        p.speech.anchorMin = p.speech.anchorMax = ((RectTransform)p.ui.transform).pivot;
        float width = new SerializedObject(p.view).FindProperty("maximumWidth").floatValue;
        p.speech.pivot = Vector2.zero; p.speech.sizeDelta = new Vector2(width, 172f);
        p.speech.localScale = Vector3.one; p.speech.localRotation = Quaternion.identity;
        Layout(p.title, new Vector2(0f, 1f), Vector2.one);
        p.title.offsetMin = new Vector2(16f, -40f); p.title.offsetMax = new Vector2(-16f, -12f);
        Layout(p.message, Vector2.zero, Vector2.one);
        p.message.offsetMin = new Vector2(16f, 18f); p.message.offsetMax = new Vector2(-16f, -48f);
        Undo.RecordObjects(new Object[] { title, message }, UndoName);
        title.alignment = TextAlignmentOptions.MidlineLeft; title.fontStyle = FontStyles.Bold;
        title.color = new Color32(99, 66, 17, 255); title.textWrappingMode = TextWrappingModes.NoWrap;
        title.overflowMode = TextOverflowModes.Ellipsis; title.margin = Vector4.zero;
        message.alignment = TextAlignmentOptions.TopLeft; message.enableAutoSizing = false;
        message.fontSize = new SerializedObject(p.view).FindProperty("bodyFontSize").floatValue;
        message.textWrappingMode = TextWrappingModes.Normal; message.overflowMode = TextOverflowModes.Page;
        message.color = new Color32(37, 40, 45, 255); message.margin = Vector4.zero;
    }

    private static RectTransform EnsureRect(RectTransform existing, string name, Transform parent, Vector2 min, Vector2 max)
    {
        if (existing != null) return existing;
        GameObject created = new GameObject(name, typeof(RectTransform));
        SceneManager.MoveGameObjectToScene(created, parent.gameObject.scene);
        created.layer = parent.gameObject.layer;
        created.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(created, UndoName);
        RectTransform rect = (RectTransform)created.transform;
        Layout(rect, min, max);
        return rect;
    }
    private static RectTransform EnsurePanel(RectTransform existing, string name, Transform parent, Vector2 min, Vector2 max)
    {
        bool created = existing == null;
        RectTransform rect = EnsureRect(existing, name, parent, min, max);
        if (created)
        {
            Image image = EnsureComponent<Image>(rect);
            image.color = new Color32(19, 36, 51, 245); image.raycastTarget = false;
        }
        return rect;
    }
    private static TMP_Text EnsureText(RectTransform rect, string initialText, float size, GymCoreUI ui)
    {
        TMP_Text text = rect.GetComponent<TMP_Text>();
        if (text == null)
        {
            text = Undo.AddComponent<TextMeshProUGUI>(rect.gameObject);
            text.font = ChineseFontProvider.Resolve(ui.chineseFont);
            text.text = initialText; text.fontSize = size; text.fontSizeMin = 14f; text.fontSizeMax = size;
            text.enableAutoSizing = true; text.textWrappingMode = TextWrappingModes.Normal;
            text.alignment = TextAlignmentOptions.Center;
        }
        Undo.RecordObject(text, UndoName); text.raycastTarget = false;
        return text;
    }
    private static Button EnsureButton(RectTransform rect, ref RectTransform label, string words, GymCoreUI ui)
    {
        Button button = rect.GetComponent<Button>();
        if (button == null)
        {
            Image image = EnsureComponent<Image>(rect);
            Undo.RecordObject(image, UndoName); image.color = new Color32(39, 100, 110, 255); image.raycastTarget = true;
            button = Undo.AddComponent<Button>(rect.gameObject); button.targetGraphic = image;
            Navigation navigation = button.navigation; navigation.mode = Navigation.Mode.None; button.navigation = navigation;
        }
        label = EnsureRect(label, "Label", rect, Vector2.zero, Vector2.one);
        TMP_Text text = EnsureText(label, words, 23f, ui);
        Undo.RecordObject(text, UndoName); text.text = words;
        // OnClick and keyboard handlers are still owned by NPCDialogueController.Bind in Play.
        return button;
    }
    private static T EnsureComponent<T>(RectTransform rect) where T : Component
    { T component = rect.GetComponent<T>(); return component != null ? component : Undo.AddComponent<T>(rect.gameObject); }
    private static void Layout(RectTransform rect, Vector2 min, Vector2 max)
    {
        Undo.RecordObject(rect, UndoName);
        rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one; rect.localRotation = Quaternion.identity;
    }
    private static void Link(Object target, string field, Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(field);
        Require(property != null, "找不到序列化欄位：" + target.GetType().Name + "." + field);
        if (property.objectReferenceValue == value) return;
        property.objectReferenceValue = value;
        serialized.ApplyModifiedProperties();
    }
    private static Object Reference(Object target, string field)
        => target != null ? new SerializedObject(target).FindProperty(field).objectReferenceValue : null;
    private static Object Agree(Object primary, Object secondary, string label)
    {
        Require(primary == null || secondary == null || RectOf(primary) == RectOf(secondary), label + " 指向不同物件，未覆蓋既有引用。");
        return primary != null ? primary : secondary;
    }
    private static RectTransform Resolve(Object reference, Transform parent, string name)
        => reference != null ? RectOf(reference) : Child(parent, name);
    private static RectTransform RectOf(Object value)
    {
        GameObject obj = value as GameObject;
        if (value is Component component) obj = component.gameObject;
        RectTransform rect = obj != null ? obj.transform as RectTransform : null;
        Require(rect != null, "引用必須是 UI RectTransform：" + value);
        return rect;
    }
    private static RectTransform Child(Transform parent, string name)
    {
        if (parent == null) return null;
        Transform found = null;
        foreach (Transform child in parent)
            if (child.name == name)
            {
                Require(found == null, "找到重複的 " + PathOf(parent) + "/" + name + "，未建立或刪除任何物件。");
                found = child;
            }
        return found != null ? RectOf(found) : null;
    }
    private static RectTransform ButtonLabel(RectTransform button)
    {
        if (button == null) return null;
        RectTransform named = Child(button, "Label");
        if (named != null) return named;
        TMP_Text[] texts = button.GetComponentsInChildren<TMP_Text>(true);
        Require(texts.Length <= 1, "按鈕下有多個文字，請將要使用的文字命名為 Label：" + PathOf(button));
        return texts.Length == 1 ? RectOf(texts[0]) : null;
    }
    private static void Under(RectTransform child, Transform parent, string label)
    { Require(child == null || (parent != null && child != parent && child.IsChildOf(parent)), label + " 不在預期 UI 範圍內，未移動其他物件。"); }
    private static T[] Components<T>(Scene scene) where T : Component
        => scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private static string PathOf(Transform target) => target.parent != null ? PathOf(target.parent) + "/" + target.name : target.name;
}

[CustomEditor(typeof(NPCOverheadDialogueView))]
public sealed class NPCOverheadDialogueViewEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        NPCOverheadDialogueView view = (NPCOverheadDialogueView)target;
        EditorGUILayout.Space();
        if (Application.isPlaying)
        {
            EditorGUILayout.LabelField("已接線 IsBound", view.IsBound.ToString());
            EditorGUILayout.LabelField("可顯示 IsReady", view.IsReady.ToString());
        }
        else EditorGUILayout.HelpBox("這些引用可在 Play 時由 GymCoreUI 自動接線。若要在 Edit Mode 保存引用，使用下方工具；它會先備份目前 Scene，沿用現有 UI。", MessageType.Info);
        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null))
            if (GUILayout.Button("備份並連接既有 NPC 頭頂 UI"))
            {
                Selection.activeGameObject = view.gameObject;
                NPCOverheadUISetup.InitializeSelectedScene();
            }
    }
}
