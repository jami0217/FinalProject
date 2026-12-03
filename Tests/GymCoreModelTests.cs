using System;
using FinalProject.Gym.Core;

public static class GymCoreModelTests
{
    private static int checks;
    public static int Main()
    {
        try
        {
            AnxietyRatesClampAndFreeze();
            ReassuranceAndFrameRate();
            FiveStationProgressAndRestart();
            InvalidStationConfigurations();
            VeteranApproachTalkAndIgnore();
            VeteranTimeoutLeashAndFreeze();
            IgnoringDialogueStillAllowsVictory();
            NormalizeSettings();
            DiscoveryGateAndReentry();
            SingleVisitorAndQuietInterval();
            DeclineIsIdempotent();
            EquipmentKeyOwnership();
            FirstWorkoutUnlocksNPCs();
            Console.WriteLine($"PASS: {checks} assertions across 13 gym core scenarios.");
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }

    private static void FirstWorkoutUnlocksNPCs()
    {
        GymProgressModel progress = new GymProgressModel(GymStationDefinition.Defaults());
        VeteranApproachModel npc = new VeteranApproachModel(new VeteranApproachSettings());
        Check(!NPCWorkoutGate.IsUnlocked(progress.CompletedCount), "A fresh round does not allow NPC approaches.");
        for (int i = 0; i < 100; i++)
            npc.Tick(0.02f, 1f, 0f, false, NPCWorkoutGate.IsUnlocked(progress.CompletedCount, 0));
        Check(npc.State == VeteranState.Wandering && !npc.BeginTalk(), "Even an old zero threshold cannot trigger a nearby NPC before training.");
        progress.StartStation("Squat");
        Check(!NPCWorkoutGate.IsUnlocked(progress.CompletedCount), "Entering or abandoning the first minigame is not a completed workout.");
        Check(!progress.CompleteStation("Unknown") && !NPCWorkoutGate.IsUnlocked(progress.CompletedCount), "An invalid station cannot unlock NPC interaction.");
        progress.CompleteStation("Squat");
        Check(NPCWorkoutGate.IsUnlocked(progress.CompletedCount, 0), "Completing any first station unlocks existing zero-threshold NPCs.");
        npc.Tick(0.02f, 1f, 0f, false, NPCWorkoutGate.IsUnlocked(progress.CompletedCount));
        Check(npc.State == VeteranState.Detected, "A nearby NPC can notice the player once the workout requirement is met.");
        Check(!NPCWorkoutGate.IsUnlocked(progress.CompletedCount, 2), "An NPC with a higher progress requirement still waits.");
        progress.CompleteStation("Dumbbell");
        Check(NPCWorkoutGate.IsUnlocked(progress.CompletedCount, 2), "The higher requirement opens after enough distinct stations.");
        progress.Reset(); npc.Reset();
        npc.Tick(0.02f, 1f, 0f, false, NPCWorkoutGate.IsUnlocked(progress.CompletedCount));
        Check(npc.State == VeteranState.Wandering && !NPCWorkoutGate.IsUnlocked(progress.CompletedCount), "Restarting the round locks approaches again until the first workout.");
    }

    private static void AnxietyRatesClampAndFreeze()
    {
        AnxietyModel anxiety = new AnxietyModel(new AnxietySettings());
        Near(anxiety.Value, 20f, "Initial anxiety");
        anxiety.Tick(1f, true, false);
        Near(anxiety.Value, 28f, "Nearby veteran raises by 8/s");
        anxiety.Tick(1f, false, false);
        Near(anxiety.Value, 25f, "No nearby veteran recovers by 3/s");
        anxiety.Tick(100f, true, false);
        Near(anxiety.Value, 100f, "Upper clamp");
        anxiety.Tick(100f, false, false);
        Near(anxiety.Value, 0f, "Lower clamp");
        anxiety.SetValue(64f);
        anxiety.Tick(100f, true, true);
        Near(anxiety.Value, 64f, "Dialogues/paused/minigame freeze must preserve value");
        anxiety.SetValue(float.NaN);
        Near(anxiety.Value, 64f, "Invalid external value must not corrupt anxiety");
        anxiety.SetValue(20f); Near(anxiety.GetDifficultyMultiplier(), 1f, "Low anxiety has normal difficulty");
        anxiety.SetValue(100f); Near(anxiety.GetDifficultyMultiplier(), 1.35f, "Difficulty remains bounded");
    }

    private static void ReassuranceAndFrameRate()
    {
        AnxietyModel anxiety = new AnxietyModel(new AnxietySettings());
        anxiety.SetValue(60f); anxiety.BeginReassurance();
        Near(anxiety.Value, 60f, "Starting the post-reflection grace period does not instantly reduce anxiety");
        anxiety.Tick(100f, true, true);
        Near(anxiety.Value, 60f, "Suspending must not consume reassurance time");
        anxiety.Tick(4f, true, false);
        Near(anxiety.Value, 48f, "Reassurance prevents immediate renewed increase");
        anxiety.Tick(1f, true, false);
        Near(anxiety.Value, 56f, "Normal increase resumes after reassurance");
        AnxietyModel one = new AnxietyModel(new AnxietySettings());
        AnxietyModel many = new AnxietyModel(new AnxietySettings());
        one.SetValue(100f); many.SetValue(100f);
        one.BeginReassurance(); many.BeginReassurance();
        one.Tick(5f, true, false);
        for (int i = 0; i < 500; i++) many.Tick(0.01f, true, false);
        Check(Math.Abs(one.Value - many.Value) < 0.002f, "Reassurance boundaries must be frame-rate independent.");
        anxiety.Reset(); Near(anxiety.Value, 20f, "Restart restores initial anxiety");
    }

    private static void FiveStationProgressAndRestart()
    {
        GymProgressModel progress = new GymProgressModel(GymStationDefinition.Defaults());
        Check(progress.TotalCount == 5 && progress.CompletedCount == 0 && !progress.AllCompleted, "Round begins at 0/5.");
        Check(progress.StartStation("Squat") && progress.GetState("Squat") == GymStationState.InProgress, "Entering station marks InProgress.");
        Check(progress.CompletedCount == 0, "Entering/returning without success must not count completion.");
        Check(progress.CompleteStation("Squat"), "First success counts.");
        for (int i = 0; i < 100; i++) Check(!progress.CompleteStation("Squat"), "Repeated success must not double-count.");
        Check(progress.StartStation("Squat") && progress.GetState("Squat") == GymStationState.Completed, "Replaying completed station preserves state.");
        Check(!progress.StartStation("squat") && !progress.CompleteStation("Unknown"), "Stable IDs are case-sensitive and unknown IDs do not count.");
        foreach (GymStationDefinition station in progress.Stations) progress.CompleteStation(station.id);
        Check(progress.CompletedCount == 5 && progress.AllCompleted, "Five unique stations produce victory.");
        progress.Reset();
        Check(progress.CompletedCount == 0 && !progress.AllCompleted && !progress.HasAnyProgress, "Restart resets round progress.");
        foreach (GymStationDefinition station in progress.Stations)
            Check(progress.GetState(station.id) == GymStationState.NotStarted, "Every station resets to NotStarted.");
    }

    private static void InvalidStationConfigurations()
    {
        RejectStations(null); RejectStations(new GymStationDefinition[0]);
        GymStationDefinition[] duplicate = GymStationDefinition.Defaults(); duplicate[4].id = "Squat"; RejectStations(duplicate);
        GymStationDefinition[] empty = GymStationDefinition.Defaults(); empty[2].id = " "; RejectStations(empty);
        GymStationDefinition[] missing = GymStationDefinition.Defaults(); missing[2] = null; RejectStations(missing);
        GymStationDefinition[] definitions = GymStationDefinition.Defaults();
        GymProgressModel copy = new GymProgressModel(definitions);
        definitions[0].id = "ChangedAfterConstruction";
        Check(copy.Contains("Dumbbell") && !copy.Contains("ChangedAfterConstruction"), "Model must not mutate with authoring data.");
    }
    private static void RejectStations(GymStationDefinition[] stations)
    {
        bool rejected = false;
        try { new GymProgressModel(stations); } catch (ArgumentException) { rejected = true; }
        Check(rejected, "Malformed station configuration must be rejected.");
    }

    private static void VeteranApproachTalkAndIgnore()
    {
        VeteranApproachModel veteran = new VeteranApproachModel(new VeteranApproachSettings());
        Check(veteran.State == VeteranState.Wandering, "Veteran begins with existing wandering.");
        veteran.Tick(0.02f, 3f, 0f, false);
        Check(veteran.State == VeteranState.Detected, "Discovery has a separate notice state.");
        veteran.Tick(0.65f, 3f, 0f, false);
        Check(veteran.State == VeteranState.Approaching, "Player in range starts approach, not dialogue.");
        Check(!veteran.BeginTalk(), "Cannot talk before the veteran stops.");
        veteran.Tick(0.02f, 1.25f, 0f, false);
        Check(veteran.State == VeteranState.Waiting, "Veteran waits at safe stopping distance.");
        Check(veteran.BeginTalk() && !veteran.BeginTalk(), "Talking must start only once per prompt.");
        veteran.Tick(100f, 1f, 0f, false);
        Check(veteran.State == VeteranState.Talking, "Dialogue is closed by the dialogue controller, never force-repeated.");
        veteran.Dismiss();
        Check(veteran.State == VeteranState.Leaving, "Friendly close or decline makes the veteran leave.");
        veteran.Tick(0.02f, 1f, 0f, false);
        Check(veteran.State == VeteranState.Cooldown, "Returning home starts cooldown.");
        veteran.Tick(14f, 1f, 0f, false);
        Check(veteran.State == VeteranState.Cooldown, "Cooldown prevents immediate retrigger.");
        veteran.Tick(1f, 1f, 0f, false);
        Check(veteran.State == VeteranState.Wandering, "Veteran can become available later.");
        veteran.Tick(0.02f, 5f, 0f, false); // Leave before attempting another visit.
        veteran.Tick(0.02f, 1.25f, 0f, false); veteran.Tick(0.65f, 1.25f, 0f, false);
        veteran.Tick(0.02f, 1.25f, 0f, false);
        veteran.Dismiss();
        Check(veteran.State == VeteranState.Leaving, "Ignoring does not force dialogue.");
    }

    private static void VeteranTimeoutLeashAndFreeze()
    {
        VeteranApproachModel veteran = new VeteranApproachModel(new VeteranApproachSettings());
        veteran.Tick(0.02f, 3f, 0f, false);
        veteran.Tick(0.65f, 3f, 0f, false);
        veteran.Tick(100f, 3f, 0f, true);
        Check(veteran.State == VeteranState.Approaching, "Pause/minigame freeze must not consume chase timeout.");
        veteran.Tick(8f, 3f, 0f, false);
        Check(veteran.State == VeteranState.Leaving, "Blocked approaches must time out.");
        veteran.Tick(8f, 3f, 4f, false);
        Check(veteran.State == VeteranState.Cooldown, "Blocked returns must also time out.");
        veteran.Reset(); veteran.Tick(0.02f, 3f, 0f, false); veteran.Tick(0.02f, 7f, 1f, false);
        Check(veteran.State == VeteranState.Leaving, "Veteran must not chase beyond range.");
        veteran.Reset(); veteran.Tick(0.02f, 3f, 0f, false); veteran.Tick(0.02f, 3f, 7f, false);
        Check(veteran.State == VeteranState.Leaving, "Veteran must obey its home leash.");
        veteran.Reset(); veteran.Tick(0.02f, 3f, 0f, false); veteran.Tick(0.65f, 1f, 0f, false);
        veteran.Tick(0.02f, 1f, 0f, false); veteran.Tick(8f, 1f, 0f, false);
        Check(veteran.State == VeteranState.Leaving, "Ignoring a prompt must expire without trapping the player.");
    }

    private static void IgnoringDialogueStillAllowsVictory()
    {
        GymProgressModel progress = new GymProgressModel(GymStationDefinition.Defaults());
        AnxietyModel anxiety = new AnxietyModel(new AnxietySettings());
        foreach (GymStationDefinition station in progress.Stations)
        {
            anxiety.Tick(20f, true, false); // No friendly relief is ever requested.
            progress.StartStation(station.id); progress.CompleteStation(station.id);
        }
        Check(progress.AllCompleted && progress.CompletedCount == 5, "Talking must never be a prerequisite for winning.");
        Check(anxiety.Value == 100f && anxiety.GetDifficultyMultiplier() <= 1.35f, "High anxiety stays bounded and reversible.");
        anxiety.Tick(40f, false, false); Near(anxiety.Value, 0f, "Leaving restores calm without dialogue");
    }
    private static void NormalizeSettings()
    {
        AnxietySettings invalid = new AnxietySettings { initialValue = float.NaN, tenseThreshold = 200f, highThreshold = -1f, maximumDifficultyMultiplier = 20f };
        AnxietySettings safe = invalid.NormalizedCopy();
        Check(safe.initialValue == 20f && safe.highThreshold > safe.tenseThreshold && safe.maximumDifficultyMultiplier <= 2f, "Anxiety settings must remain finite and ordered.");
        VeteranApproachSettings settings = new VeteranApproachSettings { stopDistance = -1f, detectionRadius = 0f, chaseLimit = 0f, cooldown = 0f };
        VeteranApproachSettings normalized = settings.NormalizedCopy();
        Check(normalized.stopDistance >= 0.8f && normalized.detectionRadius > normalized.stopDistance
            && normalized.chaseLimit >= normalized.detectionRadius && normalized.cooldown >= 1f, "Approach configuration must remain safe.");
        Near(new VeteranApproachSettings { noticeDuration = float.NaN }.NormalizedCopy().noticeDuration, 0.65f, "Invalid notice time is normalized");
    }

    private static void DiscoveryGateAndReentry()
    {
        VeteranApproachModel npc = new VeteranApproachModel(new VeteranApproachSettings());
        npc.Tick(1f, 1f, 0f, false, false);
        Check(npc.State == VeteranState.Wandering, "A busy encounter gate keeps other NPCs wandering.");
        npc.Tick(0.02f, 1f, 0f, false);
        npc.Tick(20f, 1f, 0f, true);
        Check(npc.State == VeteranState.Detected, "Pausing also freezes notice duration.");
        npc.Tick(0.6f, 1f, 0f, false);
        Check(npc.State == VeteranState.Detected, "Notice stays visible for its full duration.");
        npc.Tick(0.05f, 1f, 0f, false);
        Check(npc.State == VeteranState.Approaching, "Notice transitions to approach.");
        npc.Tick(0.02f, 1f, 0f, false); npc.Dismiss();
        npc.Tick(0.02f, 1f, 0f, false); npc.Tick(15f, 1f, 0f, false);
        for (int i = 0; i < 100; i++) npc.Tick(1f, 1f, 0f, false);
        Check(npc.State == VeteranState.Wandering && !npc.CanDiscover(1f, 0f), "Cooldown alone cannot farm another visit while standing still.");
        npc.Tick(0.02f, 4.1f, 0f, false);
        Check(!npc.CanDiscover(1f, 0f), "Small range-edge movement cannot retrigger a visit.");
        npc.Tick(0.02f, 5f, 0f, false);
        Check(npc.CanDiscover(1f, 0f), "Leaving the outer range rearms the NPC.");
        npc.Tick(0.02f, 1f, 0f, false);
        Check(npc.State == VeteranState.Detected, "A real reentry can start another visit.");
        npc.Reset();
        Check(npc.CanDiscover(1f, 0f), "Round reset clears reentry history.");
        npc.Tick(0.02f, 1f, 7f, false);
        Check(npc.State == VeteranState.Wandering, "NPCs outside their home leash cannot discover.");
        VeteranApproachModel repeat = new VeteranApproachModel(new VeteranApproachSettings { requirePlayerExitBeforeRepeat = false });
        repeat.Tick(0.02f, 1f, 0f, false); repeat.Dismiss();
        repeat.Tick(0.02f, 1f, 0f, false); repeat.Tick(15f, 1f, 0f, false);
        Check(repeat.CanDiscover(1f, 0f), "Designers may explicitly allow timed repeat visits.");
    }

    private static void SingleVisitorAndQuietInterval()
    {
        NPCEncounterGate gate = new NPCEncounterGate();
        Check(gate.TryAcquire(1, 0d) && gate.IsOwner(1), "The first visitor owns the encounter.");
        for (int id = 2; id < 20; id++) Check(!gate.TryAcquire(id, 100d), "No other visitor may join even after a long wait.");
        gate.Release(2, 1d, 6f);
        Check(gate.IsOwner(1), "Another NPC cannot release the current visitor.");
        gate.Release(1, 10d, 6f);
        Check(!gate.IsOwner(1) && !gate.TryAcquire(2, 15.99d), "A return trip is followed by a global quiet interval.");
        gate.Release(1, 15d, 6f);
        Check(gate.TryAcquire(2, 16d), "Repeated release cannot extend cooldown indefinitely.");
        gate.Reset();
        Check(gate.TryAcquire(3, 0d), "Restart/unload clears owner and time history.");
        gate.Release(3, 1d, float.NaN);
        Check(!gate.TryAcquire(4, 6d) && gate.TryAcquire(4, 7d), "Invalid quiet settings use the safe default.");
    }

    private static void DeclineIsIdempotent()
    {
        VeteranApproachModel npc = new VeteranApproachModel(new VeteranApproachSettings());
        npc.Dismiss();
        Check(npc.State == VeteranState.Wandering, "A stale decline must not interrupt wandering.");
        npc.Tick(0.02f, 1f, 0f, false); npc.Dismiss();
        for (int i = 0; i < 8; i++) { npc.Tick(1f, 1f, 5f, false); npc.Dismiss(); }
        Check(npc.State == VeteranState.Cooldown, "Repeated decline must not restart the return timeout.");
    }

    private static void EquipmentKeyOwnership()
    {
        NPCInteractionInputGate input = new NPCInteractionInputGate();
        Check(!input.ReservesEquipment(10, false, false), "Equipment owns E when there is no visitor.");
        Check(input.ReservesEquipment(10, false, true), "A waiting visitor reserves E before Update ordering matters.");
        input.Consume(10);
        Check(input.ReservesEquipment(10, true, false), "Opening dialogue consumes the interaction frame.");
        Check(input.ReservesEquipment(11, true, false), "Open dialogue blocks equipment even on later frames.");
        input.Consume(12);
        Check(input.ReservesEquipment(12, false, false), "Closing or declining cannot also open equipment in the same frame.");
        Check(!input.ReservesEquipment(13, false, false), "Equipment is usable again on the following frame.");
        Check(!input.ReservesEquipment(14, false, false), "Custom non-E dialogue shortcuts leave equipment E available.");
    }
    private static void Near(float actual, float expected, string message) { Check(Math.Abs(actual - expected) < 0.0001f, message); }
    private static void Check(bool value, string message) { checks++; if (!value) throw new InvalidOperationException(message); }
}
