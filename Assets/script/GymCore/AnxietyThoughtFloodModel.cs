using System;
using System.Collections.Generic;

namespace FinalProject.Gym.Core
{
    [Serializable]
    public sealed class AnxietyThoughtFloodSettings
    {
        public bool enabled = true;
        public float startAnxiety = 50f;
        public float fullAnxiety = 90f;
        public int maximumVisible = 30;
        public float slowInterval = 1.2f;
        public float fastInterval = 0.12f;
        public float lifetime = 7f;
        public float fontSize = 28f;
    }

    public readonly struct AnxietyThoughtCell
    {
        public readonly float MinX, MinY, MaxX, MaxY;
        public AnxietyThoughtCell(float minX, float minY, float maxX, float maxY)
        { MinX = minX; MinY = minY; MaxX = maxX; MaxY = maxY; }
    }

    public static class AnxietyThoughtFloodLayout
    {
        // Complete normalized rows, including a shorter last row: no overlap or empty corner at 90.
        public static AnxietyThoughtCell Cell(int index, int count, float width, float height)
        {
            if (count < 1 || index < 0 || index >= count) throw new ArgumentOutOfRangeException(nameof(index));
            float aspect = Math.Max(0.25f, Math.Max(1f, width) / Math.Max(1f, height));
            int columns = Math.Max(1, Math.Min(count, (int)Math.Floor(Math.Sqrt(count * aspect / 1.5f) + 0.5)));
            int rows = (count + columns - 1) / columns;
            int row = index / columns, column = index % columns;
            int rowColumns = Math.Min(columns, count - row * columns);
            return new AnxietyThoughtCell((float)column / rowColumns, 1f - (float)(row + 1) / rows,
                (float)(column + 1) / rowColumns, 1f - (float)row / rows);
        }
    }

    // No NPC, dialogue, anxiety mutations or Unity objects: presentation only.
    public sealed class AnxietyThoughtFloodModel
    {
        public sealed class Slot
        {
            public string Text { get; internal set; }
            public float Age { get; internal set; }
            public float Duration { get; internal set; }
            public int Revision { get; internal set; }
            public bool Visible => Text != null;
        }

        private readonly Random random;
        private readonly List<Slot> slots = new List<Slot>();
        private readonly List<string> lines = new List<string>();
        private readonly List<int> bag = new List<int>();
        private string[] suppliedLines = Array.Empty<string>();
        private int bagPosition, revision;
        private float untilSpawn;
        private string lastLine;

        public AnxietyThoughtFloodModel(int? seed = null)
        { random = seed.HasValue ? new Random(seed.Value) : new Random(); }
        public IReadOnlyList<Slot> Slots => slots;
        public int ActiveCount { get; private set; }
        public int TargetCount { get; private set; }
        public int UniqueLineCount => lines.Count;
        public float Intensity { get; private set; }
        public float SpawnInterval { get; private set; }

