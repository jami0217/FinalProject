using System;
using System.Linq;
using FinalProject.Gym.Core;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Native Editor checks run only in disposable additive scenes. No authored scene
// is loaded, initialized, saved, or modified by this menu.
public static class NPCOverheadUISetupChecks
{
    private static int checks;
    private static Scene previous;
    private static Scene fixture;

    [MenuItem("Tools/Gym/Validate NPC UI Setup (Temporary Scenes)")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            throw new InvalidOperationException("請先停止 Play 並離開 Prefab Mode。");
        previous = SceneManager.GetActiveScene();
        checks = 0;
        try
        {
            ReuseAndRepeat();
            MissingElements();
            UndoAndRedo();
            InactiveSiblingCanvas();
            RejectAmbiguousUI();
            RejectConflictingMessages();
            MissingCanvasDoesNotCreateOne();
            InvitationBeforeConversation();
            Debug.Log("PASS: " + checks + " NPC UI Editor checks. Authored scenes were not changed.");
        }
        finally
        {
            CloseFixture();
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
        }
    }

    // Optional command-line entry: -executeMethod NPCOverheadUISetupChecks.RunBatch
    public static void RunBatch()
    {
        try { Run(); EditorApplication.Exit(0); }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }

    private static GymGameBridge NewFixture()
    {
        CloseFixture();
        fixture = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(fixture);
        GymGameBridge core = GymCoreFactory.CreateSystem().GetComponent<GymGameBridge>();
        GameObject camera = new GameObject("Main Camera", typeof(Camera));
        camera.tag = "MainCamera";
        return core;
    }
    private static void CloseFixture()
    {
        if (fixture.IsValid() && fixture.isLoaded) EditorSceneManager.CloseScene(fixture, true);
    }

    private static void ReuseAndRepeat()
    {
        GymGameBridge core = NewFixture();
        GymCoreUI ui = core.GetComponentInChildren<GymCoreUI>(true);
        Object panel = ui.dialoguePanel, title = ui.dialoguePanel.transform.Find("Title").GetComponent<TMP_Text>();
        Object message = ui.friendlyText, talk = ui.talkButton, ignore = ui.ignoreButton, close = ui.dialogueCloseButton;
        int canvases = Count<Canvas>();
        NPCOverheadUISetup.Plan first = NPCOverheadUISetup.Inspect(fixture);
        NPCOverheadUISetup.ApplyWithUndo(first);
        Check(core.UI == ui && ui.overheadDialogue == first.view, "Core and view link to the original Canvas.");
        Check(ui.dialoguePanel == panel && ui.friendlyText == message, "Original panel and message are reused.");
        Check(ui.talkButton == talk && ui.ignoreButton == ignore && ui.dialogueCloseButton == close, "All three original buttons are reused.");
        Check(Read(first.view, "speakerName") == title, "Original Title becomes the NPC name.");
        Check(Count<Canvas>() == canvases && Count<NPCDialogueController>() == 1, "No Canvas or manager was added.");
        Check(first.close.parent == first.controls, "Original ContinueButton moves to the fixed controls.");
        int objects = ObjectCount();
        NPCOverheadUISetup.Plan second = NPCOverheadUISetup.Inspect(fixture);
        NPCOverheadUISetup.ApplyWithUndo(second);
        Check(ObjectCount() == objects && second.view == first.view, "Repeated setup creates no objects or duplicate view.");
        Check(second.controls == first.controls && second.title == first.title && second.close == first.close, "Second setup keeps stable object references.");
        Check(ui.talkButton.onClick.GetPersistentEventCount() == 0 && ui.dialogueCloseButton.onClick.GetPersistentEventCount() == 0,
            "Setup does not add persistent button handlers.");
        Check(second.view.Bind(ui) && second.view.IsReady, "Runtime Bind accepts the Editor-wired references.");
        Check(second.view.Bind(ui) && ObjectCount() == objects, "Repeated runtime Bind reuses the same UI objects.");
    }
    private static void MissingElements()
    {
        NewFixture();
        NPCOverheadUISetup.Plan p = NPCOverheadUISetup.Inspect(fixture);
        NPCOverheadUISetup.ApplyWithUndo(p);
        Object.DestroyImmediate(p.title.gameObject);
        Object.DestroyImmediate(p.message.gameObject);
        Object.DestroyImmediate(p.talk.gameObject);
        Object.DestroyImmediate(p.controls.gameObject);
        Object.DestroyImmediate(p.marker.gameObject);
        int canvases = Count<Canvas>();
        p = NPCOverheadUISetup.Inspect(fixture);
        NPCOverheadUISetup.ApplyWithUndo(p);
        Check(p.title.GetComponent<TMP_Text>() != null && p.message.GetComponent<TMP_Text>() != null, "Missing name and message are rebuilt in the original panel.");
        Check(p.ui.talkButton != null && p.ui.dialogueCloseButton != null && p.notice.GetComponent<TMP_Text>() != null, "Missing buttons, controls and notice are repaired.");
        Check(Count<Canvas>() == canvases && Count<NPCDialogueController>() == 1, "Repair also preserves Canvas and manager counts.");
        int objects = ObjectCount();
        NPCOverheadUISetup.ApplyWithUndo(NPCOverheadUISetup.Inspect(fixture));
        Check(ObjectCount() == objects, "Partial repair remains repeatable.");
    }
    private static void UndoAndRedo()
    {
        NewFixture();
        NPCOverheadUISetup.Plan p = NPCOverheadUISetup.Inspect(fixture);
        GymCoreUI ui = p.ui;
        Transform originalParent = ui.dialogueCloseButton.transform.parent;
        int count = ObjectCount();
        NPCOverheadUISetup.ApplyWithUndo(p);
        Undo.PerformUndo();
        Check(ui.overheadDialogue == null && ui.dialogueCloseButton.transform.parent == originalParent, "One Undo restores the original view reference and button parent.");
        Check(ObjectCount() == count, "Undo removes all setup-created objects.");
        Undo.PerformRedo();
        Check(ui.overheadDialogue != null && ui.dialogueCloseButton.transform.parent.name == "NPCDialogueControls", "Redo restores setup and parenting.");
    }
    private static void InactiveSiblingCanvas()
    {
        GymGameBridge core = NewFixture();
        GymCoreUI ui = core.GetComponentInChildren<GymCoreUI>(true);
        ui.transform.SetParent(null, false);
        ui.gameObject.SetActive(false);
        Check(core.TryFindExistingUI(out GymCoreUI found, out _) && found == ui, "Runtime lookup reuses an inactive sibling Canvas.");
        NPCOverheadUISetup.Plan p = NPCOverheadUISetup.Inspect(fixture);
        Camera assigned = new GameObject("Custom Gameplay Camera", typeof(Camera)).GetComponent<Camera>();
        p.view = ui.gameObject.AddComponent<NPCOverheadDialogueView>();
        Write(p.view, "gameplayCamera", assigned);
        NPCOverheadUISetup.ApplyWithUndo(NPCOverheadUISetup.Inspect(fixture));
        Check(Read(ui.overheadDialogue, "gameplayCamera") == assigned && core.UI == ui, "Assigned camera and inactive UI are preserved and linked.");
        Check(ui.overheadDialogue.Bind(ui) && ui.overheadDialogue.IsBound && !ui.overheadDialogue.IsReady,
            "Configured but inactive UI is bound; activation readiness is a separate state.");
    }
    private static void RejectAmbiguousUI()
    {
        GymGameBridge core = NewFixture();
        core.GetComponentInChildren<GymCoreUI>(true).transform.SetParent(null, false);
        GymCoreFactory.CreateUI(null);
        int count = ObjectCount();
        bool rejected = false;
        try { NPCOverheadUISetup.Inspect(fixture); } catch (InvalidOperationException) { rejected = true; }
        Check(rejected && ObjectCount() == count, "Ambiguous existing UI is rejected before any mutation.");
        Check(!core.TryFindExistingUI(out _, out _), "Runtime lookup also rejects ambiguity instead of creating a Canvas.");
    }
    private static void RejectConflictingMessages()
    {
        NewFixture();
        NPCOverheadUISetup.Plan p = NPCOverheadUISetup.Inspect(fixture);
        NPCOverheadUISetup.ApplyWithUndo(p);
        Write(p.view, "message", p.title.GetComponent<TMP_Text>());
        int count = ObjectCount();
        bool rejected = false;
        try { NPCOverheadUISetup.Inspect(fixture); } catch (InvalidOperationException) { rejected = true; }
        Check(rejected && ObjectCount() == count, "Conflicting saved references are not silently overwritten.");
    }

