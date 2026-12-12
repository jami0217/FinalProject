using System.Collections.Generic;

namespace FinalProject.Gym.Core
{
    // Stores presentation milestones only. Equipment IDs/counts remain owned by GymProgressManager.
    public sealed class AdamTransformationModel
    {
        private readonly Queue<int> pending = new Queue<int>();
        public bool Initialized { get; private set; }
        public int AchievedStage { get; private set; }
        public int PresentedStage { get; private set; }
        public int PendingCount => pending.Count;
        public bool HasPending => pending.Count > 0;
        public static int StageForCount(int completed) => completed >= 4 ? 2 : completed >= 2 ? 1 : 0;

        public void RestoreFromProgressSilently(int completed)
        {
            Initialized = true;
            AchievedStage = PresentedStage = StageForCount(completed);
            pending.Clear();
        }

        public void ObserveProgress(int completed)
        {
            if (!Initialized) { RestoreFromProgressSilently(completed); return; }
            int next = StageForCount(completed);
            // A gained appearance lasts for this round, even if an Inspector counting option changes.
            while (AchievedStage < next) pending.Enqueue(++AchievedStage);
        }

        public bool TryBeginTransformation(out int stage)
        {
            stage = PresentedStage;
            if (pending.Count == 0) return false;
            stage = pending.Dequeue();
            // Commit at the start: an interrupted presentation restores silently, never replays.
            PresentedStage = stage;
            return true;
        }

        public void Reset()
        {
            Initialized = true;
            AchievedStage = PresentedStage = 0;
            pending.Clear();
        }
    }
}