        public void Tick(float anxiety, float deltaTime, string[] content, AnxietyThoughtFloodSettings settings, bool suspended = false)
        {
            SynchronizeLines(content);
            int capacity = Math.Max(1, Math.Min(60, settings.maximumVisible));
            if (capacity != slots.Count)
            {
                Clear(); slots.Clear();
                for (int i = 0; i < capacity; i++) slots.Add(new Slot());
            }
            float start = Clamp(Finite(settings.startAnxiety, 50f), 0f, 99f);
            float full = Clamp(Finite(settings.fullAnxiety, 90f), start + 1f, 100f);
            if (!settings.enabled || suspended || lines.Count == 0 || !IsFinite(anxiety) || anxiety <= start)
            { Clear(); return; }

            Intensity = Clamp((anxiety - start) / (full - start), 0f, 1f);
            TargetCount = 1 + (int)Math.Floor(Intensity * (capacity - 1));
            float slow = Math.Max(0.05f, Finite(settings.slowInterval, 1.2f));
            float fast = Clamp(Finite(settings.fastInterval, 0.12f), 0.05f, slow);
            SpawnInterval = slow + (fast - slow) * Intensity;
            float lifetime = Math.Max(1f, Finite(settings.lifetime, 7f));
            float delta = Clamp(Finite(deltaTime, 0f), 0f, 1f);

            // A decreasing value also clears excess thoughts; they never remain stuck at full density.
            while (ActiveCount > TargetCount)
            {
                Slot oldest = null;
                foreach (Slot slot in slots)
                    if (slot.Visible && (oldest == null || slot.Age > oldest.Age)) oldest = slot;
                oldest.Text = null; ActiveCount--;
            }
            foreach (Slot slot in slots)
            {
                if (!slot.Visible) continue;
                slot.Age += delta;
                if (slot.Age >= slot.Duration) Reveal(slot, lifetime);
            }

            untilSpawn = Math.Min(untilSpawn, SpawnInterval) - delta;
            // At 90 (or a configured full threshold), fill every slot without a catch-up delay.
            if (Intensity >= 1f && ActiveCount < TargetCount)
            {
                while (ActiveCount < TargetCount) Spawn(lifetime);
                untilSpawn = SpawnInterval;
            }
            while (untilSpawn <= 0f)
            {
                if (ActiveCount >= TargetCount)
                {
                    Slot oldest = null;
                    foreach (Slot slot in slots)
                        if (slot.Visible && (oldest == null || slot.Age > oldest.Age)) oldest = slot;
                    oldest.Text = null; ActiveCount--;
                }
                Spawn(lifetime);
                untilSpawn += SpawnInterval;
            }
        }

        public void Clear()
        {
            foreach (Slot slot in slots) { slot.Text = null; slot.Age = 0f; }
            ActiveCount = TargetCount = 0; Intensity = 0f; untilSpawn = 0f;
        }

        private void Spawn(float lifetime)
        {
            int freeIndex = random.Next(slots.Count - ActiveCount);
            foreach (Slot slot in slots)
            {
                if (slot.Visible || freeIndex-- != 0) continue;
                Reveal(slot, lifetime); ActiveCount++; return;
            }
        }

        private void Reveal(Slot slot, float lifetime)
        {
            string previous = slot.Text;
            if (bagPosition >= bag.Count) Shuffle();
            // Avoid repeating either the previous popup or the same slot when alternatives exist.
            for (int i = bagPosition; i < bag.Count; i++)
            {
                string candidate = lines[bag[i]];
                if (lines.Count > 1 && (candidate == lastLine || candidate == previous)) continue;
                int swap = bag[bagPosition]; bag[bagPosition] = bag[i]; bag[i] = swap; break;
            }
            slot.Text = lastLine = lines[bag[bagPosition++]];
            slot.Age = 0f;
            // Stagger renewal even when all thirty thoughts appear in the same frame at 90.
            slot.Duration = lifetime * (0.8f + (float)random.NextDouble() * 0.4f);
            slot.Revision = ++revision;
        }

        private void SynchronizeLines(string[] content)
        {
            int count = content == null ? 0 : content.Length;
            bool changed = count != suppliedLines.Length;
            for (int i = 0; !changed && i < count; i++) changed = content[i] != suppliedLines[i];
            if (!changed) return;
            suppliedLines = content == null ? Array.Empty<string>() : (string[])content.Clone();
            lines.Clear();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string value in suppliedLines)
            {
                if (string.IsNullOrWhiteSpace(value)) continue;
                string line = value.Trim();
                if (seen.Add(line)) lines.Add(line);
            }
            bag.Clear(); bagPosition = 0; lastLine = null; Clear();
        }
        private void Shuffle()
        {
            bag.Clear();
            for (int i = 0; i < lines.Count; i++) bag.Add(i);
            for (int i = bag.Count - 1; i > 0; i--)
            { int j = random.Next(i + 1); int swap = bag[i]; bag[i] = bag[j]; bag[j] = swap; }
            bagPosition = 0;
        }
        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static float Finite(float value, float fallback) => IsFinite(value) ? value : fallback;
        private static float Clamp(float value, float min, float max) => Math.Max(min, Math.Min(max, value));
    }
}