    private static void MissingCanvasDoesNotCreateOne()
    {
        GymGameBridge core = NewFixture();
        Object.DestroyImmediate(core.GetComponentInChildren<GymCoreUI>(true).gameObject);
        Check(!core.TryFindExistingUI(out _, out _) && Count<Canvas>() == 0, "Missing UI never causes runtime discovery to create another Canvas.");
        bool rejected = false;
        try { NPCOverheadUISetup.Inspect(fixture); } catch (InvalidOperationException) { rejected = true; }
        Check(rejected && Count<Canvas>() == 0, "Editor setup requests an existing Canvas instead of building a duplicate system.");
    }

    private static void InvitationBeforeConversation()
    {
        NewFixture();
        NPCOverheadUISetup.Plan p = NPCOverheadUISetup.Inspect(fixture);
        NPCOverheadUISetup.ApplyWithUndo(p);
        Check(p.view.Bind(p.ui), "Invitation fixture binds the existing dialogue UI.");
        GymVeteranNPC npc = new GameObject("Inviting NPC").AddComponent<GymVeteranNPC>();
        p.view.SetCandidate(npc);
        Check(!p.ui.dialoguePanel.activeSelf && !p.controls.gameObject.activeSelf && p.view.Speaker == null,
            "An invitation shows no speech bubble or conversation controls before acceptance.");
        Check(p.ui.friendlyText.text == string.Empty, "No dialogue text is exposed while the player chooses.");
        p.view.SetCandidate(null);
        Check(!p.ui.dialoguePanel.activeSelf && p.view.Speaker == null, "Declining an invitation never opens dialogue.");
        p.view.SetCandidate(npc);
        Check(p.view.ShowConversation(npc, "不用急，慢慢來就好。", "E"), "Accepting can open the conversation.");
        Check(p.ui.dialoguePanel.activeSelf && p.controls.gameObject.activeSelf && p.view.Speaker == npc,
            "Dialogue and controls become visible only after acceptance.");
        p.view.HideConversation();
        p.view.SetCandidate(npc);
        Check(!p.ui.dialoguePanel.activeSelf && p.ui.friendlyText.text == string.Empty,
            "A later invitation cannot leak the previous conversation.");
    }

    private static Object Read(Object target, string field) => new SerializedObject(target).FindProperty(field).objectReferenceValue;
    private static void Write(Object target, string field, Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        serialized.FindProperty(field).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
    private static int Count<T>() where T : Component
        => fixture.GetRootGameObjects().Sum(root => root.GetComponentsInChildren<T>(true).Length);
    private static int ObjectCount() => Count<Transform>();
    private static void Check(bool value, string message)
    { checks++; if (!value) throw new InvalidOperationException(message); }
}
