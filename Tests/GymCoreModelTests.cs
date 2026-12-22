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
            TimedRepeatVisits();
            RepeatedVisitsNeedOnlyFirstWorkout();
            VeteranSelectionPreservesOriginalPair();
            LeastRecentVisitorGetsPriority();
            Console.WriteLine($"PASS: {checks} assertions across 17 gym core scenarios.");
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
        Near(anxiety.Value, 45f, "Initial anxiety");
        anxiety.Tick(1f, true, false);
        Near(anxiety.Value, 53f, "Nearby veteran raises by 8/s");
        anxiety.Tick(1f, false, false);
        Near(anxiety.Value, 50f, "No nearby veteran recovers by 3/s");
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
        anxiety.Reset(); Near(anxiety.Value, 45f, "Restart restores initial anxiety");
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
        veteran.Tick(2f, 3f, 0f, false);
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
        Check(veteran.State == VeteranState.Cooldown, "Returning home continues the repeat cooldown.");
        veteran.Tick(1f, 1f, 0f, false);
        Check(veteran.State == VeteranState.Cooldown, "Cooldown prevents immediate retrigger.");
        veteran.Tick(1f, 1f, 0f, false);
        Check(veteran.State == VeteranState.Wandering, "Veteran can become available later.");
        veteran.Tick(0.02f, 5f, 0f, false); // Leave before attempting another visit.
        veteran.Tick(0.02f, 1.25f, 0f, false); veteran.Tick(2f, 1.25f, 0f, false);
        veteran.Tick(0.02f, 1.25f, 0f, false);
        veteran.Dismiss();
        Check(veteran.State == VeteranState.Leaving, "Ignoring does not force dialogue.");
    }

    private static void VeteranTimeoutLeashAndFreeze()
    {
        VeteranApproachModel veteran = new VeteranApproachModel(new VeteranApproachSettings());
        veteran.Tick(0.02f, 3f, 0f, false);
        veteran.Tick(2f, 3f, 0f, false);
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
        veteran.Reset(); veteran.Tick(0.02f, 3f, 0f, false); veteran.Tick(2f, 1f, 0f, false);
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
        Check(safe.initialValue == 45f && safe.highThreshold > safe.tenseThreshold && safe.maximumDifficultyMultiplier <= 2f, "Anxiety settings must remain finite and ordered.");
        VeteranApproachSettings settings = new VeteranApproachSettings { stopDistance = -1f, detectionRadius = 0f, chaseLimit = 0f, cooldown = 0f };
        VeteranApproachSettings normalized = settings.NormalizedCopy();
        Check(normalized.stopDistance >= 0.8f && normalized.detectionRadius > normalized.stopDistance
            && normalized.chaseLimit >= normalized.detectionRadius && normalized.cooldown >= 1f, "Approach configuration must remain safe.");
        Near(new VeteranApproachSettings { noticeDuration = float.NaN }.NormalizedCopy().noticeDuration, 2f, "Invalid notice time is normalized");
    }

    private static void DiscoveryGateAndReentry()
    {
        VeteranApproachModel npc = new VeteranApproachModel(new VeteranApproachSettings { requirePlayerExitBeforeRepeat = true });
        npc.Tick(1f, 1f, 0f, false, false);
        Check(npc.State == VeteranState.Wandering, "A busy encounter gate keeps other NPCs wandering.");
        npc.Tick(0.02f, 1f, 0f, false);
        npc.Tick(20f, 1f, 0f, true);
        Check(npc.State == VeteranState.Detected, "Pausing also freezes notice duration.");
        npc.Tick(1.95f, 1f, 0f, false);
        Check(npc.State == VeteranState.Detected, "Notice stays visible for its full duration.");
        Check(!npc.BeginTalk(), "Even a nearby player cannot accept an invitation before two seconds of notice.");
        npc.Tick(0.05f, 1f, 0f, false);
        Check(npc.State == VeteranState.Approaching, "Notice transitions to approach.");
        npc.Tick(0.02f, 1f, 0f, false); npc.Dismiss();
        npc.Tick(0.02f, 1f, 0f, false); npc.Tick(2f, 1f, 0f, false);
        for (int i = 0; i < 100; i++) npc.Tick(1f, 1f, 0f, false);
        Check(npc.State == VeteranState.Wandering && !npc.CanDiscover(1f, 0f), "The optional exit requirement still blocks repeat visits while standing still.");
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
        VeteranApproachModel repeat = new VeteranApproachModel(new VeteranApproachSettings());
        repeat.Tick(0.02f, 1f, 0f, false); repeat.Dismiss();
        repeat.Tick(0.02f, 1f, 0f, false); repeat.Tick(2f, 1f, 0f, false);
        Check(repeat.CanDiscover(1f, 0f), "Default settings allow timed repeat visits without leaving the area.");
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
        Check(!gate.TryAcquire(4, 2.99d) && gate.TryAcquire(4, 3d), "Invalid quiet settings use the two-second default.");
    }

    private static void TimedRepeatVisits()
    {
        // Keep the player nearby throughout: return time must not add to the two-second interval.
        foreach (bool accept in new[] { false, true })
        {
            VeteranApproachModel npc = new VeteranApproachModel(new VeteranApproachSettings());
            NPCEncounterGate gate = new NPCEncounterGate();
            Check(gate.TryAcquire(1, 0d), "The first invitation does not wait for a repeat interval.");
            npc.Tick(0.02f, 1f, 0f, false);
            npc.Tick(2f, 1f, 0f, false);
            npc.Tick(0.02f, 1f, 0f, false);
            Check(npc.State == VeteranState.Waiting, "An invitation waits for the player to accept or decline.");
            if (accept) Check(npc.BeginTalk(), "Accepted invitations use the normal dialogue flow.");
            npc.Dismiss();
            gate.BeginQuietPeriod(1, 10d, 2f);
            gate.BeginQuietPeriod(2, 11d, 2f);
            gate.BeginQuietPeriod(1, 12d, 2f);
            Check(gate.IsOwner(1) && !gate.TryAcquire(2, 30d), "The return trip retains the single-visitor lease.");
            npc.Tick(0.5f, 1f, 0f, false);
            gate.Release(1, 10.5d, 2f);
            npc.Tick(1f, 1f, 0f, false);
            Check(npc.State == VeteranState.Cooldown && !gate.TryAcquire(2, 11.99d), "Both the same NPC and other NPCs wait until two seconds after dismissal.");
            npc.Tick(60f, 1f, 0f, true);
            Check(npc.State == VeteranState.Cooldown, "Pausing does not consume the remaining NPC cooldown.");
            npc.Tick(0.5f, 1f, 0f, false);
            Check(npc.CanDiscover(1f, 0f) && gate.TryAcquire(1, 12d), "The same nearby NPC can return at two seconds, including its return trip.");
            npc.Tick(0.02f, 1f, 0f, false);
            Check(npc.State == VeteranState.Detected, "Standing still receives another invitation after accepting or declining.");
            npc.Dismiss();
            gate.BeginQuietPeriod(1, 20d, 2f);
            gate.Release(1, 20.5d, 2f);
            Check(!gate.TryAcquire(2, 21.99d) && gate.TryAcquire(2, 22d), "Every subsequent visitor observes a fresh two-second interval.");
        }
        NPCEncounterGate slowReturn = new NPCEncounterGate();
        slowReturn.TryAcquire(1, 0d);
        slowReturn.BeginQuietPeriod(1, 1d, 2f);
        Check(!slowReturn.TryAcquire(2, 20d), "A slow return cannot overlap another visitor after the timer expires.");
        slowReturn.Release(1, 20d, 2f);
        Check(slowReturn.TryAcquire(2, 20d), "Finishing a slow return does not add a second quiet interval.");
    }

    private static void RepeatedVisitsNeedOnlyFirstWorkout()
    {
        GymProgressModel progress = new GymProgressModel(GymStationDefinition.Defaults());
        VeteranApproachModel npc = new VeteranApproachModel(new VeteranApproachSettings());
        NPCEncounterGate gate = new NPCEncounterGate();
        npc.Tick(10f, 1f, 0f, false, NPCWorkoutGate.IsUnlocked(progress.CompletedCount));
        Check(npc.State == VeteranState.Wandering, "No invitation is allowed before the first completed station.");
        progress.CompleteStation("Squat");
        for (int visit = 0; visit < 3; visit++)
        {
            double now = visit * 10d;
            bool allow = NPCWorkoutGate.IsUnlocked(progress.CompletedCount) && gate.TryAcquire(1, now);
            npc.Tick(0.02f, 1f, 0f, false, allow);
            npc.Tick(2f, 1f, 0f, false);
            npc.Tick(0.02f, 1f, 0f, false);
            Check(npc.State == VeteranState.Waiting && npc.BeginTalk(), "One completed station permits each subsequent conversation.");
            npc.Dismiss();
            gate.BeginQuietPeriod(1, now + 1d, 2f);
            npc.Tick(1.5f, 1f, 5f, false);
            Check(npc.State == VeteranState.Leaving, "A returning NPC keeps its lease before the repeat interval ends.");
            npc.Tick(0.5f, 1f, 5f, false);
            Check(npc.State == VeteranState.Cooldown, "A distant or blocked home cannot extend the return beyond two seconds.");
            gate.Release(1, now + 3d, 2f);
            npc.Tick(0f, 1f, 5f, false);
            Check(npc.CanDiscover(1f, 5f), "The same NPC can rediscover the player without reaching home or leaving detection range.");
            Check(progress.CompletedCount == 1 && NPCWorkoutGate.IsUnlocked(progress.CompletedCount), "Repeated conversations keep progress at 1/5 and require no further equipment.");
        }
        progress.Reset(); npc.Reset(); gate.Reset();
        npc.Tick(10f, 1f, 0f, false, NPCWorkoutGate.IsUnlocked(progress.CompletedCount));
        Check(npc.State == VeteranState.Wandering, "A new round requires its own first completed workout.");
    }

    private static void VeteranSelectionPreservesOriginalPair()
    {
        int[] pair = NPCVeteranSelection.SpreadIndices(5, 2);
        int[] trio = NPCVeteranSelection.SpreadIndices(5, 3);
        Check(pair.Length == 2 && pair[0] == 0 && pair[1] == 4, "The original two dialogue characters remain at the left and right ends.");
        Check(trio.Length == 3 && trio[0] == pair[0] && trio[1] == pair[1] && trio[2] == 2,
            "Enabling a third existing NPC preserves Peetaria and Alex, then adds a central NPC.");
        Check(NPCVeteranSelection.SpreadIndices(5, 1)[0] == 2, "One requested NPC keeps the original central selection.");
        Check(NPCVeteranSelection.SpreadIndices(0, 3).Length == 0, "No candidates does not invent new NPCs.");
        Check(NPCVeteranSelection.SpreadIndices(5, 0).Length == 0, "Zero requested automatic NPCs remains supported.");
        for (int available = 1; available <= 10; available++)
            for (int desired = 1; desired <= 10; desired++)
            {
                int[] indices = NPCVeteranSelection.SpreadIndices(available, desired);
                System.Collections.Generic.HashSet<int> unique = new System.Collections.Generic.HashSet<int>(indices);
                Check(indices.Length == Math.Min(available, desired) && unique.Count == indices.Length,
                    "Selection must not repeatedly pick the same NPC or exceed the available count.");
                foreach (int index in indices) Check(index >= 0 && index < available, "Selected NPC indices stay in bounds.");
            }
    }

    private static void LeastRecentVisitorGetsPriority()
    {
        NPCEncounterGate gate = new NPCEncounterGate();
        Check(gate.CompareVisitPriority(1, 2) == 0, "Never-invited NPCs initially have equal priority.");
        for (int visit = 0; visit < 9; visit++)
        {
            // NPC 1 always wins the distance tie. History must still rotate 1 -> 2 -> 3.
            int next = 1;
            for (int candidate = 2; candidate <= 3; candidate++)
                if (gate.CompareVisitPriority(candidate, next) < 0) next = candidate;
            Check(next == visit % 3 + 1, "Every eligible character takes a turn before the nearest NPC repeats.");
            double now = visit * 5d;
            Check(gate.TryAcquire(next, now) && gate.TryAcquire(next, now), "Only the chosen visitor acquires the lease; retries are idempotent.");
            for (int other = 1; other <= 3; other++)
                if (other != next)
                {
                    Check(!gate.TryAcquire(other, now), "Other characters cannot open an overlapping invitation or dialogue.");
                    Check(gate.CompareVisitPriority(other, next) < 0, "A blocked request does not count as a visit.");
                }
            gate.BeginQuietPeriod(next, now + 1d, 2f);
            gate.Release(next, now + 2d, 2f);
            Check(!gate.TryAcquire(next, now + 2.99d), "Rotating speakers retains the current two-second cooldown.");
        }
        Check(gate.CompareVisitPriority(1, 2) < 0 && gate.CompareVisitPriority(2, 3) < 0,
            "The oldest of three prior visitors has priority after several rounds.");
        gate.Reset();
        Check(gate.CompareVisitPriority(1, 2) == 0 && gate.TryAcquire(3, 0d), "Restart clears visitor history together with the lease and cooldown.");
    }

    private static void DeclineIsIdempotent()
    {
        VeteranApproachModel npc = new VeteranApproachModel(new VeteranApproachSettings());
        npc.Dismiss();
        Check(npc.State == VeteranState.Wandering, "A stale decline must not interrupt wandering.");
        npc.Tick(0.02f, 1f, 0f, false); npc.Dismiss();
        for (int i = 0; i < 2; i++) { npc.Tick(1f, 1f, 5f, false); npc.Dismiss(); }
        Check(npc.State == VeteranState.Cooldown, "Repeated decline must not restart the return timeout or the two-second repeat interval.");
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
