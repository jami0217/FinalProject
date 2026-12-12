using System;
using UnityEngine;

namespace FinalProject.Gym.Core
{
    // Lives on the EXISTING persistent GymGameManager; never stores a second equipment completion list.
    [DisallowMultipleComponent]
    public sealed class AdamGrowthSession : MonoBehaviour
    {
        private readonly AdamTransformationModel model = new AdamTransformationModel();
        private GymProgressManager progress;
        private MonoBehaviour presenter, presentingOwner;
        private bool countSkippedAsCompleted = true;
        private int boundRound = -1;
        public event Action SessionReset;
        public int AchievedStage => model.AchievedStage;
        public int PresentedStage => model.PresentedStage;
        public int PendingCount => model.PendingCount;
        public bool HasPending => model.HasPending;
        public bool IsPresenting => isActiveAndEnabled && presentingOwner != null && presentingOwner.isActiveAndEnabled;
        public bool HasPresenter => isActiveAndEnabled && presenter != null && presenter.isActiveAndEnabled;
        public bool ShouldDelayVictory => HasPresenter && (HasPending || IsPresenting);
        public bool AllowReflectionBeforeVictory => progress != null && progress.AllCompleted && ShouldDelayVictory && !IsPresenting;
        public int EligibleCompletedCount => progress != null ? progress.GetCompletedCount(countSkippedAsCompleted) : 0;

        public static AdamGrowthSession ExistingOn(GymGameManager game)
        { return game != null ? game.GetComponent<AdamGrowthSession>() : null; }

        public static AdamGrowthSession EnsureOn(GymGameManager game)
        {
            if (game == null) return null;
            AdamGrowthSession session = ExistingOn(game);
            if (session == null) session = game.gameObject.AddComponent<AdamGrowthSession>();
            session.Bind(game.Progress);
            return session;
        }

        private void OnEnable()
        {
            GymGameManager game = GetComponent<GymGameManager>();
            if (game != null) Bind(game.Progress);
        }

        private void Bind(GymProgressManager existing)
        {
            if (progress == existing) return;
            Unsubscribe(); progress = existing;
            if (progress == null) return;
            progress.ProgressChanged += OnProgressChanged;
            progress.RoundReset += OnRoundReset;
            if (model.Initialized)
            {
                if (boundRound >= 0 && boundRound != progress.RoundVersion) model.RestoreFromProgressSilently(EligibleCompletedCount);
                else model.ObserveProgress(EligibleCompletedCount);
            }
            boundRound = progress.RoundVersion;
        }

        public bool RegisterPresenter(MonoBehaviour owner, bool includeSkipped)
        {
            if (owner == null || (HasPresenter && presenter != owner)) return false;
            presenter = owner;
            SetCountingPolicy(owner, includeSkipped);
            return true;
        }

        public void SetCountingPolicy(MonoBehaviour owner, bool includeSkipped)
        {
            if (presenter != owner) return;
            bool changed = countSkippedAsCompleted != includeSkipped;
            countSkippedAsCompleted = includeSkipped;
            if (!model.Initialized) model.RestoreFromProgressSilently(EligibleCompletedCount);
            else if (changed) model.ObserveProgress(EligibleCompletedCount);
        }

        public bool TryBeginTransformation(MonoBehaviour owner, out int stage)
        {
            stage = PresentedStage;
            if (presenter != owner || IsPresenting || !model.TryBeginTransformation(out stage)) return false;
            presentingOwner = owner;
            return true;
        }

        public bool TryBeginPreview(MonoBehaviour owner)
        {
            if (presenter != owner || IsPresenting || HasPending) return false;
            presentingOwner = owner;
            return true;
        }

        public void ReleasePresentation(MonoBehaviour owner)
        { if (presentingOwner == owner) presentingOwner = null; }
        public void UnregisterPresenter(MonoBehaviour owner)
        { ReleasePresentation(owner); if (presenter == owner) presenter = null; }
        private void OnProgressChanged() { if (model.Initialized) model.ObserveProgress(EligibleCompletedCount); }
        private void OnRoundReset()
        { boundRound = progress.RoundVersion; model.Reset(); presentingOwner = null; SessionReset?.Invoke(); }
        private void Unsubscribe()
        {
            if (progress == null) return;
            progress.ProgressChanged -= OnProgressChanged; progress.RoundReset -= OnRoundReset;
        }
        private void OnDisable() { Unsubscribe(); progress = null; presentingOwner = null; presenter = null; }
    }
}
