using System;
using System.Linq;
using FinalProject.Gym.Core;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Runs on throwaway objects only; never opens, saves or modifies gym/DialogueScene.
public static class VisualNovelDialogueChecks
{
    private const string Menu = "Tools/Gym/Visual Novel/Check Layout and UI";
    [MenuItem(Menu)]
    public static void Run()
    {
        Scene original = SceneManager.GetActiveScene();
        Scene temporary = default;
        try
        {
            temporary = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(temporary);
            GameObject root = new GameObject("DialogueCanvasCheck", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            VisualNovelDialogueView view = root.AddComponent<VisualNovelDialogueView>();
            Require(view.EnsureUI(), "UI factory could not bind its required references.");
            int[] objects = view.GetComponentsInChildren<Component>(true).Select(item => item.GetInstanceID()).OrderBy(id => id).ToArray();
            Require(view.EnsureUI(), "A repeated repair failed.");
            Require(objects.SequenceEqual(view.GetComponentsInChildren<Component>(true).Select(item => item.GetInstanceID()).OrderBy(id => id)),
                "A repeated repair duplicated UI or components.");
            Require(root.GetComponentsInChildren<Canvas>(true).Length == 1, "The dialogue UI should have exactly one Canvas.");
            Require(view.dialogueCanvas.renderMode == RenderMode.ScreenSpaceOverlay, "Text must be independent of the shaken gameplay camera.");
            Require(view.dialogueText.font != null && ChineseFontProvider.SourceFont != null, "Bundled Chinese font configuration is missing.");
            view.ShowEditorPreview();
            Require(view.npcPanel.activeSelf && !view.reflectionPanel.activeSelf && view.choicePanel.activeSelf, "NPC choices and reflection text must not be active together.");
            // Use the same logical dimensions as CanvasScaler's 1280x720, match=0.5.
            // A world-space test canvas avoids changing the user's Game View resolution.
            root.GetComponent<CanvasScaler>().enabled = false;
            view.dialogueCanvas.renderMode = RenderMode.WorldSpace;
            RectTransform canvas = (RectTransform)root.transform;
            foreach (Vector2 resolution in new[] { new Vector2(1280f, 720f), new Vector2(1280f, 800f) })
            {
                float scale = Mathf.Sqrt(resolution.x / 1280f * resolution.y / 720f);
                canvas.sizeDelta = resolution / scale;
                Canvas.ForceUpdateCanvases();
                Rect panel = Box((RectTransform)view.npcPanel.transform, canvas);
                float proportion = panel.height / canvas.rect.height;
                Require(proportion >= 0.25f && proportion <= 0.35f, "Textbox must occupy the bottom 25-35 percent.");
                Require(Box(view.portrait.rectTransform, canvas).yMin > panel.yMax, "The portrait overlaps the textbox.");
                Rect text = Box(view.dialogueText.rectTransform, canvas);
                Require(!text.Overlaps(Box(view.speakerName.rectTransform, canvas)), "Speaker name overlaps dialogue.");
                Require(!text.Overlaps(Box((RectTransform)view.choicePanel.transform, canvas)), "Choices overlap dialogue.");
                Require(!text.Overlaps(Box(view.continueHint.rectTransform, canvas)), "Continue hint overlaps dialogue.");
                foreach (TMP_Text label in view.choicePanel.GetComponentsInChildren<TMP_Text>(true))
                {
                    label.ForceMeshUpdate(true, true);
                    Require(!label.isTextOverflowing, "A reply button label is clipped at " + resolution);
                }
                // Native TMP page layout must handle long data without clipping the bottom.
                view.dialogueText.text = string.Concat(Enumerable.Repeat("今天的訓練很認真，別急，慢慢來就好。", 30));
                view.dialogueText.maxVisibleCharacters = int.MaxValue;
                view.dialogueText.ForceMeshUpdate(true, true);
                Require(view.dialogueText.textInfo.pageCount > 1, "Long dialogue must paginate at " + resolution);
            }
            // Misassigned Inspector references must fail before mutating another hierarchy.
            GameObject foreign = new GameObject("ForeignUI", typeof(RectTransform), typeof(TextMeshProUGUI));
            int before = foreign.GetComponentsInChildren<Component>(true).Length;
            view.speakerName = foreign.GetComponent<TMP_Text>();
            Require(!view.EnsureUI() && foreign.GetComponentsInChildren<Component>(true).Length == before,
                "Foreign UI references must be rejected without creating or changing UI there.");
            Debug.Log("PASS: Dialogue UI 重複初始化不增加物件；16:9／16:10 幾何、按鈕文字、TMP 分頁與引用防護通過。"
                + "此檢查未儲存任何 Scene；實際立繪、Scene 切換及 Game View 請依說明驗收。");
        }
        catch (Exception error) { Debug.LogException(error); }
        finally
        {
            if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            if (temporary.IsValid() && temporary.isLoaded) EditorSceneManager.CloseScene(temporary, true);
        }
    }
    [MenuItem(Menu, true)]
    private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode && PrefabStageUtility.GetCurrentPrefabStage() == null;
    private static Rect Box(RectTransform rect, RectTransform root)
    {
        Vector3[] corners = new Vector3[4]; rect.GetWorldCorners(corners);
        Vector3 min = root.InverseTransformPoint(corners[0]), max = root.InverseTransformPoint(corners[2]);
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
