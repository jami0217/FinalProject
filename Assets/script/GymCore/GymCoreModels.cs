using System;
using System.Collections.Generic;

namespace FinalProject.Gym.Core
{
    [Serializable]
    public sealed class AnxietySettings
    {
        public float initialValue = 20f;
        public float increasePerSecond = 8f;
        public float recoveryPerSecond = 3f;
        public float friendlyReduction = 40f; // Serialized phase-one data only; phase two uses Reflection Settings.
        public float reassuranceSeconds = 4f;
        public float tenseThreshold = 25f;
        public float anxiousThreshold = 50f;
        public float highThreshold = 75f;
        public float maximumDifficultyMultiplier = 1.35f;
        public float maximumTimingWindowReduction = 0.2f;
        public int mistakesBeforeIncrease = 2;
        public float mistakeIncrease = 2f;
        public float successReduction = 1f;

        public AnxietySettings NormalizedCopy()
        {
            AnxietySettings copy = (AnxietySettings)MemberwiseClone();
            copy.initialValue = Clamp(initialValue, 0f, 100f, 20f);
            copy.increasePerSecond = Clamp(increasePerSecond, 0f, 100f, 8f);
            copy.recoveryPerSecond = Clamp(recoveryPerSecond, 0f, 100f, 3f);
            copy.friendlyReduction = Clamp(friendlyReduction, 0f, 100f, 40f);
            copy.reassuranceSeconds = Clamp(reassuranceSeconds, 0f, 60f, 4f);
            // Upgrade the phase-one default pair without overwriting custom thresholds or scenes.
            bool legacy = tenseThreshold == 30f && highThreshold == 60f;
            copy.tenseThreshold = Clamp(legacy ? 25f : tenseThreshold, 1f, 97f, 25f);
            copy.anxiousThreshold = Clamp(legacy ? 50f : anxiousThreshold, copy.tenseThreshold + 1f, 99f, 50f);
            copy.highThreshold = Clamp(legacy ? 75f : highThreshold, copy.anxiousThreshold + 1f, 100f, 75f);
            copy.maximumDifficultyMultiplier = Clamp(maximumDifficultyMultiplier, 1f, 2f, 1.35f);
            copy.maximumTimingWindowReduction = Clamp(legacy && maximumTimingWindowReduction == 0f ? 0.2f : maximumTimingWindowReduction, 0f, 0.35f, 0.2f);
            copy.mistakesBeforeIncrease = Math.Max(1, Math.Min(10, legacy && mistakesBeforeIncrease == 0 ? 2 : mistakesBeforeIncrease));
            copy.mistakeIncrease = Clamp(legacy && mistakeIncrease == 0f ? 2f : mistakeIncrease, 0f, 5f, 2f);
            copy.successReduction = Clamp(legacy && successReduction == 0f ? 1f : successReduction, 0f, 3f, 1f);
            return copy;
        }

