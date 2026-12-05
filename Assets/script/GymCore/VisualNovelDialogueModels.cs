using System;
using System.Collections.Generic;

namespace FinalProject.Gym.Core
{
    public enum VisualNovelSpeaker { NPC, Player }
    public enum VisualNovelStage { Reading, Choosing, FriendlyReply, Declining, Reflecting, Relieving, ReadyToReturn, Returning, Closed }
    public enum VisualNovelAction { None, Reveal, PageChanged, TextChanged, Choices, CommitFriendly, Return }

    [Serializable]
    public sealed class VisualNovelDialogueEntry
    {
        public VisualNovelSpeaker speaker;
        public string expression = "neutral";
#if UNITY_5_3_OR_NEWER
        [UnityEngine.TextArea(2, 8)]
#endif
        public string text;
#if UNITY_5_3_OR_NEWER
        [UnityEngine.TextArea(1, 4), UnityEngine.Tooltip("Optional player response paired with this NPC line; overrides the asset's shared Friendly Reply.")]
#endif
        public string friendlyReply;
    }

    public static class VisualNovelDialogueContent
    {
        public static VisualNovelDialogueEntry[] DefaultEntries() => new[]
        {
            new VisualNovelDialogueEntry { expression = "friendly", text = "你的健身服很好看誒", friendlyReply = "謝謝你 我也喜歡你的健身服" },
            new VisualNovelDialogueEntry { expression = "friendly", text = "請問可以共用器材嗎？", friendlyReply = "好呀，可以一起用" },
            new VisualNovelDialogueEntry { expression = "friendly", text = "請問你還有幾組呢？我們可以一起用嗎？", friendlyReply = "好呀，可以一起用" }
        };

        // Select once when the gym creates the request. The copied NPC line and reply
        // travel together, so opening the scene or advancing text never draws again.
        public static VisualNovelDialogueEntry[] PrepareEntries(IReadOnlyList<VisualNovelDialogueEntry> content, bool randomize, Random random)
        {
            List<VisualNovelDialogueEntry> valid = new List<VisualNovelDialogueEntry>();
            if (content != null) foreach (VisualNovelDialogueEntry line in content)
                if (line != null && !string.IsNullOrWhiteSpace(line.text) && (!randomize || line.speaker == VisualNovelSpeaker.NPC))
                    valid.Add(new VisualNovelDialogueEntry { speaker = line.speaker, expression = line.expression,
                        text = line.text, friendlyReply = line.friendlyReply });
            if (valid.Count == 0) { valid.AddRange(DefaultEntries()); randomize = true; }
            return randomize ? new[] { valid[(random ?? new Random()).Next(valid.Count)] } : valid.ToArray();
        }
    }

    // No scene or rendering dependencies: state, read-before-commit and input fencing
    // can be tested independently of TMP and asynchronous scene loading.
    public sealed class VisualNovelDialogueModel
    {
        private readonly VisualNovelDialogueEntry[] entries;
        private readonly string friendlyReply, declineReply;
        private readonly float charactersPerSecond;
        private int pageFirst, pageEnd, pageCount = 1, lastInputFrame = -1, presentedFrame = -1;
        private float typingElapsed;
        private bool revealed;
        public VisualNovelStage Stage { get; private set; } = VisualNovelStage.Reading;
        public int EntryIndex { get; private set; }
        public int Page { get; private set; } = 1;
        public int VisibleCharacters => revealed ? pageEnd : Math.Min(pageEnd, pageFirst + (int)(typingElapsed * charactersPerSecond));
        public bool IsTyping => VisibleCharacters < pageEnd;
        public bool FriendlyCommitted { get; private set; }
        public VisualNovelSpeaker Speaker => Stage == VisualNovelStage.FriendlyReply ? VisualNovelSpeaker.Player
            : Stage == VisualNovelStage.Reading ? entries[EntryIndex].speaker : VisualNovelSpeaker.NPC;
        public string Expression => Stage == VisualNovelStage.Reading ? entries[EntryIndex].expression : "friendly";
        public string Text => Stage == VisualNovelStage.Reading ? entries[EntryIndex].text
            : Stage == VisualNovelStage.FriendlyReply ? friendlyReply
            : Stage == VisualNovelStage.Declining ? declineReply : string.Empty;
        public bool IsTextStage => Stage == VisualNovelStage.Reading || Stage == VisualNovelStage.FriendlyReply || Stage == VisualNovelStage.Declining;
        // TMP character-index range [first, end), emitted only by natural NPC typing.
        // Reveal/advance, player replies and reflection do not emit typing audio events.
        public event Action<int, int> NpcCharactersRevealed;

