using System;
using FinalProject.Gym.NPC;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FinalProject.Gym.Core
{
    [DefaultExecutionOrder(100), DisallowMultipleComponent]
    [RequireComponent(typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster))]
    public sealed class VisualNovelDialogueView : MonoBehaviour, IAnxietyReflectionPresenter
    {
        [SerializeField, Range(1f, 120f)] private float charactersPerSecond = 28f;
        [SerializeField] private string gymScenePath = "Assets/Scenes/gym.unity";
        [Header("UI (auto-linked by the DialogueScene tool)")]
        public Canvas dialogueCanvas;
        public RectTransform safeArea;
        public Image background, portrait, anxietyFill;
        [SerializeField, Min(1f)] private float portraitFramesPerSecond = 8f;
        [SerializeField] private Sprite[] ameliaIdleDownFrames = new Sprite[0];
        [SerializeField] private Sprite[] bobIdleDownFrames = new Sprite[0];
        public VisualNovelPortraitGraphic portraitPlaceholder;
        public GameObject npcPanel, reflectionPanel, choicePanel;
        public TMP_Text speakerName, dialogueText, continueHint, anxietyText;
        public Button continueButton, friendlyButton, declineButton;
        public Toggle reduceMotion;
        public ThoughtBubbleUI reflectionUI;
        private VisualNovelDialogueCoordinator coordinator;
        private VisualNovelDialogueRequest request;
        private VisualNovelDialogueModel model;
        private bool initialized, applicationPaused, hiding;
        private int choice;
        private Rect lastSafeArea;
        private Vector2 lastResolution;
        private VisualNovelStage renderedStage = VisualNovelStage.Closed;
        private bool missingAudioReported;
        private char[] typingCharacters = new char[0];
        private Sprite[] portraitFrames;
        private int portraitFrameIndex;
        private float portraitFrameTimer;
        private bool Paused => applicationPaused || Time.timeScale <= 0f || (request?.bridge != null && request.bridge.IsPaused);
        public bool AllowModalReflection => !hiding && coordinator != null && coordinator.IsBusy && request?.bridge != null
            && (model?.Stage == VisualNovelStage.Reflecting || model?.Stage == VisualNovelStage.Relieving);
        public VisualNovelDialogueModel Model => model;
        private void Awake() { EnsureUI(); }
        public bool EnsureUI()
        {
            try { initialized = VisualNovelDialogueUIFactory.Ensure(this); }
            catch (Exception error) { Debug.LogError("DialogueScene UI setup failed: " + error.Message, this); initialized = false; }
            return initialized;
        }
        private void Start()
        {
            EnsureInfrastructure();
            if (!initialized && !EnsureUI()) return;
            Wire();
            if (model == null) ShowPreview();
        }
        public bool Bind(VisualNovelDialogueCoordinator context, VisualNovelDialogueRequest dialogue)
        {
            if (!isActiveAndEnabled || model != null || context == null || dialogue == null || !EnsureUI()) return false;
            coordinator = context; request = dialogue; hiding = false;
            VisualNovelDialogueData data = request.data;
            model = new VisualNovelDialogueModel(request.entries, data != null ? data.friendlyReply : null,
                data != null ? data.declineReply : null, charactersPerSecond);
            if (data != null && data.gymBackground != null)
            { background.sprite = data.gymBackground; background.color = Color.white; background.preserveAspect = true; }
            request.bridge.Anxiety.BindReflectionPresenter(this, reflectionUI);
            if (GymAudioManager.Instance == null || !GymAudioManager.Instance.IsReady)
            {
                Debug.LogWarning("[GymAudio][Dialogue] No ready GymAudioManager on entering DialogueScene. Check BGMmanager in gym; scene/typewriter audio cannot run.", this);
                missingAudioReported = true;
            }
            Wire(); RenderStage(); ApplySafeArea();
            return true;
        }
        private void EnsureInfrastructure()
        {
            if (EventSystem.current == null)
            {
                GameObject events = new GameObject("DialogueEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                SceneManager.MoveGameObjectToScene(events, gameObject.scene); events.transform.SetParent(transform, false);
            }
            if (Camera.allCamerasCount == 0)
            {
                GameObject cameraObject = new GameObject("DialoguePreviewCamera", typeof(Camera));
                SceneManager.MoveGameObjectToScene(cameraObject, gameObject.scene); cameraObject.transform.SetParent(transform, false);
                Camera camera = cameraObject.GetComponent<Camera>(); camera.cullingMask = 0;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.04f, 0.08f, 0.1f);
            }
        }
        private void Wire()
        {
            Unwire(); if (!initialized) return;
            continueButton.onClick.AddListener(Advance);
            friendlyButton.onClick.AddListener(Friendly); declineButton.onClick.AddListener(Decline);
            reduceMotion.onValueChanged.AddListener(SetReducedMotion);
            if (model != null) model.DialogueCharactersRevealed += OnDialogueCharactersRevealed;
        }
        private void Unwire()
        {
            if (model != null) model.DialogueCharactersRevealed -= OnDialogueCharactersRevealed;
            if (continueButton != null) continueButton.onClick.RemoveListener(Advance);
            if (friendlyButton != null) friendlyButton.onClick.RemoveListener(Friendly);
            if (declineButton != null) declineButton.onClick.RemoveListener(Decline);
            if (reduceMotion != null) reduceMotion.onValueChanged.RemoveListener(SetReducedMotion);
        }
        private void ShowPreview()
        {
            npcPanel.SetActive(true); reflectionPanel.SetActive(false); choicePanel.SetActive(false);
            speakerName.text = "對話場景預覽"; dialogueText.text = "請從健身房完成第一項器材，再接受 NPC 的搭話邀請。";
            dialogueText.rectTransform.anchorMax = new Vector2(0.965f, 0.79f);
            dialogueText.maxVisibleCharacters = int.MaxValue;
            dialogueText.pageToDisplay = 1;
            continueButton.gameObject.SetActive(true); ButtonText(continueButton, "返回健身房");
            continueHint.text = "可先在 Inspector 指定 UI，角色立繪則設定在 NPC 或對話資料。";
        }
        // Used by the editor tool to make the saved scene immediately inspectable.
        // Runtime content still comes exclusively from the initiating NPC request.
        public void ShowEditorPreview()
        {
            if (Application.isPlaying || !initialized) return;
            npcPanel.SetActive(true); reflectionPanel.SetActive(false); choicePanel.SetActive(true);
            speakerName.text = "健身老手 A"; dialogueText.text = "你好！今天的訓練還順利嗎？";
            dialogueText.rectTransform.anchorMax = new Vector2(0.67f, 0.79f);
            dialogueText.maxVisibleCharacters = int.MaxValue; dialogueText.pageToDisplay = 1;
            continueButton.gameObject.SetActive(false);
            continueHint.text = "E：友善回應　Q：婉拒　↑↓／Enter：選擇";
        }
        private void Update()
        {
            if (!initialized || hiding) return;
            UpdatePortraitAnimation(Time.unscaledDeltaTime);
            UpdateHUD();
            if (model == null) return;
            if (request?.bridge == null || request.bridge.Anxiety == null) { coordinator?.RequestReturn(); return; }
            if (Paused) return;
            model.Tick(Time.deltaTime, false);
            model.ObserveReflection(request.bridge.Anxiety.ReflectionPhase);
            if (model.Stage != renderedStage) RenderStage();
            if (model.IsTextStage)
            {
                dialogueText.maxVisibleCharacters = model.VisibleCharacters;
            }
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.qKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)) { Decline(); return; }
            if (model.Stage == VisualNovelStage.Choosing)
            {
                GameObject focused = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
                if (focused == friendlyButton.gameObject && choice != 0) FocusChoice(0);
                else if (focused == declineButton.gameObject && choice != 1) FocusChoice(1);
                if (keyboard != null && (keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)) FocusChoice(1 - choice);
                if (keyboard != null && keyboard.eKey.wasPressedThisFrame) Friendly();
                else if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
                { if (choice == 0) Friendly(); else Decline(); }
                return;
            }
            bool click = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame
                && !RectTransformUtility.RectangleContainsScreenPoint(reduceMotion.transform as RectTransform, Mouse.current.position.ReadValue(), null);
            if ((keyboard != null && (keyboard.eKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)) || click) Advance();
        }
        private void LateUpdate()
        {
            if (!initialized || hiding) return;
            bool reflow = ApplySafeArea();
            if (model == null) return;
            if (reflow && model.IsTextStage) PreparePage();
            if (model.Stage == VisualNovelStage.Reflecting) request?.bridge?.Anxiety?.PresentReflection(this);
            if (dialogueCanvas.isActiveAndEnabled && (model.IsTextStage || model.Stage == VisualNovelStage.Choosing || model.Stage == VisualNovelStage.ReadyToReturn))
                model.MarkPresented(Time.frameCount);
        }
        private bool ApplySafeArea()
        {
            Rect safe = Screen.safeArea;
            if (safe.width <= 0f || safe.height <= 0f) safe = new Rect(0f, 0f, Screen.width, Screen.height);
            Vector2 resolution = new Vector2(Screen.width, Screen.height);
            if (safe == lastSafeArea && resolution == lastResolution) return false;
            lastSafeArea = safe; lastResolution = resolution;
            safeArea.anchorMin = new Vector2(safe.xMin / Mathf.Max(1f, Screen.width), safe.yMin / Mathf.Max(1f, Screen.height));
            safeArea.anchorMax = new Vector2(safe.xMax / Mathf.Max(1f, Screen.width), safe.yMax / Mathf.Max(1f, Screen.height));
            safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
            return true;
        }
        private void Advance()
        {
            if (Paused || hiding) return;
            if (model == null) { ReturnPreview(); return; }
            Handle(model.Advance(Time.frameCount));
        }
        private void Friendly() { if (!Paused && !hiding && model != null) Handle(model.ChooseFriendly(Time.frameCount)); }
        private void Decline() { if (!Paused && !hiding && model != null) Handle(model.Decline(Time.frameCount)); }
        private void Handle(VisualNovelAction action)
        {
            if (action == VisualNovelAction.None) return;
            if (action == VisualNovelAction.Reveal) { dialogueText.maxVisibleCharacters = model.VisibleCharacters; return; }
            if (action == VisualNovelAction.Return) { coordinator?.RequestReturn(); return; }
            if (action == VisualNovelAction.CommitFriendly && (coordinator == null || !coordinator.CommitFriendly()))
            { Debug.LogWarning("Friendly completion was not accepted; returning without another reward.", this); coordinator?.RequestReturn(); return; }
            RenderStage();
        }
        private void RenderStage()
        {
            if (model == null) return;
            renderedStage = model.Stage;
            if (!model.IsTextStage) dialogueText.pageToDisplay = 1;
            bool reflecting = model.Stage == VisualNovelStage.Reflecting;
            npcPanel.SetActive(!reflecting); reflectionPanel.SetActive(reflecting);
            choicePanel.SetActive(model.Stage == VisualNovelStage.Choosing);
            continueButton.gameObject.SetActive(model.IsTextStage || model.Stage == VisualNovelStage.ReadyToReturn);
            dialogueText.rectTransform.anchorMax = new Vector2(model.Stage == VisualNovelStage.Choosing ? 0.67f : 0.965f, 0.79f);
            if (model.IsTextStage)
            {
                speakerName.text = model.Speaker == VisualNovelSpeaker.Player ? (string.IsNullOrWhiteSpace(request.playerName) ? "我" : request.playerName) : request.npcName;
                PreparePage(); continueHint.text = "E／Space／點擊：顯示完整文字，再按一次繼續　Q：婉拒";
                ButtonText(continueButton, "繼續 [E]");
            }
            else if (model.Stage == VisualNovelStage.Choosing)
            {
                speakerName.text = request.npcName; dialogueText.text = "你想怎麼回應對方？"; dialogueText.maxVisibleCharacters = int.MaxValue;
                continueHint.text = "E：友善回應　Q：婉拒　↑↓／Enter：選擇"; FocusChoice(0);
            }
            else if (model.Stage == VisualNovelStage.Relieving || model.Stage == VisualNovelStage.ReadyToReturn)
            {
                speakerName.text = "內心話";
                dialogueText.text = AnxietyReflectionSettings.DefaultThought;
                dialogueText.maxVisibleCharacters = int.MaxValue;
                continueHint.text = model.Stage == VisualNovelStage.Relieving ? "焦慮正在逐漸緩和…" : "E／Space／點擊：返回健身房";
                ButtonText(continueButton, "返回健身房 [E]");
            }
            SetPortrait();
        }
        private void PreparePage()
        {
            GymAudioManager.Instance?.ResetTypingBeep();
            dialogueText.text = model.Text; dialogueText.maxVisibleCharacters = int.MaxValue;
            Canvas.ForceUpdateCanvases(); dialogueText.ForceMeshUpdate(true, true);
            if (dialogueText.font == null || dialogueText.textInfo.characterCount == 0
                || dialogueText.textInfo.pageInfo == null || dialogueText.textInfo.pageInfo.Length == 0)
            { Debug.LogError("Dialogue text could not be laid out. Assign a valid TMP Chinese font; returning without a reward.", this); coordinator?.RequestReturn(); return; }
            int count = Mathf.Max(1, dialogueText.textInfo.pageCount);
            // Cache the fully laid-out text before TMP rebuilds it with hidden glyphs.
            // This also keeps audio character indices correct across TMP pages.
            typingCharacters = new char[dialogueText.textInfo.characterCount];
            for (int i = 0; i < typingCharacters.Length; i++)
                typingCharacters[i] = dialogueText.textInfo.characterInfo[i].character;
            int index = Mathf.Clamp(model.Page - 1, 0, count - 1);
            TMP_PageInfo info = dialogueText.textInfo.pageInfo[index];
            model.ConfigurePage(info.firstCharacterIndex, info.lastCharacterIndex + 1, count);
            dialogueText.pageToDisplay = model.Page; dialogueText.maxVisibleCharacters = model.VisibleCharacters;
        }
        private void OnDialogueCharactersRevealed(int previousVisible, int currentVisible)
        {
            if (!model.IsTextStage || currentVisible <= previousVisible
                || !dialogueCanvas.isActiveAndEnabled) return;
            dialogueText.maxVisibleCharacters = currentVisible;
            GymAudioManager audio = GymAudioManager.Instance;
            if (audio == null || !audio.IsReady)
            {
                if (!missingAudioReported) Debug.LogWarning("[GymAudio][Dialogue] Dialogue characters advanced, but no ready GymAudioManager is available.", this);
                missingAudioReported = true;
                return;
            }
            // Both speakers reuse the same voice, three-character cadence and filtering.
            for (int i = Mathf.Max(0, previousVisible); i < Mathf.Min(currentVisible, typingCharacters.Length); i++)
                audio.NotifyNpcCharacterRevealed(typingCharacters[i]);
        }
        private void SetPortrait()
        {
            string characterId = request != null && request.npc != null ? request.npc.VisualCharacterId : string.Empty;
            Sprite[] frames = characterId == "Amelia" ? ameliaIdleDownFrames
                : characterId == "Bob" ? bobIdleDownFrames : null;
            if (frames != null && frames.Length > 0)
            {
                if (portraitFrames != frames)
                {
                    portraitFrames = frames;
                    portraitFrameIndex = 0;
                    portraitFrameTimer = 0f;
                }
                portrait.sprite = portraitFrames[portraitFrameIndex];
                portrait.enabled = portrait.sprite != null;
                portraitPlaceholder.gameObject.SetActive(false);
                portrait.color = Color.white;
                return;
            }
            StopPortraitAnimation();
            bool playerSpeaking = model.Speaker == VisualNovelSpeaker.Player || model.Stage == VisualNovelStage.Reflecting
                || model.Stage == VisualNovelStage.Relieving || model.Stage == VisualNovelStage.ReadyToReturn;
            Sprite sprite = playerSpeaking && request.data != null && request.data.playerPortrait != null
                ? request.data.playerPortrait : request.Portrait(model.Expression);
            portrait.sprite = sprite; portrait.enabled = sprite != null;
            portraitPlaceholder.gameObject.SetActive(sprite == null);
            portrait.color = playerSpeaking && (request.data == null || request.data.playerPortrait == null) ? new Color(0.7f, 0.7f, 0.7f) : Color.white;
            portraitPlaceholder.color = request.npc != null ? request.npc.PortraitPlaceholderColor : new Color(0.4f, 0.7f, 0.7f);
        }
        private void UpdatePortraitAnimation(float deltaTime)
        {
            if (portraitFrames == null || portraitFrames.Length < 2) return;
            portraitFrameTimer += deltaTime;
            float frameDuration = 1f / Mathf.Max(1f, portraitFramesPerSecond);
            while (portraitFrameTimer >= frameDuration)
            {
                portraitFrameTimer -= frameDuration;
                portraitFrameIndex = (portraitFrameIndex + 1) % portraitFrames.Length;
                portrait.sprite = portraitFrames[portraitFrameIndex];
            }
        }
        private void StopPortraitAnimation()
        {
            portraitFrames = null;
            portraitFrameIndex = 0;
            portraitFrameTimer = 0f;
        }
        private void FocusChoice(int selected)
        {
            choice = selected;
            Outline friendly = friendlyButton.GetComponent<Outline>(), decline = declineButton.GetComponent<Outline>();
            if (friendly != null) friendly.enabled = selected == 0;
            if (decline != null) decline.enabled = selected == 1;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject((selected == 0 ? friendlyButton : declineButton).gameObject);
        }
        private void UpdateHUD()
        {
            AnxietyManager anxiety = request?.bridge != null ? request.bridge.Anxiety : AnxietyManager.Current;
            if (anxietyText != null) anxietyText.text = anxiety != null ? $"焦慮 {Mathf.FloorToInt(anxiety.Value)}/100　{anxiety.LevelLabel}" : "焦慮介面預覽";
            if (anxietyFill != null)
            {
                anxietyFill.rectTransform.anchorMax = new Vector2(anxiety != null ? anxiety.AnxietyNormalized : 0.2f, 1f);
                anxietyFill.rectTransform.offsetMin = anxietyFill.rectTransform.offsetMax = Vector2.zero;
            }
            if (reduceMotion != null && AnxietyEffectsController.Instance != null) reduceMotion.SetIsOnWithoutNotify(AnxietyEffectsController.Instance.ReduceMotion);
        }
        private void SetReducedMotion(bool value) { if (AnxietyEffectsController.Instance != null) AnxietyEffectsController.Instance.ReduceMotion = value; }
        private static void ButtonText(Button button, string words) { TMP_Text label = button.GetComponentInChildren<TMP_Text>(true); if (label != null) label.text = words; }
        private void ReturnPreview()
        {
            Scene gym = SceneManager.GetSceneByPath(gymScenePath);
            if (gym.IsValid() && gym.isLoaded) { SceneManager.SetActiveScene(gym); SceneManager.UnloadSceneAsync(gameObject.scene); }
            else if (Application.CanStreamedLevelBeLoaded(gymScenePath)) SceneManager.LoadSceneAsync(gymScenePath, LoadSceneMode.Single);
        }
        public void HideForReturn() { hiding = true; StopPortraitAnimation(); model?.Close(); GymAudioManager.Instance?.StopTypingBeep(); if (dialogueCanvas != null) dialogueCanvas.enabled = false; }
        private void OnApplicationPause(bool value) { applicationPaused = value; }
        private void OnDisable()
        {
            StopPortraitAnimation();
            Unwire();
            GymAudioManager.Instance?.StopTypingBeep();
            if (request?.bridge != null && request.bridge.Anxiety != null) request.bridge.Anxiety.UnbindReflectionPresenter(this);
            coordinator?.ViewStopped(this);
        }
    }
}
