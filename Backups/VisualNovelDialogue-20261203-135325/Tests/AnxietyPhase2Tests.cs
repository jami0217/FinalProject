using System;
using FinalProject.Gym.Core;
using FinalProject.Gym.Squat;

public static class AnxietyPhase2Tests
{
    private static int checks;
    private static AnxietyReflectionSettings Fast() => new AnxietyReflectionSettings
    { charactersPerSecond = 0f, minimumLineSeconds = 0.5f, holdAfterTypingSeconds = 0.5f, reliefSeconds = 3f };
    public static int Main()
    {
        try
        {
            OneNPCAndOneSquatFlow();
            PauseMissingPresenterAndDuplicateCompletion();
            SecondAndLaterExchanges();
            TypewriterAndQueuedExchanges();
            DifficultyBoundsAndWinningAtMaximumAnxiety();
            NormalizeAndReset();
            Console.WriteLine($"PASS: {checks} assertions across 6 phase-two scenarios (one NPC + one Squat model flow included; no Game View).");
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
    private static void OneNPCAndOneSquatFlow()
    {
        GymProgressModel progress = new GymProgressModel(GymStationDefinition.Defaults());
        VeteranApproachModel npc = new VeteranApproachModel(new VeteranApproachSettings());
        npc.Tick(1f, 1f, 0f, false, NPCWorkoutGate.IsUnlocked(progress.CompletedCount));
        Check(npc.State == VeteranState.Wandering, "The first workout still precedes NPC invitations.");
        progress.CompleteStation("Squat");
        npc.Tick(0.02f, 1f, 0f, false, NPCWorkoutGate.IsUnlocked(progress.CompletedCount));
        npc.Tick(0.65f, 1f, 0f, false); npc.Tick(0.02f, 1f, 0f, false);
        Check(npc.State == VeteranState.Waiting && npc.BeginTalk(), "An eligible NPC waits for player acceptance.");
        AnxietyModel anxiety = new AnxietyModel(new AnxietySettings()); anxiety.SetValue(80f);
        AnxietyReflectionModel reflection = new AnxietyReflectionModel(Fast());
        Check(reflection.SuccessfulExchanges == 0, "Accepting alone must not count as friendly completion.");
        npc.Dismiss(); // Controller reports completion only after the last friendly page was shown.
        Check(reflection.CompleteDialogue(1), "The completed friendly exchange creates one reflection.");
        Near(anxiety.Value, 80f, "No instant friendly relief");
        Check(reflection.CurrentLine == "他剛剛是在幫我加油嗎？", "First reflection has the requested first line.");
        Near(reflection.Tick(0.5f, false, true), 0f, "First line does not lower anxiety");
        Check(reflection.CurrentLine == "原來不是來嘲笑我的嗎？", "First reflection has the requested second line.");
        Near(reflection.Tick(0.5f, false, true), 0f, "The last reading step also retains anxiety");
        Check(reflection.Phase == AnxietyReflectionPhase.Relieving && npc.State == VeteranState.Leaving,
            "NPC leaves before smooth relief, and does not block the player.");
        for (int i = 0; i < 300; i++)
        {
            float before = anxiety.Value;
            anxiety.SetValue(anxiety.Value - reflection.Tick(0.01f, false, false));
            Check(anxiety.Value <= before && before - anxiety.Value < 0.2f, "Relief is gradual and monotonic.");
        }
        while (reflection.IsBusy) anxiety.SetValue(anxiety.Value - reflection.Tick(0.001f, false, false));
        Near(anxiety.Value, 55f, "First reflection reduces exactly 25 over its relief period");
        AnxietyGameplayModifiers beforeModifiers = new AnxietyGameplayModifiers(80f, null);
        AnxietyGameplayModifiers afterModifiers = new AnxietyGameplayModifiers(anxiety.Value, null);
        Check(afterModifiers.ShakeIntensity < beforeModifiers.ShakeIntensity
            && afterModifiers.PointerSpeedMultiplier < beforeModifiers.PointerSpeedMultiplier
            && afterModifiers.TimingWindowMultiplier > beforeModifiers.TimingWindowMultiplier,
            "The shared visual and Squat difficulty parameters ease with the same anxiety value.");
        SquatGameModel squat = new SquatGameModel(new SquatGameSettings(), new Random(9));
        squat.Begin(); squat.SetDifficulty(afterModifiers.PointerSpeedMultiplier, afterModifiers.TimingWindowMultiplier);
        Win(squat);
        Check(squat.CompletedReps == 5, "The original five-rep Squat goal is retained.");
    }
    private static void PauseMissingPresenterAndDuplicateCompletion()
    {
        AnxietyReflectionModel m = new AnxietyReflectionModel(Fast());
        Check(m.CompleteDialogue(7) && !m.CompleteDialogue(7), "Rapid repeat completion is counted once.");
        Check(m.SuccessfulExchanges == 1, "Deduplication preserves global exchange count.");
        string line = m.CurrentLine;
        for (int i = 0; i < 50; i++) Near(m.Tick(1f, false, false), 0f, "Absent/inactive/unloaded UI cannot consume a thought");
        Check(m.CurrentLine == line, "A scene switch preserves the pending thought.");
        Near(m.Tick(20f, true, true), 0f, "Pause never consumes a reading step");
        m.Tick(0.5f, false, true); m.Tick(0.5f, false, true);
        Near(m.Tick(1f, false, false), 25f * (7f / 27f), "Smoothstep relief begins after reading");
        Near(m.Tick(100f, true, false), 0f, "Paused relief preserves its exact remaining amount");
        float remaining = m.Tick(2f, false, false);
        Near(remaining, 25f * (20f / 27f), "Resumed relief applies only the remaining amount");
        Check(!m.IsBusy && !m.CompleteDialogue(7), "Finishing or reloading UI cannot grant relief twice.");
    }
    private static void SecondAndLaterExchanges()
    {
        AnxietyReflectionModel m = new AnxietyReflectionModel(Fast());
        m.CompleteDialogue(1); Near(Drain(m), 25f, "First amount");
        m.CompleteDialogue(2);
        Check(m.CurrentLine == "其實好像也沒想像中可怕。", "Second exchange uses a different growth reflection.");
        Near(Drain(m), 20f, "Second amount");
        string last = null;
        for (long id = 3; id < 15; id++)
        {
            m.CompleteDialogue(id);
            Check(last != m.CurrentLine, "Later positive reflections do not repeat consecutively.");
            last = m.CurrentLine;
            Near(Drain(m), 10f, "Later exchanges use smaller relief");
        }
    }
    private static void TypewriterAndQueuedExchanges()
    {
        AnxietyReflectionSettings settings = Fast(); settings.charactersPerSecond = 2f;
        AnxietyReflectionModel m = new AnxietyReflectionModel(settings);
        m.CompleteDialogue(1); m.Tick(1f, false, true);
        Check(m.VisibleCharacters == 2, "Text speed is configurable.");
        m.Tick(100f, true, true);
        Check(m.VisibleCharacters == 2, "Pause preserves typewriter position.");
        m.CompleteDialogue(2);
        Check(m.SuccessfulExchanges == 2 && m.CurrentLine == settings.firstThoughts[0], "A later event cannot replace an active reflection.");
        Near(Drain(m), 45f, "Queued exchanges retain both exact relief amounts");
        m.CompleteDialogue(3);
        AnxietyModel anxiety = new AnxietyModel(null); anxiety.SetValue(3f);
        anxiety.SetValue(anxiety.Value - Drain(m));
        Near(anxiety.Value, 0f, "Relief at low anxiety clamps safely to zero");
    }
    private static void DifficultyBoundsAndWinningAtMaximumAnxiety()
    {
        for (int value = 0; value <= 100; value++)
        {
            AnxietyGameplayModifiers modifiers = new AnxietyGameplayModifiers(value, null);
            Check(modifiers.ShakeIntensity >= 0f && modifiers.ShakeIntensity <= 1f
                && modifiers.PointerSpeedMultiplier >= 1f && modifiers.PointerSpeedMultiplier <= 1.5f
                && modifiers.TimingWindowMultiplier >= 0.65f && modifiers.TimingWindowMultiplier <= 1f
                && modifiers.StaminaDrainMultiplier <= 1.1f, "Gameplay modifiers stay within fair limits.");
        }
        AnxietyGameplayModifiers high = new AnxietyGameplayModifiers(100f, null);
        for (int seed = 0; seed < 20; seed++)
        {
            SquatGameModel squat = new SquatGameModel(new SquatGameSettings(), new Random(seed));
            squat.Begin();
            float width = squat.PerfectEnd - squat.PerfectStart;
            squat.SetDifficulty(high.PointerSpeedMultiplier, high.TimingWindowMultiplier);
            Check(squat.PerfectEnd - squat.PerfectStart < width, "High anxiety narrows the displayed perfect region.");
            for (int i = 0; i < 50; i++) squat.SetDifficulty(high.PointerSpeedMultiplier, high.TimingWindowMultiplier);
            Near(squat.PerfectEnd - squat.PerfectStart, width * high.TimingWindowMultiplier, "Repeated updates do not compound region shrinkage");
            Win(squat);
        }
    }
    private static void NormalizeAndReset()
    {
        AnxietySettings legacy = new AnxietySettings { tenseThreshold = 30f, highThreshold = 60f };
        AnxietySettings settings = legacy.NormalizedCopy();
        Check(settings.tenseThreshold == 25f && settings.anxiousThreshold == 50f && settings.highThreshold == 75f,
            "Saved phase-one defaults migrate without changing the scene.");
        AnxietySettings missing = new AnxietySettings { tenseThreshold = 30f, highThreshold = 60f, anxiousThreshold = 0f,
            maximumTimingWindowReduction = 0f, mistakesBeforeIncrease = 0, mistakeIncrease = 0f, successReduction = 0f }.NormalizedCopy();
        Check(missing.anxiousThreshold == 50f && missing.maximumTimingWindowReduction == 0.2f
            && missing.mistakesBeforeIncrease == 2 && missing.mistakeIncrease == 2f && missing.successReduction == 1f,
            "Missing phase-two fields in legacy serialized data receive phase-two defaults.");
        AnxietyReflectionModel m = new AnxietyReflectionModel(new AnxietyReflectionSettings
        { firstThoughts = null, secondThoughts = new[] { " " }, laterThoughts = new string[0], reliefSeconds = float.NaN });
        Check(m.CompleteDialogue(1) && !string.IsNullOrEmpty(m.CurrentLine), "Missing optional narrative data gets safe defaults.");
        m.Reset();
        Check(!m.IsBusy && m.SuccessfulExchanges == 0 && m.CompleteDialogue(1), "New rounds reset narrative history.");
        Check(!m.CompleteDialogue(0) && !m.CompleteDialogue(-1), "Invalid completion tokens are ignored.");
    }
    private static float Drain(AnxietyReflectionModel m)
    {
        float total = 0f;
        for (int i = 0; m.IsBusy && i < 10000; i++) total += m.Tick(0.05f, false, true);
        Check(!m.IsBusy, "Reflection eventually completes when visible and unpaused.");
        return total;
    }
    private static void Win(SquatGameModel model)
    {
        for (int frame = 1; frame < 30000 && model.State != SquatGameState.Completed; frame++)
        {
            bool hit = model.State == SquatGameState.Sweeping && model.PointerPosition > 0.2f && model.PointerPosition < 0.8f;
            model.Tick(0.005f, hit, frame);
        }
        Check(model.State == SquatGameState.Completed, "High anxiety remains winnable without friendly relief.");
    }
    private static void Near(float actual, float expected, string message) => Check(Math.Abs(actual - expected) < 0.002f, message + $": {actual} != {expected}");
    private static void Check(bool value, string message) { checks++; if (!value) throw new InvalidOperationException(message); }
}
