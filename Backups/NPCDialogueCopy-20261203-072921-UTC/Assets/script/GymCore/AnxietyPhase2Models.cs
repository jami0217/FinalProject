using System;
using System.Collections.Generic;

namespace FinalProject.Gym.Core
{
    public interface IAnxietyReflectionPresenter
    {
        bool AllowModalReflection { get; }
    }

    [Serializable]
    public sealed class AnxietyReflectionSettings
    {
        public float firstReduction = 25f;
        public float secondReduction = 20f;
        public float laterReduction = 10f;
        public float reliefSeconds = 3f;
        public float charactersPerSecond = 18f;
        public float minimumLineSeconds = 2.5f;
        public float holdAfterTypingSeconds = 1.5f;
        public string[] firstThoughts = { "他剛剛是在幫我加油嗎？", "原來不是來嘲笑我的嗎？" };
        public string[] secondThoughts = { "其實好像也沒想像中可怕。" };
        public string[] laterThoughts = { "大家也許都在專注自己的練習。", "有人願意鼓勵我，我可以慢慢來。", "我不需要完美，也能安心地繼續練習。" };

        public AnxietyReflectionSettings NormalizedCopy()
        {
            AnxietyReflectionSettings copy = (AnxietyReflectionSettings)MemberwiseClone();
            copy.firstReduction = AnxietySettings.Clamp(firstReduction, 0f, 100f, 25f);
            copy.secondReduction = AnxietySettings.Clamp(secondReduction, 0f, 100f, 20f);
            copy.laterReduction = AnxietySettings.Clamp(laterReduction, 0f, 100f, 10f);
            copy.reliefSeconds = AnxietySettings.Clamp(reliefSeconds, 0.1f, 60f, 3f);
            copy.charactersPerSecond = AnxietySettings.Clamp(charactersPerSecond, 0f, 120f, 18f);
            copy.minimumLineSeconds = AnxietySettings.Clamp(minimumLineSeconds, 0.5f, 30f, 2.5f);
            copy.holdAfterTypingSeconds = AnxietySettings.Clamp(holdAfterTypingSeconds, 0.5f, 15f, 1.5f);
            copy.firstThoughts = Lines(firstThoughts, new[] { "他剛剛是在幫我加油嗎？", "原來不是來嘲笑我的嗎？" });
            copy.secondThoughts = Lines(secondThoughts, new[] { "其實好像也沒想像中可怕。" });
            copy.laterThoughts = Lines(laterThoughts, new[] { "我可以慢慢來。", "這裡也有人願意鼓勵我。" });
            return copy;
        }
        private static string[] Lines(string[] source, string[] fallback)
        {
            List<string> result = new List<string>();
            if (source != null) foreach (string line in source)
                if (!string.IsNullOrWhiteSpace(line) && !result.Contains(line)) result.Add(line.Trim());
            return result.Count > 0 ? result.ToArray() : fallback;
        }
    }

    public enum AnxietyReflectionPhase { Idle, Reflecting, Relieving }

    // Owned by the persistent AnxietyManager, never by a scene UI or a coroutine.
    public sealed class AnxietyReflectionModel
    {
        private sealed class Exchange { public string[] lines; public float reduction; }
        private readonly AnxietyReflectionSettings settings;
        private readonly HashSet<long> completed = new HashSet<long>();
        private readonly Queue<Exchange> pending = new Queue<Exchange>();
        private Exchange current;
        private float elapsed;
        private int laterIndex = -1;
        public int SuccessfulExchanges { get; private set; }
        public int LineIndex { get; private set; }
        public AnxietyReflectionPhase Phase { get; private set; }
        public bool IsBusy => current != null;
        public string CurrentLine => Phase == AnxietyReflectionPhase.Reflecting ? current.lines[LineIndex] : string.Empty;
        public int VisibleCharacters => settings.charactersPerSecond <= 0f ? int.MaxValue
            : Math.Min(CurrentLine.Length, (int)(elapsed * settings.charactersPerSecond));
        public AnxietyReflectionModel(AnxietyReflectionSettings configuration)
        { settings = (configuration ?? new AnxietyReflectionSettings()).NormalizedCopy(); }