        public VisualNovelDialogueModel(IReadOnlyList<VisualNovelDialogueEntry> content, string reply, string decline, float speed)
        {
            List<VisualNovelDialogueEntry> valid = new List<VisualNovelDialogueEntry>();
            if (content != null) foreach (VisualNovelDialogueEntry line in content)
                if (line != null && !string.IsNullOrWhiteSpace(line.text)) valid.Add(new VisualNovelDialogueEntry
                { speaker = line.speaker, expression = line.expression ?? "neutral", text = line.text, friendlyReply = line.friendlyReply });
            if (valid.Count == 0) valid.Add(VisualNovelDialogueContent.DefaultEntries()[0]);
            else if (!valid.Exists(line => line.speaker == VisualNovelSpeaker.NPC))
                valid.Insert(0, VisualNovelDialogueContent.DefaultEntries()[0]);
            entries = valid.ToArray();
            string pairedReply = null;
            foreach (VisualNovelDialogueEntry line in entries)
                if (line.speaker == VisualNovelSpeaker.NPC) pairedReply = line.friendlyReply;
            friendlyReply = !string.IsNullOrWhiteSpace(pairedReply) ? pairedReply
                : string.IsNullOrWhiteSpace(reply) ? "謝謝你，我會加油的。" : reply;
            declineReply = string.IsNullOrWhiteSpace(decline) ? "沒問題，祝你訓練順利，我先去練了。" : decline;
            charactersPerSecond = float.IsNaN(speed) || float.IsInfinity(speed) ? 28f : Math.Max(1f, Math.Min(120f, speed));
            ResetPage();
        }
        public void ConfigurePage(int firstCharacter, int endExclusive, int totalPages)
        {
            pageCount = Math.Max(1, totalPages); Page = Math.Max(1, Math.Min(Page, pageCount));
            pageFirst = Math.Max(0, Math.Min(Text.Length, firstCharacter));
            pageEnd = Math.Max(pageFirst, Math.Min(Text.Length, endExclusive));
            typingElapsed = 0f; revealed = false; presentedFrame = -1;
        }
        public void MarkPresented(int frame) { if (presentedFrame < 0) presentedFrame = frame; }
        public void Tick(float seconds, bool paused)
        {
            if (seconds < 0f || float.IsNaN(seconds) || float.IsInfinity(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds));
            if (!paused && IsTextStage && presentedFrame >= 0)
            {
                int previous = VisibleCharacters;
                typingElapsed += seconds;
                int current = VisibleCharacters;
                if (Speaker == VisualNovelSpeaker.NPC && current > previous)
                    NpcCharactersRevealed?.Invoke(previous, current);
            }
        }
        private bool Consume(int frame)
        {
            if (lastInputFrame == frame || presentedFrame < 0 || frame <= presentedFrame) return false;
            lastInputFrame = frame; return true;
        }
        public VisualNovelAction Advance(int frame)
        {
            if (Stage == VisualNovelStage.ReadyToReturn && Consume(frame)) { Stage = VisualNovelStage.Returning; return VisualNovelAction.Return; }
            if (!IsTextStage || !Consume(frame)) return VisualNovelAction.None;
            if (IsTyping) { revealed = true; return VisualNovelAction.Reveal; }
            if (Page < pageCount) { Page++; presentedFrame = -1; return VisualNovelAction.PageChanged; }
            if (Stage == VisualNovelStage.Reading)
            {
                if (++EntryIndex < entries.Length) { ResetPage(); return VisualNovelAction.TextChanged; }
                EntryIndex = entries.Length - 1; Stage = VisualNovelStage.Choosing; presentedFrame = -1;
                return VisualNovelAction.Choices;
            }
            if (Stage == VisualNovelStage.FriendlyReply)
            { FriendlyCommitted = true; Stage = VisualNovelStage.Reflecting; return VisualNovelAction.CommitFriendly; }
            Stage = VisualNovelStage.Returning;
            return VisualNovelAction.Return;
        }
        public VisualNovelAction ChooseFriendly(int frame)
        {
            if (Stage != VisualNovelStage.Choosing || !Consume(frame)) return VisualNovelAction.None;
            Stage = VisualNovelStage.FriendlyReply; ResetPage(); return VisualNovelAction.TextChanged;
        }
        public VisualNovelAction Decline(int frame)
        {
            if ((Stage != VisualNovelStage.Reading && Stage != VisualNovelStage.Choosing && Stage != VisualNovelStage.FriendlyReply) || !Consume(frame))
                return VisualNovelAction.None;
            Stage = VisualNovelStage.Declining; ResetPage(); return VisualNovelAction.TextChanged;
        }
        public void ObserveReflection(AnxietyReflectionPhase phase)
        {
            if (!FriendlyCommitted || (Stage != VisualNovelStage.Reflecting && Stage != VisualNovelStage.Relieving)) return;
            if (phase == AnxietyReflectionPhase.Relieving) Stage = VisualNovelStage.Relieving;
            else if (phase == AnxietyReflectionPhase.Idle) { Stage = VisualNovelStage.ReadyToReturn; presentedFrame = -1; }
        }
        public void Close() { Stage = VisualNovelStage.Closed; }
        private void ResetPage()
        { Page = 1; pageFirst = 0; pageEnd = Text.Length; pageCount = 1; typingElapsed = 0f; revealed = false; presentedFrame = -1; }
    }
}
