using System;
using FinalProject.Gym.Core;

// Pure integration tests. Native scene loading, sprites and UI geometry are
// checked separately by the Editor check and the documented Play-mode flow.
public static class VisualNovelDialogueTests
{
    private static int checks, frame;
    private static VisualNovelDialogueModel New(string text = "一起慢慢練習吧。", float speed = 28f)
        => new VisualNovelDialogueModel(new[] { new VisualNovelDialogueEntry { text = text } }, "謝謝你的鼓勵。", "沒問題，祝你訓練順利。", speed);
    public static int Main()
    {
        try
        {
            PresentedFramesAndDuplicateInput();
            PaginationAndResize();
            WorkoutAndThreeExchangeFlow();
            DeclinesNeverCommit();
            MissingDataAndRequestSnapshot();
            RandomDialogueKeepsItsPairedReply();
            PauseAndTypewriter();
            InputStressAndCancellation();
            Console.WriteLine($"PASS: {checks} assertions across 8 visual-novel scenarios (no Unity Game View).");
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
    private static void PresentedFramesAndDuplicateInput()
    {
        VisualNovelDialogueModel m = New();
        m.Tick(100f, false);
        Check(m.VisibleCharacters == 0 && m.Advance(1) == VisualNovelAction.None, "A load-time E cannot read an unpresented page.");
        m.MarkPresented(2);
        Check(m.Advance(2) == VisualNovelAction.None, "A page needs at least one presented frame.");
        Check(m.Advance(3) == VisualNovelAction.Reveal, "First E only reveals the current page.");
        Check(m.Advance(3) == VisualNovelAction.None && m.Decline(3) == VisualNovelAction.None, "Mouse, keyboard and UI submit share the same frame fence.");
        Check(m.Advance(4) == VisualNovelAction.Choices && !m.FriendlyCommitted, "Reading the NPC line opens choices without completing the exchange.");
        Check(m.ChooseFriendly(5) == VisualNovelAction.None, "An unseen choice cannot be selected by a queued input.");
        m.MarkPresented(5);
        Check(m.ChooseFriendly(5) == VisualNovelAction.None && m.ChooseFriendly(6) == VisualNovelAction.TextChanged, "Choosing requires a newly presented frame.");
        Check(m.Speaker == VisualNovelSpeaker.Player && !m.FriendlyCommitted, "Selecting friendly begins the player's reply without rewarding it.");
        Check(m.Advance(7) == VisualNovelAction.None, "The player reply must also be presented.");
        m.MarkPresented(7);
        Check(m.Advance(8) == VisualNovelAction.Reveal && !m.FriendlyCommitted, "Revealing the reply still grants no reward.");
        Check(m.Advance(9) == VisualNovelAction.CommitFriendly && m.FriendlyCommitted, "Only the last read reply commits once.");
        Check(m.Advance(9) == VisualNovelAction.None && m.Advance(10) == VisualNovelAction.None && m.Decline(11) == VisualNovelAction.None,
            "Further input cannot skip reflection, decline after completion or commit twice.");
    }
    private static void PaginationAndResize()
    {
        VisualNovelDialogueModel m = New("abcdefghijklmnopqrstuvwx");
        m.ConfigurePage(0, 8, 3);
        Check(Read(m) == VisualNovelAction.PageChanged && m.Page == 2, "Overflow text advances a page rather than completing early.");
        Check(m.Advance(++frame) == VisualNovelAction.None, "The next page cannot be advanced before TMP lays it out.");
        m.ConfigurePage(8, 16, 3);
        Check(m.VisibleCharacters == 8 && Read(m) == VisualNovelAction.PageChanged && m.Page == 3, "Each page starts hidden after its first character index.");
        m.ConfigurePage(0, 24, 1); // A wider safe area collapses the same text to one page.
        Check(m.Page == 1 && Read(m) == VisualNovelAction.Choices, "A resize safely clamps the displayed page to the new page count.");
        VisualNovelDialogueEntry[] lines = { new VisualNovelDialogueEntry { text = "第一句" }, new VisualNovelDialogueEntry { text = "第二句", expression = "happy" } };
        m = new VisualNovelDialogueModel(lines, null, null, 28f);
        Check(Read(m) == VisualNovelAction.TextChanged && m.EntryIndex == 1 && m.Expression == "happy", "Multiple NPC entries retain content and expressions.");
        Check(Read(m) == VisualNovelAction.Choices, "Choices wait until all NPC entries have been read.");
        m = New(); m.ConfigurePage(-100, 10000, 0);
        Check(Read(m) == VisualNovelAction.Choices, "Malformed page boundaries are clamped without exceptions.");
    }
    private static void WorkoutAndThreeExchangeFlow()
    {
        GymProgressModel progress = new GymProgressModel(GymStationDefinition.Defaults());
        VeteranApproachModel npc = new VeteranApproachModel(new VeteranApproachSettings());
        npc.Tick(1f, 1f, 0f, false, NPCWorkoutGate.IsUnlocked(progress.CompletedCount));
        Check(npc.State == VeteranState.Wandering, "The opening gym has no NPC invitation.");
        progress.CompleteStation("Squat");
        npc.Tick(0.02f, 1f, 0f, false, NPCWorkoutGate.IsUnlocked(progress.CompletedCount));
        npc.Tick(0.65f, 1f, 0f, false); npc.Tick(0.02f, 1f, 0f, false);
        Check(npc.State == VeteranState.Waiting && npc.BeginTalk(), "One completed original station enables an accepted invitation.");
        AnxietyModel anxiety = new AnxietyModel(new AnxietySettings()); anxiety.SetValue(80f);
        AnxietyReflectionModel reflection = new AnxietyReflectionModel(new AnxietyReflectionSettings
        { charactersPerSecond = 0f, minimumLineSeconds = 0.5f, holdAfterTypingSeconds = 0.5f, reliefSeconds = 3f });
        float[] reductions = { 25f, 20f, 10f };
        for (int exchange = 0; exchange < 3; exchange++)
        {
            VisualNovelDialogueModel m = New(exchange == 0 ? "NPC A 的鼓勵" : "另一場交流的鼓勵");
            float held = anxiety.Value;
            Check(Read(m) == VisualNovelAction.Choices, "The initiating NPC's text precedes the reply.");
            ChooseFriendly(m);
            Check(reflection.SuccessfulExchanges == exchange && !m.FriendlyCommitted, "Invitation and friendly choice alone never increment the global count.");
            Check(Read(m) == VisualNovelAction.CommitFriendly && reflection.CompleteDialogue(exchange + 1), "A fully read reply produces one unique completion event.");
            Check(!reflection.CompleteDialogue(exchange + 1) && reflection.SuccessfulExchanges == exchange + 1, "Repeated scene callbacks cannot grant a second reward.");
            Near(anxiety.Value, held, "No immediate deduction on completion");
            m.ObserveReflection(reflection.Phase);
            Check(m.Stage == VisualNovelStage.Reflecting, "The visual-novel scene stays open for reflection.");
            foreach (string line in new[] { "好像也沒那麼恐怖" })
            {
                Check(reflection.CurrentLine == line, "All exchange counts use the newly requested reflection before relief.");
                Near(reflection.Tick(100f, false, false), 0f, "A hidden or absent reflection presenter consumes no reading time");
                Check(reflection.CurrentLine == line, "Hidden text cannot silently skip to the next thought.");
                Near(reflection.Tick(100f, true, true), 0f, "Paused reflection retains anxiety");
                Check(m.Advance(++frame) == VisualNovelAction.None && m.Decline(++frame) == VisualNovelAction.None, "E/Q cannot skip the ordered inner thoughts.");
                Near(reflection.Tick(0.5f, false, true), 0f, "The full thought is read before any reduction");
                Near(anxiety.Value, held, "Anxiety remains held throughout the reading phase");
            }
            Check(reflection.Phase == AnxietyReflectionPhase.Relieving, "Relief starts only after the final reflection line.");
            m.ObserveReflection(reflection.Phase);
            Check(m.Stage == VisualNovelStage.Relieving && m.Advance(++frame) == VisualNovelAction.None, "Returning waits for gradual relief to finish.");
            for (int step = 0; step < 100 && reflection.IsBusy; step++)
            {
                float amount = reflection.Tick(0.1f, false, false);
                Check(amount >= 0f && amount < 2f, "The anxiety reduction is gradual, never one instant deduction.");
                anxiety.SetValue(anxiety.Value - amount); m.ObserveReflection(reflection.Phase);
            }
            Near(anxiety.Value, held - reductions[exchange], "Each exchange applies its configured total relief exactly once");
            Check(m.Stage == VisualNovelStage.ReadyToReturn && progress.CompletedCount == 1, "Station completion survives the entire conversation flow.");
            m.MarkPresented(++frame);
            Check(m.Advance(frame) == VisualNovelAction.None && m.Advance(++frame) == VisualNovelAction.Return, "Returning uses its own presented frame.");
            NPCInteractionInputGate gate = new NPCInteractionInputGate(); gate.Consume(frame);
            Check(gate.ReservesEquipment(frame, false, false), "The return key cannot also open gym equipment.");
        }
        npc.Dismiss();
        Check(npc.State == VeteranState.Leaving, "Returning dismisses the original NPC through its existing FSM.");
        Check(!npc.BeginTalk(), "A leaving NPC cannot immediately reopen DialogueScene.");
    }
    private static void DeclinesNeverCommit()
    {
        for (int scenario = 0; scenario < 3; scenario++)
        {
            VisualNovelDialogueModel m = New();
            if (scenario > 0) { Read(m); if (scenario == 2) ChooseFriendly(m); }
            m.MarkPresented(++frame);
            Check(m.Decline(++frame) == VisualNovelAction.TextChanged && m.Stage == VisualNovelStage.Declining,
                "Q can politely decline before completion, including after selecting but not finishing a friendly reply.");
            Check(m.Text.Contains("祝你訓練順利") && !m.FriendlyCommitted, "Decline has a polite NPC response without success.");
            Check(m.Advance(++frame) == VisualNovelAction.None, "The polite response cannot vanish before being presented.");
            Check(Read(m) == VisualNovelAction.Return && !m.FriendlyCommitted, "Only reading the decline returns to the gym; no reflection or reward is committed.");
            Check(m.ChooseFriendly(++frame) == VisualNovelAction.None, "A returning declined scene cannot accept late friendly input.");
        }
    }
    private static void MissingDataAndRequestSnapshot()
    {
        VisualNovelDialogueModel m = new VisualNovelDialogueModel(null, null, null, float.NaN);
        Check(!string.IsNullOrWhiteSpace(m.Text) && Read(m) == VisualNovelAction.Choices, "Missing text and speed get usable safe defaults.");
        ChooseFriendly(m); Check(!string.IsNullOrWhiteSpace(m.Text), "A missing friendly reply remains readable.");
        VisualNovelDialogueEntry entry = new VisualNovelDialogueEntry { text = "原 NPC 的句子", expression = "happy" };
        m = new VisualNovelDialogueModel(new[] { null, new VisualNovelDialogueEntry { text = " " }, entry }, null, null, 28f);
        entry.text = "另一位 NPC"; entry.expression = "angry";
        Check(m.Text == "原 NPC 的句子" && m.Expression == "happy", "Changing an authoring asset cannot replace the in-flight request's content.");
        m = new VisualNovelDialogueModel(new[] { new VisualNovelDialogueEntry { speaker = VisualNovelSpeaker.Player, text = "只有玩家的內容" } }, null, null, 28f);
        Check(m.Speaker == VisualNovelSpeaker.NPC && Read(m) == VisualNovelAction.TextChanged && m.Speaker == VisualNovelSpeaker.Player,
            "A player-only asset receives a safe NPC opening rather than falsely completing an unread NPC exchange.");
    }
    private sealed class FixedSelectionRandom : Random
    {
        private readonly int index;
        public int Calls { get; private set; }
        public FixedSelectionRandom(int selected) { index = selected; }
        public override int Next(int maximum) { Calls++; return index % maximum; }
    }
    private static void RandomDialogueKeepsItsPairedReply()
    {
        string[] prompts = { "你的健身服很好看誒", "請問可以共用器材嗎？", "請問你還有幾組呢？我們可以一起用嗎？" };
        string[] replies = { "謝謝你 我也喜歡你的健身服", "好呀，可以一起用", "好呀，可以一起用" };
        VisualNovelDialogueEntry[] defaults = VisualNovelDialogueContent.DefaultEntries();
        Check(defaults.Length == 3, "The random pool contains exactly the requested three NPC lines.");
        for (int i = 0; i < 3; i++)
        {
            FixedSelectionRandom random = new FixedSelectionRandom(i);
            VisualNovelDialogueEntry[] selected = VisualNovelDialogueContent.PrepareEntries(defaults, true, random);
            Check(selected.Length == 1 && selected[0].text == prompts[i], "Each random branch shows only its selected NPC line.");
            Check(selected[0].friendlyReply == replies[i], "The clothing and both equipment prompts have their required player responses.");
            VisualNovelDialogueModel m = new VisualNovelDialogueModel(selected, "unrelated shared fallback", null, 28f);
            selected[0].text = "後來改動的資產內容"; selected[0].friendlyReply = "另一個回覆";
            Check(m.Text == prompts[i] && Read(m) == VisualNovelAction.Choices, "The selected dialogue is snapshotted through scene entry.");
            ChooseFriendly(m);
            Check(m.Text == replies[i] && !m.FriendlyCommitted, "The selected reply overrides the shared fallback and must still be read.");
            Check(Read(m) == VisualNovelAction.CommitFriendly && random.Calls == 1, "Revealing, choosing and advancing never draw another NPC line or reply.");
        }
        Check(defaults[0].text == prompts[0] && defaults[0].friendlyReply == replies[0], "Snapshot edits cannot mutate the reusable dialogue pool.");
        VisualNovelDialogueEntry[] fallback = VisualNovelDialogueContent.PrepareEntries(null, false, new FixedSelectionRandom(2));
        Check(fallback.Length == 1 && fallback[0].text == prompts[2] && fallback[0].friendlyReply == replies[2], "Unassigned NPCs use the same paired random pool.");
        fallback = VisualNovelDialogueContent.PrepareEntries(new[] { null, new VisualNovelDialogueEntry { text = " " },
            new VisualNovelDialogueEntry { speaker = VisualNovelSpeaker.Player, text = "玩家句子" } }, true, new FixedSelectionRandom(0));
        Check(fallback.Length == 1 && fallback[0].text == prompts[0], "Invalid or player-only random data falls back to an NPC prompt.");
        VisualNovelDialogueEntry[] sequence = VisualNovelDialogueContent.PrepareEntries(defaults, false, new FixedSelectionRandom(0));
        Check(sequence.Length == 3, "Assets without random mode keep their existing sequential dialogue behavior.");
        VisualNovelDialogueModel custom = new VisualNovelDialogueModel(new[] { new VisualNovelDialogueEntry { text = "自訂 NPC 台詞" } }, "自訂共用回覆", null, 28f);
        Read(custom); ChooseFriendly(custom);
        Check(custom.Text == "自訂共用回覆", "Unpaired custom dialogue retains the asset's shared friendly reply.");
    }
    private static void PauseAndTypewriter()
    {
        VisualNovelDialogueModel m = New("abcdefghij", 2f); m.MarkPresented(++frame);
        m.Tick(1f, false); Check(m.VisibleCharacters == 2, "Typewriter speed follows elapsed visible time.");
        m.Tick(100f, true); Check(m.VisibleCharacters == 2, "Pause preserves typewriter progress.");
        m.Tick(4f, false); Check(!m.IsTyping && m.Advance(++frame) == VisualNovelAction.Choices, "Naturally completed text needs one advance to reach choices.");
        bool threw = false; try { m.Tick(float.NaN, false); } catch (ArgumentOutOfRangeException) { threw = true; }
        Check(threw, "Invalid time deltas cannot corrupt progress.");
        m = New("abcdef", float.PositiveInfinity); m.MarkPresented(++frame); m.Tick(1f, false);
        Check(!m.IsTyping, "An invalid serialized typing speed uses the bounded default.");
    }
    private static void InputStressAndCancellation()
    {
        for (int seed = 0; seed < 10; seed++)
        {
            Random random = new Random(seed);
            VisualNovelDialogueModel m = New(); int commits = 0;
            for (int step = 0; step < 150; step++)
            {
                int currentFrame = ++frame;
                if (random.Next(4) != 0) m.MarkPresented(currentFrame - 1);
                m.Tick(0.01f, false);
                VisualNovelAction action = random.Next(3) == 0 ? m.Decline(currentFrame)
                    : random.Next(2) == 0 ? m.ChooseFriendly(currentFrame) : m.Advance(currentFrame);
                if (action == VisualNovelAction.CommitFriendly) commits++;
                Check((action == VisualNovelAction.None || m.Advance(currentFrame) == VisualNovelAction.None) && commits <= 1,
                    "Mixed rapid input remains idempotent per frame and exchange.");
            }
            m.Close();
            Check(m.Stage == VisualNovelStage.Closed && m.Advance(++frame) == VisualNovelAction.None && m.Decline(++frame) == VisualNovelAction.None,
                "An interrupted or unloaded scene cannot accept late inputs.");
        }
    }
    private static void ChooseFriendly(VisualNovelDialogueModel m)
    { m.MarkPresented(++frame); Check(m.ChooseFriendly(++frame) == VisualNovelAction.TextChanged, "Choose friendly after the choices have been presented."); }
    private static VisualNovelAction Read(VisualNovelDialogueModel m)
    {
        m.MarkPresented(++frame);
        VisualNovelAction first = m.Advance(++frame);
        return first == VisualNovelAction.Reveal ? m.Advance(++frame) : first;
    }
    private static void Near(float actual, float expected, string message) => Check(Math.Abs(actual - expected) < 0.002f, message + $": {actual} != {expected}");
    private static void Check(bool condition, string message) { checks++; if (!condition) throw new InvalidOperationException(message); }
}
