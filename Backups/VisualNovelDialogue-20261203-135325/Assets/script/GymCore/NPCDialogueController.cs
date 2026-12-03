using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace FinalProject.Gym.Core
{
    [DefaultExecutionOrder(-50), DisallowMultipleComponent]
    public sealed class NPCDialogueController : MonoBehaviour
    {
        [SerializeField] private Key talkKey = Key.E;
        [SerializeField] private Key ignoreKey = Key.Q;
        [SerializeField, HideInInspector] private int keyBindingVersion;
        [SerializeField, TextArea(1, 3)] private string[] friendlyLines =
        { "請問可以共用器材嗎？", "你的健身服真好看！", "你剛開始練嗎？不用急，慢慢來就好。" };
        [SerializeField, TextArea(1, 3)] private string[] progressLines =
        { "已經完成 {completed}/{total} 項訓練了，很努力呢！記得休息、喝水。", "每一步都有進步，剩下的訓練慢慢來就好。" };
        private GymGameBridge bridge;
        private GymCoreUI ui;
        private NPCOverheadDialogueView overhead;
        private GymVeteranNPC current;
        private GymVeteranNPC speaker;
        private GameObject previousSelection;
        private int openingFrame;
        private long interactionToken;
        private string lastLine;
        private readonly NPCInteractionInputGate inputGate = new NPCInteractionInputGate();
        private bool ready;
        private readonly System.Random random = new System.Random();
        public bool IsDialogueOpen { get; private set; }
        public GymVeteranNPC CurrentSpeaker => speaker;
        public event System.Action<long> FriendlyDialogueCompleted;
        // This is queried before equipment input, including the frame that closes a conversation.
        public bool ConsumesEquipmentInteraction => isActiveAndEnabled && ready && bridge != null
            && inputGate.ReservesEquipment(Time.frameCount, IsDialogueOpen,
                ui != null && ui.isActiveAndEnabled && overhead != null && overhead.IsReady
                    && (talkKey == Key.E || ignoreKey == Key.E) && !bridge.IsModal && !bridge.IsMinigameActive
                    && bridge.NearestWaitingVeteran != null);

        public void Bind(GymGameBridge context, GymCoreUI view)
        {
            Cancel(); Unsubscribe();
            UpgradeKeyBindings();
            bridge = context; ui = view;
            overhead = ui != null ? ui.overheadDialogue : null;
            if (ui == null || ui.talkButton == null || ui.ignoreButton == null || ui.dialogueCloseButton == null
                || ui.choicePanel == null || ui.choiceText == null || overhead == null
                || overhead.gameObject != ui.gameObject || !overhead.IsBound)
            { Debug.LogWarning("Dialogue UI references are incomplete. Connect GymCoreUI; its overhead view is prepared automatically during Play.", this); return; }
            ui.talkButton.onClick.AddListener(Talk);
            ui.ignoreButton.onClick.AddListener(Ignore);
            ui.dialogueCloseButton.onClick.AddListener(Continue);
            ready = true;
            TMPro.TMP_Text talkLabel = ui.talkButton.GetComponentInChildren<TMPro.TMP_Text>();
            TMPro.TMP_Text ignoreLabel = ui.ignoreButton.GetComponentInChildren<TMPro.TMP_Text>();
            if (talkLabel != null) talkLabel.text = $"搭話 [{talkKey}]";
            if (ignoreLabel != null) ignoreLabel.text = $"婉拒 [{ignoreKey}]";
        }

        private void Update()
        {
            if (!ready || bridge == null || !bridge.isActiveAndEnabled || ui == null) return;
            if (!ui.isActiveAndEnabled) { Close(false); return; }
            if (overhead == null || !overhead.IsReady) { Close(false); ClearCandidate(); return; }
            Keyboard keyboard = Keyboard.current;
            if (IsDialogueOpen)
            {
                if (speaker == null || !speaker.isActiveAndEnabled || bridge.IsMinigameActive
                    || overhead == null || !overhead.IsReady || overhead.Speaker != speaker) { Close(false); return; }
                if (bridge.IsPaused) return;
                if (Time.frameCount != openingFrame)
                {
                    if (Pressed(keyboard, Key.Escape) || Pressed(keyboard, ignoreKey))
                    { inputGate.Consume(Time.frameCount); Close(false); }
                    else if (Pressed(keyboard, talkKey)) { inputGate.Consume(Time.frameCount); Continue(); }
                }
                return;
            }
            if (bridge.IsModal || bridge.IsMinigameActive)
            { ClearCandidate(); return; }
            current = bridge.NearestWaitingVeteran;
            ui.choicePanel.SetActive(current != null);
            overhead.SetCandidate(current);
            if (current == null) return;
            ui.choiceText.text = $"{current.DisplayName}想和你搭話。\n要和對方聊聊嗎？\n[{talkKey}] 搭話　[{ignoreKey}] 婉拒";
            if (Pressed(keyboard, talkKey)) Talk();
            else if (Pressed(keyboard, ignoreKey)) Ignore();
        }

        private void Talk()
        {
            if (!ready || bridge == null || bridge.IsModal || bridge.IsMinigameActive || current == null) return;
            GymVeteranNPC selected = current; // Capture the owner once; nearby NPC changes never replace a speaker.
            if (!selected.BeginTalk()) return;
            inputGate.Consume(Time.frameCount);
            if (!overhead.ShowConversation(selected, NextFriendlyLine(selected), talkKey.ToString(), ignoreKey.ToString()))
            { selected.Dismiss(); return; }
            interactionToken = bridge.Anxiety != null ? bridge.Anxiety.AllocateDialogueToken() : 0L;
            speaker = selected; current = null;
            IsDialogueOpen = true;
            openingFrame = Time.frameCount;
            ui.choicePanel.SetActive(false);
            previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            bridge.RefreshInteractionLock();
        }
        private void Ignore()
        {
            if (IsDialogueOpen || bridge == null || bridge.IsPaused) return;
            inputGate.Consume(Time.frameCount);
            if (current != null) current.Dismiss();
            ClearCandidate();
        }
        private void Continue()
        {
            if (!IsDialogueOpen || bridge == null || bridge.IsPaused || Time.frameCount == openingFrame) return;
            if (overhead == null || !overhead.HasPresentedCurrentPage) return;
            inputGate.Consume(Time.frameCount);
            if (overhead != null && overhead.AdvancePage()) return;
            Finish();
        }
        private void Finish() { if (bridge != null && !bridge.IsPaused) Close(true); }
        public void Cancel() { Close(false); ClearCandidate(); }
        private void ClearCandidate()
        {
            if (ui != null && ui.choicePanel != null) ui.choicePanel.SetActive(false);
            current = null;
            if (overhead != null) overhead.SetCandidate(null);
        }
        private void Close(bool friendlyCompleted)
        {
            if (!IsDialogueOpen) return;
            GymVeteranNPC closingSpeaker = speaker;
            bool completed = friendlyCompleted && closingSpeaker != null && closingSpeaker.isActiveAndEnabled
                && overhead != null && overhead.Speaker == closingSpeaker && overhead.HasPresentedCurrentPage;
            long token = interactionToken; interactionToken = 0L;
            inputGate.Consume(Time.frameCount);
            IsDialogueOpen = false; speaker = null;
            ClearCandidate();
            if (overhead != null) overhead.HideConversation();
            if (ui != null && ui.dialoguePanel != null) ui.dialoguePanel.SetActive(false);
            if (closingSpeaker != null) closingSpeaker.Dismiss();
            if (completed) FriendlyDialogueCompleted?.Invoke(token);
            else if (bridge != null && bridge.Anxiety != null) bridge.Anxiety.CancelDialogueToken(token);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(previousSelection != null && previousSelection.activeInHierarchy ? previousSelection : null);
            previousSelection = null;
            if (bridge != null) bridge.RefreshInteractionLock();
        }
        private string NextFriendlyLine(GymVeteranNPC owner)
        {
            List<string> options = new List<string>();
            AddLines(owner.FriendlyDialogueLines);
            if (options.Count == 0 && bridge.Progress != null && bridge.Progress.CompletedCount > 0) AddLines(progressLines);
            if (options.Count == 0) AddLines(friendlyLines);
            if (options.Count > 1) options.RemoveAll(line => line == lastLine);
            lastLine = options.Count > 0 ? options[random.Next(options.Count)] : "不用急，慢慢來就好。";
            return lastLine.Replace("{completed}", (bridge.Progress != null ? bridge.Progress.CompletedCount : 0).ToString())
                .Replace("{total}", (bridge.Progress != null ? bridge.Progress.TotalCount : 5).ToString());
            void AddLines(IReadOnlyList<string> lines)
            {
                if (lines == null) return;
                foreach (string line in lines)
                    if (!string.IsNullOrWhiteSpace(line) && !options.Contains(line)) options.Add(line);
            }
        }
        private static bool Pressed(Keyboard keyboard, Key key) => keyboard != null && key != Key.None && keyboard[key].wasPressedThisFrame;
        private void Unsubscribe()
        {
            ready = false;
            if (ui == null) return;
            if (ui.talkButton != null) ui.talkButton.onClick.RemoveListener(Talk);
            if (ui.ignoreButton != null) ui.ignoreButton.onClick.RemoveListener(Ignore);
            if (ui.dialogueCloseButton != null) ui.dialogueCloseButton.onClick.RemoveListener(Continue);
        }
        private void OnDisable() { Cancel(); Unsubscribe(); }
        private void OnEnable() { if (Application.isPlaying && bridge != null && ui != null) Bind(bridge, ui); }
        private void UpgradeKeyBindings()
        {
            // Migrate the saved F/G pair without rewriting existing scenes or custom key choices.
            if (keyBindingVersion < 2 && talkKey == Key.F && ignoreKey == Key.G)
            { talkKey = Key.E; ignoreKey = Key.Q; }
            keyBindingVersion = 2;
            if (talkKey == Key.None || talkKey == Key.Escape) talkKey = Key.E;
            if (ignoreKey == Key.None || ignoreKey == Key.Escape || ignoreKey == talkKey)
                ignoreKey = talkKey != Key.Q ? Key.Q : Key.E;
        }
        private void OnValidate() { UpgradeKeyBindings(); }
    }
}