        internal static float Clamp(float value, float min, float max, float fallback)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) value = fallback;
            return Math.Max(min, Math.Min(max, value));
        }
    }

    public sealed class AnxietyModel
    {
        private readonly AnxietySettings settings;
        private float reassuranceRemaining;
        public float Value { get; private set; }
        public float Normalized => Value / 100f;
        public AnxietyModel(AnxietySettings value) { settings = (value ?? new AnxietySettings()).NormalizedCopy(); Reset(); }
        public void Reset() { Value = settings.initialValue; reassuranceRemaining = 0f; }
        public void SetValue(float value) { Value = AnxietySettings.Clamp(value, 0f, 100f, Value); }
        public void BeginReassurance() { reassuranceRemaining = settings.reassuranceSeconds; }
        public void Tick(float deltaTime, bool veteranNearby, bool suspended)
        {
            if (deltaTime < 0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) throw new ArgumentOutOfRangeException(nameof(deltaTime));
            if (suspended) return;
            // Integrate a grace-period boundary without making the result frame-rate dependent.
            float recoveryTime = Math.Min(deltaTime, reassuranceRemaining);
            reassuranceRemaining = Math.Max(0f, reassuranceRemaining - deltaTime);
            SetValue(Value - settings.recoveryPerSecond * recoveryTime);
            float remaining = deltaTime - recoveryTime;
            SetValue(Value + remaining * (veteranNearby ? settings.increasePerSecond : -settings.recoveryPerSecond));
        }
        public float GetDifficultyMultiplier()
        {
            float amount = Math.Max(0f, (Value - settings.tenseThreshold) / (100f - settings.tenseThreshold));
            return 1f + amount * (settings.maximumDifficultyMultiplier - 1f);
        }
    }

    public enum GymStationState { NotStarted, InProgress, Completed }

    [Serializable]
    public sealed class GymStationDefinition
    {
        public string id;
        public string displayName;
        public GymStationDefinition(string id, string name) { this.id = id; displayName = name; }
        public static GymStationDefinition[] Defaults() => new[]
        {
            new GymStationDefinition("Dumbbell", "啞鈴"), new GymStationDefinition("Treadmill", "跑步機"),
            new GymStationDefinition("Squat", "深蹲"), new GymStationDefinition("SpinBike", "飛輪車"),
            new GymStationDefinition("PullUp", "引體向上")
        };
    }

    public sealed class GymProgressModel
    {
        private readonly Dictionary<string, GymStationState> states = new Dictionary<string, GymStationState>(StringComparer.Ordinal);
        private readonly GymStationDefinition[] stations;
        public IReadOnlyList<GymStationDefinition> Stations => stations;
        public int CompletedCount { get; private set; }
        public int TotalCount => stations.Length;
        public bool AllCompleted => CompletedCount == TotalCount;
        public bool HasAnyProgress
        {
            get { foreach (GymStationState state in states.Values) if (state != GymStationState.NotStarted) return true; return false; }
        }

        public GymProgressModel(IReadOnlyList<GymStationDefinition> definitions)
        {
            if (definitions == null || definitions.Count != 5) throw new ArgumentException("Configure exactly five stations.");
            stations = new GymStationDefinition[5];
            for (int i = 0; i < stations.Length; i++)
            {
                GymStationDefinition item = definitions[i];
                if (item == null || string.IsNullOrWhiteSpace(item.id)) throw new ArgumentException("Every station needs a non-empty ID.");
                string id = item.id.Trim();
                if (states.ContainsKey(id)) throw new ArgumentException("Station IDs must be unique: " + id);
                stations[i] = new GymStationDefinition(id, string.IsNullOrWhiteSpace(item.displayName) ? id : item.displayName);
                states.Add(id, GymStationState.NotStarted);
            }
        }
        public bool Contains(string id) => id != null && states.ContainsKey(id);
        public GymStationState GetState(string id) => Contains(id) ? states[id] : GymStationState.NotStarted;
        public bool StartStation(string id)
        {
            if (!Contains(id)) return false;
            if (states[id] == GymStationState.NotStarted) states[id] = GymStationState.InProgress;
            return true;
        }
        public bool CompleteStation(string id)
        {
            if (!Contains(id) || states[id] == GymStationState.Completed) return false;
            states[id] = GymStationState.Completed;
            CompletedCount++;
            return true;
        }
        public void Reset()
        {
            foreach (GymStationDefinition station in stations) states[station.id] = GymStationState.NotStarted;
            CompletedCount = 0;
        }
    }

    // Keep the original numeric values for existing serialized data.
    public enum VeteranState { Wandering, Approaching, Waiting, Talking, Leaving, Cooldown, Detected }

    [Serializable]
    public sealed class VeteranApproachSettings
    {
        public float detectionRadius = 4f;
        public float stopDistance = 1.25f;
        public float chaseLimit = 6f;
        public float homeLeash = 6f;
        public float approachTimeout = 8f;
        public float waitingTimeout = 8f;
        public float returnTimeout = 8f;
        public float cooldown = 4f;
        public float noticeDuration = 0.65f;
        public bool requirePlayerExitBeforeRepeat = false;
        public VeteranApproachSettings NormalizedCopy()
        {
            VeteranApproachSettings copy = (VeteranApproachSettings)MemberwiseClone();
            copy.stopDistance = AnxietySettings.Clamp(stopDistance, 0.8f, 5f, 1.25f);
            copy.detectionRadius = AnxietySettings.Clamp(detectionRadius, copy.stopDistance + 0.25f, 20f, 4f);
            copy.chaseLimit = AnxietySettings.Clamp(chaseLimit, copy.detectionRadius, 30f, 6f);
            copy.homeLeash = AnxietySettings.Clamp(homeLeash, copy.stopDistance, 30f, 6f);
            copy.approachTimeout = AnxietySettings.Clamp(approachTimeout, 0.5f, 60f, 8f);
            copy.waitingTimeout = AnxietySettings.Clamp(waitingTimeout, 0.5f, 60f, 8f);
            copy.returnTimeout = AnxietySettings.Clamp(returnTimeout, 0.5f, 60f, 8f);
            copy.cooldown = AnxietySettings.Clamp(cooldown, 1f, 120f, 4f);
            copy.noticeDuration = AnxietySettings.Clamp(noticeDuration, 0.1f, 5f, 0.65f);
            return copy;
        }
    }

    public sealed class VeteranApproachModel
    {
        private readonly VeteranApproachSettings settings;
        private float elapsed;
        private float cooldownRemaining;
        private bool needsPlayerExit;
        public VeteranState State { get; private set; } = VeteranState.Wandering;
        public VeteranApproachModel(VeteranApproachSettings configuration) { settings = (configuration ?? new VeteranApproachSettings()).NormalizedCopy(); }
        public bool CanDiscover(float playerDistance, float homeDistance) => State == VeteranState.Wandering
            && !needsPlayerExit && playerDistance <= settings.detectionRadius && homeDistance <= settings.homeLeash;
        public void Tick(float deltaTime, float playerDistance, float homeDistance, bool frozen, bool allowDiscovery = true)
        {
            if (deltaTime < 0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) throw new ArgumentOutOfRangeException(nameof(deltaTime));
            if (frozen) return;
            if (playerDistance > settings.detectionRadius + 0.5f) needsPlayerExit = false;
            elapsed += deltaTime;
            cooldownRemaining = Math.Max(0f, cooldownRemaining - deltaTime);
            switch (State)
            {
                case VeteranState.Wandering:
                    if (allowDiscovery && CanDiscover(playerDistance, homeDistance))
                    {
                        needsPlayerExit = settings.requirePlayerExitBeforeRepeat;
                        Change(VeteranState.Detected);
                    }
                    break;
                case VeteranState.Detected:
                    if (playerDistance > settings.chaseLimit || homeDistance > settings.homeLeash) Change(VeteranState.Leaving);
                    else if (elapsed >= settings.noticeDuration) Change(VeteranState.Approaching);
                    break;
                case VeteranState.Approaching:
                    if (playerDistance > settings.chaseLimit || homeDistance > settings.homeLeash || elapsed >= settings.approachTimeout) Change(VeteranState.Leaving);
                    else if (playerDistance <= settings.stopDistance + 0.05f) Change(VeteranState.Waiting);
                    break;
                case VeteranState.Waiting:
                    if (playerDistance > settings.stopDistance + 1.2f || elapsed >= settings.waitingTimeout) Change(VeteranState.Leaving);
                    break;
                case VeteranState.Leaving:
                    // A long return must not delay the next invitation beyond its repeat interval.
                    if (homeDistance <= 0.2f || elapsed >= Math.Min(settings.returnTimeout, settings.cooldown))
                        Change(VeteranState.Cooldown);
                    break;
                case VeteranState.Cooldown:
                    if (cooldownRemaining <= 0f) Change(VeteranState.Wandering);
                    break;
            }
        }
        public bool BeginTalk()
        {
            if (State != VeteranState.Waiting) return false;
            Change(VeteranState.Talking);
            return true;
        }
        public void Dismiss()
        {
            if (State == VeteranState.Detected || State == VeteranState.Approaching
                || State == VeteranState.Waiting || State == VeteranState.Talking) Change(VeteranState.Leaving);
        }
        public void Reset() { needsPlayerExit = false; cooldownRemaining = 0f; Change(VeteranState.Wandering); }
        private void Change(VeteranState state)
        {
            State = state;
            elapsed = 0f;
            // Returning home is part of the repeat interval, rather than an extra delay.
            if (state == VeteranState.Leaving) cooldownRemaining = settings.cooldown;
        }
    }

    public static class NPCWorkoutGate
    {
        // Old scenes may still serialize zero. Every NPC must wait for a completed workout.
        public static bool IsUnlocked(int completedStations, int requiredStations = 1)
            => completedStations >= Math.Max(1, requiredStations);
    }

    public static class NPCVeteranSelection
    {
        // Keep the original left/right pair first so increasing the count preserves their identities.
        public static int[] SpreadIndices(int candidateCount, int requestedCount)
        {
            int count = Math.Min(Math.Max(0, candidateCount), Math.Max(0, requestedCount));
            int[] indices = new int[count];
            if (count == 1) indices[0] = candidateCount / 2;
            else if (count > 1)
            {
                indices[0] = 0;
                indices[1] = candidateCount - 1;
                for (int i = 2; i < count; i++)
                    indices[i] = (int)Math.Round((i - 1) * (candidateCount - 1d) / (count - 1));
            }
            return indices;
        }
    }

    // Scene-local lease: one visitor, including its return trip, which counts toward the quiet interval.
    public sealed class NPCEncounterGate
    {
        private int? owner;
        private double availableAt;
        private bool quietPeriodStarted;
        private readonly Dictionary<int, long> lastVisitOrder = new Dictionary<int, long>();
        private long visitSequence;
        public bool IsOwner(int id) => owner == id;
        public int CompareVisitPriority(int first, int second)
        {
            lastVisitOrder.TryGetValue(first, out long firstVisit);
            lastVisitOrder.TryGetValue(second, out long secondVisit);
            return firstVisit.CompareTo(secondVisit);
        }
        public bool TryAcquire(int id, double now)
        {
            if (double.IsNaN(now) || double.IsInfinity(now)) return false;
            if (owner.HasValue) return owner == id;
            if (now < availableAt) return false;
            owner = id;
            quietPeriodStarted = false;
            lastVisitOrder[id] = ++visitSequence;
            return true;
        }
        public void BeginQuietPeriod(int id, double now, float quietSeconds)
        {
            if (owner != id || quietPeriodStarted) return;
            quietPeriodStarted = true;
            availableAt = now + AnxietySettings.Clamp(quietSeconds, 0f, 120f, 4f);
        }
        public void Release(int id, double now, float quietSeconds)
        {
            if (owner != id) return;
            BeginQuietPeriod(id, now, quietSeconds);
            owner = null;
        }
        public void Reset()
        {
            owner = null; availableAt = 0d; quietPeriodStarted = false;
            lastVisitOrder.Clear(); visitSequence = 0L;
        }
    }

    public sealed class NPCInteractionInputGate
    {
        private int consumedFrame = -1;
        public void Consume(int frame) { consumedFrame = frame; }
        public bool ReservesEquipment(int frame, bool dialogueOpen, bool candidateUsesE)
            => consumedFrame == frame || dialogueOpen || candidateUsesE;
    }
}
