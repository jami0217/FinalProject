
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using FinalProject.Gym.Core;

public class AssistedPullUpManager : MonoBehaviour
{
    [Header("Start Panel")]
    public GameObject startPanel;
    public TMP_Text startTitleText;
    public TMP_Text startInstructionText;

    [Header("Result Panel")]
    public GameObject resultPanel;
    public TMP_Text resultText;

    [Header("UI References")]
    public TMP_Text timerText;
    public TMP_Text scoreText;
    public TMP_Text comboText;
    public TMP_Text judgmentText;
    public TMP_Text instructionText;
    public TMP_Text pullEffectText;

    [Header("Accuracy Bar")]
    public Image accuracyBarFill;

    [Header("Rhythm Track")]
    public RectTransform rhythmTrack;
    public RectTransform judgmentLine;

    [Header("Game Settings")]
    public float gameDuration = 30f;
    public float approachDuration = 1.5f;

    public float perfectWindow = 0.08f;
    public float greatWindow = 0.15f;
    public float goodWindow = 0.23f;

    public float minNoteInterval = 0.65f;
    public float maxNoteInterval = 1.25f;

    [Header("Hold Note Settings")]
    [Range(0f, 1f)]
    public float holdNoteChance = 0.3f;

    public float minHoldDuration = 0.55f;
    public float maxHoldDuration = 1.1f;

    public Vector2 noteSize = new Vector2(65f, 22f);

    [Header("Pull Effect Settings")]
    public float pullPromptLeadTime = 0.45f;

    [Header("Runtime")]
    public bool isPlaying = false;

    private class RhythmNote
    {
        public float hitTime;
        public float holdDuration;
        public bool isHold;
        public bool started;
        public bool judged;
        public RectTransform rect;
    }

    private List<RhythmNote> notes = new List<RhythmNote>();

    private RhythmNote activeHoldNote;

    private float elapsedTime;
    private float score;

    private int combo;
    private int maxCombo;

    private int perfectCount;
    private int greatCount;
    private int goodCount;
    private int missCount;

    private bool successExitAvailable;
    private bool retryAvailable;

    private float trackTop;
    private float judgmentY;
    private float pixelsPerSecond;

    private Vector3 effectOriginalScale;

    private Color tapColor = new Color(0.2f, 0.75f, 1f);
    private Color holdColor = new Color(1f, 0.76f, 0.25f);
    private Color missColor = new Color(1f, 0.2f, 0.2f);

    void Start()
    {
        if (rhythmTrack != null)
            trackTop = rhythmTrack.rect.height / 2f;

        if (judgmentLine != null)
            judgmentY = judgmentLine.anchoredPosition.y;

        if (approachDuration > 0f)
        {
            pixelsPerSecond =
                (trackTop - judgmentY) / approachDuration;
        }

        if (pullEffectText != null)
        {
            effectOriginalScale =
                pullEffectText.rectTransform.localScale;

            pullEffectText.gameObject.SetActive(false);
        }

        if (resultPanel != null)
            resultPanel.SetActive(false);

        ResetGame();

        if (startPanel != null)
            startPanel.SetActive(true);

        if (startTitleText != null)
            startTitleText.text = "PULL-UP CHALLENGE";

        if (startInstructionText != null)
            startInstructionText.text = "按 E 開始挑戰";
    }

    void Update()
    {
        if (successExitAvailable)
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                SceneManager.LoadScene("gym");
            }

