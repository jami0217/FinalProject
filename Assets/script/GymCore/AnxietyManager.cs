using System;
using System.Collections.Generic;
using FinalProject.Gym.NPC;
using UnityEngine;

namespace FinalProject.Gym.Core
{
    [DisallowMultipleComponent]
    public sealed class AnxietyManager : MonoBehaviour
    {
        [SerializeField] private AnxietySettings settings = new AnxietySettings();
        [SerializeField] private bool freezeDuringMinigames = true;
        private AnxietyModel model;
        [SerializeField] private AnxietyReflectionSettings reflectionSettings = new AnxietyReflectionSettings();
        private AnxietyReflectionModel reflection;
        private readonly HashSet<long> dialogueTokens = new HashSet<long>();
        private long nextDialogueToken;
        private MonoBehaviour presenter;
        private ThoughtBubbleUI thoughtView;
        private string presentedLine;
        private int consecutiveMistakes;
        private bool applicationPaused;
#if UNITY_EDITOR
        public bool HoldValueForEditorTesting { get; set; }
#endif
        public event Action<float> OnAnxietyChanged;
        public event Action<AnxietyGameplayModifiers> GameplayModifiersChanged;
        public event Action<int> FriendlyExchangeCompleted;
        public float Value => Model.Value;
        public float AnxietyNormalized => Model.Normalized;
        public string LevelLabel => Value < settings.tenseThreshold ? "平穩" : Value < settings.anxiousThreshold ? "緊張"
            : Value < settings.highThreshold ? "焦慮" : "高焦慮";
        public AnxietySettings Settings => settings;
        public static AnxietyManager Current => GymGameManager.Instance != null ? GymGameManager.Instance.GetComponent<AnxietyManager>() : null;
        public bool HasReflection => Reflection.IsBusy;
        public int SuccessfulExchanges => Reflection.SuccessfulExchanges;
        public AnxietyReflectionPhase ReflectionPhase => Reflection.Phase;
        public AnxietyGameplayModifiers GameplayModifiers => new AnxietyGameplayModifiers(Value, settings);
        public float ShakeIntensity => GameplayModifiers.ShakeIntensity;
        public float DifficultyModifier => GameplayModifiers.DifficultyModifier;
        private AnxietyReflectionModel Reflection => reflection ?? (reflection = new AnxietyReflectionModel(reflectionSettings));
        private AnxietyModel Model
        {
            get
            {
                if (model == null) { settings = (settings ?? new AnxietySettings()).NormalizedCopy(); model = new AnxietyModel(settings); }
                return model;
            }
        }
        private void Update()
        {
#if UNITY_EDITOR
            if (HoldValueForEditorTesting && !HasReflection) return;
#endif
            GymGameBridge bridge = GymGameBridge.Instance;
            bool paused = applicationPaused || Time.timeScale <= 0f
                || (bridge != null && (bridge.IsPaused || (bridge.IsModal && !ModalReflectionAllowed)));
            bool minigame = bridge != null && bridge.IsMinigameActive;
            float previous = Value;
            if (HasReflection)
            {
                bool shown = thoughtView != null && thoughtView.CanDisplay && thoughtView.IsManagedBy(this)
                    && presentedLine == Reflection.CurrentLine;
                float reduction = Reflection.Tick(Time.deltaTime, paused || minigame, shown);
                Model.SetValue(Value - reduction);
                if (!HasReflection) { Model.BeginReassurance(); if (thoughtView != null) thoughtView.HideManaged(this); }
            }
            else if (bridge != null)
                Model.Tick(Time.deltaTime, bridge.NearestAnxietySource != null, paused || (freezeDuringMinigames && minigame));
            // With no core (e.g. standalone Treadmill scene), retain the shared value rather than reset it.
            if (previous != Value) NotifyChanged(previous);
        }
        public void Configure(AnxietySettings configuration, bool freezeInMinigames = true)
        {
            if (model != null) return; // Preserve a round when moving between scenes.
            settings = (configuration ?? new AnxietySettings()).NormalizedCopy();
            freezeDuringMinigames = freezeInMinigames;
        }
        public void ConfigureReflection(AnxietyReflectionSettings configuration)
        {
            if (reflection != null && reflection.SuccessfulExchanges > 0) return;
            reflectionSettings = (configuration ?? new AnxietyReflectionSettings()).NormalizedCopy();
            reflection = new AnxietyReflectionModel(reflectionSettings);
        }
        public long AllocateDialogueToken() { long token = ++nextDialogueToken; dialogueTokens.Add(token); return token; }
        public void CancelDialogueToken(long token) { dialogueTokens.Remove(token); }
        public bool CompleteFriendlyDialogue(long token)
        {
            if (!dialogueTokens.Remove(token) || !Reflection.CompleteDialogue(token)) return false;
            FriendlyExchangeCompleted?.Invoke(SuccessfulExchanges);
            return true;
        }
        private bool ModalReflectionAllowed => presenter != null && presenter.isActiveAndEnabled
            && presenter is IAnxietyReflectionPresenter policy && policy.AllowModalReflection;
        public void BindReflectionPresenter(MonoBehaviour owner, ThoughtBubbleUI view)
        {
            if (thoughtView != null && thoughtView != view) thoughtView.HideManaged(this);
            presenter = owner; thoughtView = view; presentedLine = null;
        }
        public void UnbindReflectionPresenter(MonoBehaviour owner)
        {
            if (presenter != owner) return;
            if (thoughtView != null) thoughtView.HideManaged(this);
            presenter = null; thoughtView = null; presentedLine = null;
        }
        public void PresentReflection(MonoBehaviour owner)
        {
            if (presenter != owner || thoughtView == null) return;
            GymGameBridge bridge = GymGameBridge.Instance;
            if (Reflection.Phase == AnxietyReflectionPhase.Reflecting && !applicationPaused && thoughtView.CanDisplay
                && bridge != null && !bridge.IsPaused && (!bridge.IsModal || ModalReflectionAllowed) && !bridge.IsMinigameActive)
            {
                thoughtView.ShowManaged(Reflection.CurrentLine, Reflection.VisibleCharacters, this);
                presentedLine = Reflection.CurrentLine;
            }
            else { thoughtView.HideManaged(this); presentedLine = null; }
        }
        public void ReportGameplayMistake()
        {
            if (HasReflection) return; // Do not undermine the narrative's held value or exact relief amount.
            if (++consecutiveMistakes >= settings.mistakesBeforeIncrease) SetValue(Value + settings.mistakeIncrease);
        }
        public void ReportGameplaySuccess()
        {
            consecutiveMistakes = 0;
            if (!HasReflection) SetValue(Value - settings.successReduction);
        }
        public void ResetRound()
        {
            float previous = Value;
            Model.Reset(); Reflection.Reset(); dialogueTokens.Clear(); consecutiveMistakes = 0;
            if (thoughtView != null) thoughtView.HideManaged(this);
            presentedLine = null;
            GymAudioManager.Instance?.StopAnxietyHeartbeat();
            NotifyChanged(previous, false);
        }
        public float GetDifficultyMultiplier() => Model.GetDifficultyMultiplier();
        public void SetValue(float value) { float previous = Value; Model.SetValue(value); NotifyChanged(previous); }
        private void NotifyChanged(float previous, bool notifyAudio = true)
        {
            if (notifyAudio && Value > previous) GymAudioManager.Instance?.ReportAnxietyIncrease();
            OnAnxietyChanged?.Invoke(Value); GameplayModifiersChanged?.Invoke(GameplayModifiers);
        }
        private void OnApplicationPause(bool value) { applicationPaused = value; }
        private void OnValidate()
        {
            settings = (settings ?? new AnxietySettings()).NormalizedCopy();
            reflectionSettings = (reflectionSettings ?? new AnxietyReflectionSettings()).NormalizedCopy();
        }
    }
}