        public bool CompleteDialogue(long token)
        {
            if (token <= 0 || !completed.Add(token)) return false;
            int count = ++SuccessfulExchanges;
            string[] lines = count == 1 ? settings.firstThoughts : settings.secondThoughts;
            if (count > 2) lines = new[] { settings.laterThoughts[laterIndex = (laterIndex + 1) % settings.laterThoughts.Length] };
            pending.Enqueue(new Exchange { lines = lines, reduction = count == 1 ? settings.firstReduction : count == 2 ? settings.secondReduction : settings.laterReduction });
            if (current == null) Next();
            return true;
        }

        // Returns only the reduction earned in this step. Reading cannot consume time
        // until a presenter has actually shown this line. A new line gets its own frame.
        public float Tick(float seconds, bool suspended, bool linePresented)
        {
            if (seconds < 0f || float.IsNaN(seconds) || float.IsInfinity(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds));
            if (!IsBusy || suspended) return 0f;
            if (Phase == AnxietyReflectionPhase.Reflecting)
            {
                if (!linePresented) return 0f;
                float typing = settings.charactersPerSecond > 0f ? CurrentLine.Length / settings.charactersPerSecond : 0f;
                float duration = Math.Max(settings.minimumLineSeconds, typing + settings.holdAfterTypingSeconds);
                elapsed = Math.Min(duration, elapsed + seconds);
                if (elapsed >= duration)
                {
                    elapsed = 0f;
                    if (++LineIndex >= current.lines.Length) Phase = AnxietyReflectionPhase.Relieving;
                }
                return 0f; // Relief starts on a subsequent step, after the last thought.
            }
            float before = Ease(elapsed / settings.reliefSeconds);
            elapsed = Math.Min(settings.reliefSeconds, elapsed + seconds);
            float reduction = current.reduction * (Ease(elapsed / settings.reliefSeconds) - before);
            if (elapsed >= settings.reliefSeconds) Next();
            return reduction;
        }
        private static float Ease(float t) => t * t * (3f - 2f * t);
        private void Next()
        {
            current = pending.Count > 0 ? pending.Dequeue() : null;
            LineIndex = 0; elapsed = 0f;
            Phase = current != null ? AnxietyReflectionPhase.Reflecting : AnxietyReflectionPhase.Idle;
        }
        public void Reset()
        { pending.Clear(); completed.Clear(); current = null; elapsed = 0f; LineIndex = 0; laterIndex = -1; SuccessfulExchanges = 0; Phase = AnxietyReflectionPhase.Idle; }
    }

    public readonly struct AnxietyGameplayModifiers
    {
        public readonly float ShakeIntensity, DifficultyModifier, PointerSpeedMultiplier, TimingWindowMultiplier, StaminaDrainMultiplier;
        public AnxietyGameplayModifiers(float value, AnxietySettings settings)
        {
            settings = (settings ?? new AnxietySettings()).NormalizedCopy();
            value = AnxietySettings.Clamp(value, 0f, 100f, 0f);
            float amount = Math.Max(0f, (value - settings.tenseThreshold) / (100f - settings.tenseThreshold));
            ShakeIntensity = value < settings.tenseThreshold ? 0f : 0.15f + 0.85f * amount;
            DifficultyModifier = 1f + amount * (settings.maximumDifficultyMultiplier - 1f);
            PointerSpeedMultiplier = Math.Min(1.5f, DifficultyModifier);
            TimingWindowMultiplier = Math.Max(0.65f, 1f - amount * settings.maximumTimingWindowReduction);
            StaminaDrainMultiplier = 1f + amount * 0.1f;
        }
    }
}