            return;
        }

        if (retryAvailable)
        {
            if (Input.GetKeyDown(KeyCode.E))
                StartGame();

            return;
        }

        if (!isPlaying)
        {
            if (Input.GetKeyDown(KeyCode.E))
                StartGame();

            return;
        }

        UpdateTimer();

        if (Input.GetKeyDown(KeyCode.S))
        {
            if (activeHoldNote == null)
                JudgeInput();
        }

        if (Input.GetKeyUp(KeyCode.S))
        {
            if (activeHoldNote != null)
                ReleaseHoldNote();
        }

        UpdateNotes();
        UpdatePullEffect();

        if (elapsedTime >= gameDuration)
        {
            EndGame();
            return;
        }

        UpdateUI();
    }

    void ResetGame()
    {
        isPlaying = false;
        successExitAvailable = false;
        retryAvailable = false;

        elapsedTime = 0f;
        score = 0f;

        combo = 0;
        maxCombo = 0;

        perfectCount = 0;
        greatCount = 0;
        goodCount = 0;
        missCount = 0;

        activeHoldNote = null;

        ClearNotes();

        if (resultPanel != null)
            resultPanel.SetActive(false);

        if (resultText != null)
            resultText.text = "";

        if (timerText != null)
            timerText.text = gameDuration.ToString("F2");

        if (scoreText != null)
            scoreText.text = "分數：0";

        if (comboText != null)
            comboText.text = "連擊：0";

        if (judgmentText != null)
            judgmentText.text = "";

        if (instructionText != null)
            instructionText.text = "按 E 開始挑戰";

        if (pullEffectText != null)
        {
            pullEffectText.gameObject.SetActive(false);
            pullEffectText.rectTransform.localScale =
                effectOriginalScale;
        }

        if (accuracyBarFill != null)
        {
            accuracyBarFill.type = Image.Type.Filled;
            accuracyBarFill.fillMethod = Image.FillMethod.Vertical;
            accuracyBarFill.fillOrigin = (int)Image.OriginVertical.Bottom;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void StartGame()
    {
        ResetGame();

        if (startPanel != null)
            startPanel.SetActive(false);

        if (rhythmTrack == null || judgmentLine == null)
        {
            Debug.LogError("RhythmTrack 或 JudgmentLine 尚未設定！");
            return;
        }

        if (pixelsPerSecond <= 0f)
        {
            Debug.LogError("RhythmTrack 或 JudgmentLine 位置錯誤！");
            return;
        }

        isPlaying = true;

        GenerateNotes();

        if (instructionText != null)
            instructionText.text = "短音符：按 S 拉！  |  長音符：按住 S 撐住，結束時放開！";

        if (judgmentText != null)
            judgmentText.text = "準備開始！";

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void GenerateNotes()
    {
        float nextTime = 2f;

        while (nextTime < gameDuration - 1.5f)
        {
            RhythmNote note = new RhythmNote();

            note.hitTime = nextTime;
            note.judged = false;
            note.started = false;

            note.isHold = Random.value < holdNoteChance;

            if (note.isHold)
            {
                note.holdDuration = Random.Range(
                    minHoldDuration,
                    maxHoldDuration
                );
            }

            note.rect = CreateNote(note);
            notes.Add(note);

            float interval = Random.Range(
                minNoteInterval,
                maxNoteInterval
            );

            if (note.isHold)
            {
                interval = Mathf.Max(
                    interval,
                    note.holdDuration + 0.35f
                );
            }

            nextTime += interval;
        }
    }

    RectTransform CreateNote(RhythmNote note)
    {
        GameObject noteObject = new GameObject(
            note.isHold ? "HoldNote" : "TapNote",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );

        noteObject.transform.SetParent(rhythmTrack, false);

        RectTransform rect =
            noteObject.GetComponent<RectTransform>();

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0f);

        float height = noteSize.y;

        if (note.isHold)
        {
            height = Mathf.Max(
                noteSize.y,
                note.holdDuration * pixelsPerSecond
            );
        }

        rect.sizeDelta = new Vector2(noteSize.x, height);

        Image image = noteObject.GetComponent<Image>();

        image.color = note.isHold ? holdColor : tapColor;
        image.raycastTarget = false;

        return rect;
    }

    void UpdateTimer()
    {
        elapsedTime += Time.deltaTime;
        elapsedTime = Mathf.Min(elapsedTime, gameDuration);

        if (timerText != null)
        {
            float remaining = gameDuration - elapsedTime;
            timerText.text = remaining.ToString("F2");
        }
    }

    void UpdateNotes()
    {
        foreach (RhythmNote note in notes)
        {
            if (note.judged || note.rect == null)
                continue;

            float remainingTime = note.hitTime - elapsedTime;

            float headY =
                judgmentY + remainingTime * pixelsPerSecond;

            note.rect.anchoredPosition =
                new Vector2(0f, headY);

            if (note.isHold && note.started)
            {
                float endTime =
                    note.hitTime + note.holdDuration;

                if (elapsedTime > endTime + goodWindow)
                    RegisterMiss(note);
            }
            else if (!note.started &&
                     elapsedTime > note.hitTime + goodWindow)
            {
                RegisterMiss(note);
            }
        }
    }

    void UpdatePullEffect()
    {
        if (pullEffectText == null)
            return;

        if (activeHoldNote != null)
        {
            SetPullText("撐住！", holdColor);
            return;
        }

        RhythmNote closestNote = null;
        float smallestDifference = float.MaxValue;

        foreach (RhythmNote note in notes)
        {
            if (note.judged || note.started || note.rect == null)
                continue;

            float remainingTime = note.hitTime - elapsedTime;

            if (remainingTime > pullPromptLeadTime ||
                remainingTime < -goodWindow)
                continue;

            float difference = Mathf.Abs(remainingTime);

            if (difference < smallestDifference)
            {
                smallestDifference = difference;
                closestNote = note;
            }
        }

        if (closestNote == null)
        {
            pullEffectText.gameObject.SetActive(false);
            return;
        }

        if (closestNote.isHold)
            SetPullText("撐住！", holdColor);
        else
            SetPullText("拉！", tapColor);
    }

    void SetPullText(string message, Color color)
    {
        if (pullEffectText == null)
            return;

        pullEffectText.text = message;
        pullEffectText.color = color;

        if (!pullEffectText.gameObject.activeSelf)
            pullEffectText.gameObject.SetActive(true);
    }

    void ShowJudgmentEffect(string result, Color color)
    {
        if (judgmentText == null)
            return;

        judgmentText.text = result;
        judgmentText.color = color;
    }

    void JudgeInput()
    {
        RhythmNote closestNote = null;
        float smallestDifference = float.MaxValue;

        foreach (RhythmNote note in notes)
        {
            if (note.judged || note.started)
                continue;

            float difference = Mathf.Abs(
                elapsedTime - note.hitTime
            );

            if (difference < smallestDifference)
            {
                smallestDifference = difference;
                closestNote = note;
            }
        }

        if (closestNote == null ||
            smallestDifference > goodWindow)
            return;

        if (closestNote.isHold)
            StartHoldNote(closestNote);
        else
            RegisterTap(closestNote, smallestDifference);
    }

    void RegisterTap(RhythmNote note, float difference)
    {
        note.judged = true;

        RegisterJudgment(difference);

        if (note.rect != null)
        {
            Destroy(note.rect.gameObject);
            note.rect = null;
        }
    }

    void StartHoldNote(RhythmNote note)
    {
        note.started = true;
        activeHoldNote = note;

        if (judgmentText != null)
            judgmentText.text = "撐住！";
    }

    void ReleaseHoldNote()
    {
        RhythmNote note = activeHoldNote;

        if (note == null)
            return;

        activeHoldNote = null;

        float endTime = note.hitTime + note.holdDuration;
        float difference = Mathf.Abs(elapsedTime - endTime);

        if (difference > goodWindow)
        {
            RegisterMiss(note);
            return;
        }

        note.judged = true;

        RegisterJudgment(difference);

        if (note.rect != null)
        {
            Destroy(note.rect.gameObject);
            note.rect = null;
        }
    }

    void RegisterJudgment(float difference)
    {
        Color color;
        string result;

        if (difference <= perfectWindow)
        {
            score += 1000;
            perfectCount++;
            combo++;

            result = "完美！";
            color = new Color(0.3f, 1f, 0.7f);
        }
        else if (difference <= greatWindow)
        {
            score += 800;
            greatCount++;
            combo++;

            result = "很棒！";
            color = tapColor;
        }
        else
        {
            score += 600;
            goodCount++;
            combo++;

            result = "良好！";
            color = holdColor;
        }

        maxCombo = Mathf.Max(maxCombo, combo);

        ShowJudgmentEffect(result, color);
    }

    void RegisterMiss(RhythmNote note)
    {
        if (note.judged)
            return;

        note.judged = true;

        missCount++;
        combo = 0;

        if (activeHoldNote == note)
            activeHoldNote = null;

        ShowJudgmentEffect("失誤！", missColor);

        if (note.rect != null)
        {
            Destroy(note.rect.gameObject);
            note.rect = null;
        }
    }

    void UpdateUI()
    {
        if (scoreText != null)
            scoreText.text = "分數：" + score.ToString("F0");

        if (comboText != null)
            comboText.text = "連擊：" + combo;

        if (accuracyBarFill != null)
        {
            float accuracy = GetAccuracy();

            accuracyBarFill.fillAmount =
                Mathf.Clamp01(accuracy / 100f);

            accuracyBarFill.color =
                GetAccuracyColor(accuracy);
        }
    }

    Color GetAccuracyColor(float accuracy)
    {
        if (accuracy >= 70f)
            return new Color(0.2f, 0.85f, 0.45f);

        if (accuracy >= 55f)
            return new Color(1f, 0.8f, 0.2f);

        return new Color(1f, 0.25f, 0.25f);
    }

    float GetAccuracy()
    {
        int totalNotes = notes.Count;

        if (totalNotes <= 0)
            return 0f;

        float totalPoints =
            perfectCount * 1000f +
            greatCount * 800f +
            goodCount * 600f;

        return totalPoints / (totalNotes * 1000f) * 100f;
    }

    void EndGame()
    {
        isPlaying = false;

        if (activeHoldNote != null)
        {
            RegisterMiss(activeHoldNote);
            activeHoldNote = null;
        }

        ClearRemainingNotes();

        if (pullEffectText != null)
            pullEffectText.gameObject.SetActive(false);

        float accuracy = GetAccuracy();
        string grade = GetGrade(accuracy);

        bool success =
            grade == "優秀" ||
            grade == "很好" ||
            grade == "良好";

        if (success)
        {
            GymEquipmentProgress.Instance.MarkEquipmentCompleted("PullUp");
            successExitAvailable = true;
            retryAvailable = false;

            if (instructionText != null)
                instructionText.text = "按 E 返回健身房";

            if (judgmentText != null)
                judgmentText.text = "挑戰成功！";

            if (resultText != null)
            {
                resultText.text =
                    "CHALLENGE COMPLETE！\n" +
                    "挑戰成功！\n\n" +
                    "準確度：" + accuracy.ToString("F1") + "%\n" +
                    "評級：" + grade;
            }
        }
        else
        {
            successExitAvailable = false;
            retryAvailable = true;

            if (instructionText != null)
                instructionText.text = "挑戰失敗！按 E 重新挑戰";

            if (judgmentText != null)
                judgmentText.text = "挑戰失敗！";

            if (resultText != null)
            {
                resultText.text =
                    "CHALLENGE FAILED！\n" +
                    "挑戰失敗！\n\n" +
                    "準確度：" + accuracy.ToString("F1") + "%\n" +
                    "評級：" + grade;
            }
        }

        if (resultPanel != null)
            resultPanel.SetActive(true);

        if (scoreText != null)
        {
            scoreText.text =
                "分數：" + score.ToString("F0") +
                "\n完美：" + perfectCount +
                "\n很棒：" + greatCount +
                "\n良好：" + goodCount +
                "\n失誤：" + missCount +
                "\n最高連擊：" + maxCombo;
        }

        if (comboText != null)
            comboText.text = "評級：" + grade;

        if (accuracyBarFill != null)
        {
            accuracyBarFill.fillAmount =
                Mathf.Clamp01(accuracy / 100f);

            accuracyBarFill.color =
                GetAccuracyColor(accuracy);
        }
    }

    string GetGrade(float accuracy)
    {
        if (accuracy >= 95f) return "優秀";
        if (accuracy >= 85f) return "很好";
        if (accuracy >= 70f) return "良好";
        if (accuracy >= 55f) return "普通";
        if (accuracy >= 40f) return "較差";

        return "失敗";
    }

    void ClearNotes()
    {
        foreach (RhythmNote note in notes)
        {
            if (note.rect != null)
                Destroy(note.rect.gameObject);
        }

        notes.Clear();
        activeHoldNote = null;
    }

    void ClearRemainingNotes()
    {
        foreach (RhythmNote note in notes)
        {
            if (note.rect != null)
            {
                Destroy(note.rect.gameObject);
                note.rect = null;
            }
        }
    }

    void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
