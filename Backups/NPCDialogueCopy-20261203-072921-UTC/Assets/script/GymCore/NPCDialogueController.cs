using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FinalProject.Gym.Core
{
    [DefaultExecutionOrder(-50), DisallowMultipleComponent]
    public sealed class NPCDialogueController : MonoBehaviour
    {
        [SerializeField] private Key talkKey = Key.E;
        [SerializeField] private Key ignoreKey = Key.Q;
        [SerializeField, HideInInspector] private int keyBindingVersion;
        [SerializeField] private string dialogueScenePath = VisualNovelDialogueCoordinator.DefaultScenePath;
        [SerializeField, TextArea(1, 3)] private string[] friendlyLines =
        { "請問可以共用器材嗎？", "你的健身服很好看耶！", "請問您還有幾組呢？可以一起用嗎！" };
        [SerializeField, TextArea(1, 3)] private string[] progressLines =
        { "你剛剛做了 {completed}/{total} 項訓練了，好厲害！", "好像第一次看到你，要記得休息、多喝水喔", "可以跟你要健身服的連結嗎？好好看"};
        private GymGameBridge bridge;
        private GymCoreUI ui;
        private NPCOverheadDialogueView overhead;
        private GymVeteranNPC current, speaker;
        private long interactionToken;
        private string lastLine;
        private readonly NPCInteractionInputGate inputGate = new NPCInteractionInputGate();
        private readonly System.Random random = new System.Random();
        private bool ready;
        public bool IsDialogueOpen { get; private set; }
        public GymVeteranNPC CurrentSpeaker => speaker;
        public event System.Action<long> FriendlyDialogueCompleted;
        public bool ConsumesEquipmentInteraction => isActiveAndEnabled && ready && bridge != null
            && inputGate.ReservesEquipment(Time.frameCount, IsDialogueOpen || bridge.IsDialogueOpen,
                ui != null && ui.isActiveAndEnabled && (talkKey == Key.E || ignoreKey == Key.E)
                    && !bridge.IsModal && !bridge.IsMinigameActive && bridge.NearestWaitingVeteran != null);

        public void Bind(GymGameBridge context, GymCoreUI view)
        {
            Cancel(); Unsubscribe(); UpgradeKeyBindings();
            bridge = context; ui = view; overhead = ui != null ? ui.overheadDialogue : null;
            if (ui == null || ui.talkButton == null || ui.ignoreButton == null || ui.choicePanel == null || ui.choiceText == null)
            { Debug.LogWarning("NPC invitation UI needs Choice Panel/Text and Talk/Ignore buttons on the existing GymCoreCanvas.", this); return; }
            ui.talkButton.onClick.AddListener(Talk); ui.ignoreButton.onClick.AddListener(Ignore);
            ready = true;
            TMPro.TMP_Text talkLabel = ui.talkButton.GetComponentInChildren<TMPro.TMP_Text>();
            TMPro.TMP_Text ignoreLabel = ui.ignoreButton.GetComponentInChildren<TMPro.TMP_Text>();
            if (talkLabel != null) talkLabel.text = $"搭話 [{talkKey}]";
            if (ignoreLabel != null) ignoreLabel.text = $"婉拒 [{ignoreKey}]";
        }
        private void Update()
        {
            if (!ready || bridge == null || !bridge.isActiveAndEnabled || ui == null || IsDialogueOpen) return;
            if (!ui.isActiveAndEnabled || bridge.IsModal || bridge.IsMinigameActive) { ClearCandidate(); return; }
            current = bridge.NearestWaitingVeteran;
            ui.choicePanel.SetActive(current != null);
            if (overhead != null) overhead.SetCandidate(current);
            if (current == null) return;
            ui.choiceText.text = $"{current.DisplayName}想和你搭話。\n要和對方聊聊嗎？\n[{talkKey}] 搭話　[{ignoreKey}] 婉拒";
            Keyboard keyboard = Keyboard.current;
            if (Pressed(keyboard, talkKey)) Talk();
            else if (Pressed(keyboard, ignoreKey)) Ignore();
        }
        private void Talk()
        {
            if (!ready || bridge == null || bridge.IsModal || bridge.IsMinigameActive || current == null || !current.BeginTalk()) return;
            speaker = current; IsDialogueOpen = true;
            inputGate.Consume(Time.frameCount);
            interactionToken = bridge.Anxiety != null ? bridge.Anxiety.AllocateDialogueToken() : 0L;
            VisualNovelDialogueData data = speaker.VisualNovelDialogue;
            List<VisualNovelDialogueEntry> entries = new List<VisualNovelDialogueEntry>();
            if (data != null && data.entries != null) foreach (VisualNovelDialogueEntry line in data.entries)
                if (line != null && !string.IsNullOrWhiteSpace(line.text)) entries.Add(new VisualNovelDialogueEntry
                { speaker = line.speaker, expression = line.expression, text = Expand(line.text) });
            if (entries.Count == 0) entries.Add(new VisualNovelDialogueEntry { text = NextFriendlyLine(speaker) });
            VisualNovelDialogueRequest request = new VisualNovelDialogueRequest
            {
                owner = this, bridge = bridge, npc = speaker, npcName = speaker.DisplayName,
                playerName = bridge.Player != null ? bridge.Player.playerName : "我", data = data,
                entries = entries.ToArray(), scenePath = dialogueScenePath
            };
            ClearCandidate();
            VisualNovelDialogueCoordinator coordinator = VisualNovelDialogueCoordinator.EnsureOn(bridge.Game);
            if (!coordinator.TryBegin(request)) EndSceneDialogue();
        }
        internal bool CommitSceneFriendlyDialogue()
        {
            if (!IsDialogueOpen || interactionToken <= 0L || speaker == null || !speaker.isActiveAndEnabled || bridge == null || bridge.Anxiety == null) return false;
            int before = bridge.Anxiety.SuccessfulExchanges;
            FriendlyDialogueCompleted?.Invoke(interactionToken);
            bool accepted = bridge.Anxiety.SuccessfulExchanges == before + 1;
            if (accepted) interactionToken = 0L;
            return accepted;
        }
        public void EndSceneDialogue()
        {
            if (!IsDialogueOpen) return;
            inputGate.Consume(Time.frameCount); IsDialogueOpen = false;
            if (bridge != null && bridge.Anxiety != null) bridge.Anxiety.CancelDialogueToken(interactionToken);
            interactionToken = 0L;
            if (speaker != null) speaker.Dismiss();
            speaker = null; ClearCandidate();
            if (overhead != null) overhead.HideConversation();
            if (bridge != null && bridge.isActiveAndEnabled) bridge.RefreshInteractionLock();
        }
        private void Ignore()
        {
            if (IsDialogueOpen || bridge == null || bridge.IsPaused) return;
            inputGate.Consume(Time.frameCount);
            if (current != null) current.Dismiss();
            ClearCandidate();
        }
        public void Cancel()
        {
            VisualNovelDialogueCoordinator coordinator = VisualNovelDialogueCoordinator.Current;
            if (coordinator != null && coordinator.IsBusy) coordinator.CancelFor(this);
            else EndSceneDialogue();
            ClearCandidate();
        }
        private void ClearCandidate()
        {
            current = null;
            if (ui != null && ui.choicePanel != null) ui.choicePanel.SetActive(false);
            if (overhead != null) overhead.SetCandidate(null);
        }
        private string Expand(string line) => line.Replace("{completed}", (bridge.Progress != null ? bridge.Progress.CompletedCount : 0).ToString())
            .Replace("{total}", (bridge.Progress != null ? bridge.Progress.TotalCount : 5).ToString());
        private string NextFriendlyLine(GymVeteranNPC owner)
        {
            List<string> options = new List<string>();
            AddLines(owner.FriendlyDialogueLines);
            if (options.Count == 0 && bridge.Progress != null && bridge.Progress.CompletedCount > 0) AddLines(progressLines);
            if (options.Count == 0) AddLines(friendlyLines);
            if (options.Count > 1) options.RemoveAll(line => line == lastLine);
            lastLine = options.Count > 0 ? options[random.Next(options.Count)] : "不用急，慢慢來就好。";
            return Expand(lastLine);
            void AddLines(IReadOnlyList<string> lines)
            {
                if (lines == null) return;
                foreach (string line in lines) if (!string.IsNullOrWhiteSpace(line) && !options.Contains(line)) options.Add(line);
            }
        }
        private static bool Pressed(Keyboard keyboard, Key key) => keyboard != null && key != Key.None && keyboard[key].wasPressedThisFrame;
        private void Unsubscribe()
        {
            ready = false;
            if (ui == null) return;
            if (ui.talkButton != null) ui.talkButton.onClick.RemoveListener(Talk);
            if (ui.ignoreButton != null) ui.ignoreButton.onClick.RemoveListener(Ignore);
        }
        private void OnDisable() { Cancel(); Unsubscribe(); }
        private void OnEnable() { if (Application.isPlaying && bridge != null && ui != null) Bind(bridge, ui); }
        private void UpgradeKeyBindings()
        {
            if (keyBindingVersion < 2 && talkKey == Key.F && ignoreKey == Key.G) { talkKey = Key.E; ignoreKey = Key.Q; }
            keyBindingVersion = 2;
            if (talkKey == Key.None || talkKey == Key.Escape) talkKey = Key.E;
            if (ignoreKey == Key.None || ignoreKey == Key.Escape || ignoreKey == talkKey) ignoreKey = talkKey != Key.Q ? Key.Q : Key.E;
        }
        private void OnValidate() { UpgradeKeyBindings(); }
    }
}
