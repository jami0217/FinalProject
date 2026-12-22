using System.Collections;
using System.Collections.Generic;
using FinalProject.Gym.NPC;
using UnityEngine;

namespace FinalProject.Gym.Core
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class GymGameBridge : MonoBehaviour
    {
        [SerializeField] private Player player;
        [SerializeField, Tooltip("Existing GymCoreCanvas / GymCoreUI. Empty finds one in this core's children, then this scene; never creates another Canvas.")]
        private GymCoreUI ui;
        [SerializeField] private GymStationDefinition[] stations = GymStationDefinition.Defaults();
        [SerializeField] private AnxietySettings anxietySettings = new AnxietySettings();
        [SerializeField] private AnxietyReflectionSettings reflectionSettings = new AnxietyReflectionSettings();
        [SerializeField] private bool freezeAnxietyDuringMinigames = true;
        [SerializeField] private bool createNpcSupportIfMissing = true;
        [SerializeField, Range(0, 10)] private int veteranCount = 3;
        [SerializeField] private NPCWander2D[] veteranCandidates;
        [SerializeField, Tooltip("Optional looks for automatically registered veteran A, B, etc. Explicit NPC portraits/dialogue take precedence.")]
        private NPCDialogueAppearance[] automaticDialogueAppearances = new NPCDialogueAppearance[0];
        [SerializeField] private VeteranApproachSettings automaticVeteranSettings = new VeteranApproachSettings();
        [SerializeField, Min(0.05f)] private float automaticVeteranSpeed = 0.8f;
        [SerializeField, Min(1), Tooltip("Completed stations needed before automatic NPCs approach. Old values below one are treated as one.")]
        private int automaticVeteranMinimumCompletedStations = 1;
        [SerializeField] private bool freezeVeteransDuringMinigames = true;
        [SerializeField, Min(0f), Tooltip("Repeat interval after an invitation or conversation ends. The return trip counts toward this time.")]
        private float encounterQuietSeconds = 4f;
        [SerializeField] private bool paused;
        private readonly List<GymVeteranNPC> veterans = new List<GymVeteranNPC>();
        private readonly List<OverthinkingManager> legacyThoughts = new List<OverthinkingManager>();
        private bool ownsContext;
        private bool savedHud;
        private bool playerLocked;
        private bool playerWasEnabled;
        private int nextVeteranName;
        private readonly NPCEncounterGate encounterGate = new NPCEncounterGate();
        public static GymGameBridge Instance { get; private set; }
        public Player Player => player;
        public GymGameManager Game { get; private set; }
        public GymProgressManager Progress { get; private set; }
        public AnxietyManager Anxiety { get; private set; }
        public NPCDialogueController Dialogue { get; private set; }
        public AnxietyEffectsController Effects { get; private set; }
        public GymCoreUI UI => ui;
        public GymVeteranNPC EncounterOwner { get; private set; }
        public bool NPCUsesInteractionKey => Dialogue != null && Dialogue.ConsumesEquipmentInteraction;
        public bool IsMinigameActive => Game != null && Game.IsMiniGameOpen;
        public bool IsDialogueOpen => (Dialogue != null && Dialogue.IsDialogueOpen)
            || (VisualNovelDialogueCoordinator.Current != null && VisualNovelDialogueCoordinator.Current.OwnsContext(this));
        public bool IsPaused => paused || Time.timeScale <= 0f;
        public bool IsTransforming => AdamGrowthSession.ExistingOn(Game)?.IsPresenting == true;
        public bool HasPendingTransformation => AdamGrowthSession.ExistingOn(Game)?.ShouldDelayVictory == true;
        public bool IsModal => IsPaused || IsDialogueOpen || IsTransforming || (Progress != null && Progress.AllCompleted);
        public bool IsVictoryVisible => Progress != null && Progress.AllCompleted && !IsMinigameActive && !IsDialogueOpen
            && !HasPendingTransformation;
        public bool ShouldFreezeVeterans => IsModal || (freezeVeteransDuringMinigames && IsMinigameActive);
        public GymVeteranNPC NearestAnxietySource => Nearest(false);
        public GymVeteranNPC NearestWaitingVeteran => Nearest(true);
        public float AnxietyNormalized => Anxiety != null ? Anxiety.AnxietyNormalized : 0f;
        public float GetDifficultyMultiplier() => Anxiety != null ? Anxiety.GetDifficultyMultiplier() : 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() { Instance = null; }
        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("Only one active GymGameBridge is allowed. This duplicate core component and its UI were disabled.", this);
                if (ui == null) ui = GetComponentInChildren<GymCoreUI>(true);
                if (ui != null) ui.gameObject.SetActive(false);
                enabled = false;
                return;
            }
            Instance = this;
            ownsContext = true;
            StartCoroutine(Initialize());
        }

        private IEnumerator Initialize()
        {
            if (!TryFindExistingUI(out GymCoreUI existingUI, out string uiError))
            {
                Debug.LogError(uiError + " Use Tools/Gym/Initialize NPC Overhead UI (Reuse Existing).", this);
                enabled = false;
                yield break;
            }
            ui = existingUI;
            Game = GymGameManager.EnsureInstance();
            Progress = Game.Progress;
            Progress.ConfigureStations(stations);
            Anxiety = Game.GetComponent<AnxietyManager>();
            if (Anxiety == null) Anxiety = Game.gameObject.AddComponent<AnxietyManager>();
            Anxiety.Configure(anxietySettings, freezeAnxietyDuringMinigames);
            Anxiety.ConfigureReflection(reflectionSettings);
            if (player == null) player = FindFirstObjectByType<Player>();
            if (player == null) Debug.LogWarning("Gym core needs the existing Player component. Assign Player in the Inspector.", this);
            ui.gameObject.SetActive(true);
            ui.ApplyFont();
            Dialogue = GetOrAdd<NPCDialogueController>();
            Effects = AnxietyEffectsController.EnsureInstance(Game);
            Effects.Bind(this, ui.vignette, GetComponent<AnxietyEffectsController>());
            ui.Bind(this);
            Dialogue.Bind(this, ui);
            Dialogue.FriendlyDialogueCompleted -= OnFriendlyDialogueCompleted;
            Dialogue.FriendlyDialogueCompleted += OnFriendlyDialogueCompleted;
            GetOrAdd<AnxietyHUD>().Bind(this, ui);
            GetOrAdd<GymProgressHUD>().Bind(this, ui);
            GetOrAdd<GymInnerThoughts>().Bind(this, ui.thoughtUI);
            savedHud = Game.UseExternalHud;
            Game.UseExternalHud = true;

            OverthinkingManager existing = FindFirstObjectByType<OverthinkingManager>();
            if (existing == null && createNpcSupportIfMissing)
            {
                GameObject support = NPCOverthinkingFactory.CreateSystemRoot();
                support.transform.SetParent(transform, true);
            }
            CollectLegacyThoughts();
            // NPCSpawner2D.Start creates its instances after scene loading.
            yield return null;
            CollectLegacyThoughts();
            List<NPCWander2D> candidates = new List<NPCWander2D>();
            if (veteranCandidates != null)
                foreach (NPCWander2D candidate in veteranCandidates)
                    if (candidate != null && candidate.isActiveAndEnabled && candidate.gameObject.scene == gameObject.scene
                        && !candidates.Contains(candidate)) candidates.Add(candidate);
            bool explicitCandidates = candidates.Count > 0;
            if (candidates.Count == 0)
            {
                foreach (NPCWander2D candidate in FindObjectsByType<NPCWander2D>(FindObjectsSortMode.None))
                    if (candidate.gameObject.scene == gameObject.scene) candidates.Add(candidate);
                candidates.Sort((a, b) =>
                {
                    int position = a.transform.position.x.CompareTo(b.transform.position.x);
                    return position != 0 ? position : a.GetInstanceID().CompareTo(b.GetInstanceID());
                });
            }
            // Preserve authored dialogue NPCs first; never replace their individual data with automatic appearances.
            List<GymVeteranNPC> authoredVeterans = new List<GymVeteranNPC>();
            foreach (GymVeteranNPC veteran in FindObjectsByType<GymVeteranNPC>(FindObjectsSortMode.None))
                if (veteran.isActiveAndEnabled && veteran.gameObject.scene == gameObject.scene) authoredVeterans.Add(veteran);
            authoredVeterans.Sort((a, b) =>
            {
                int data = (b.VisualNovelDialogue != null).CompareTo(a.VisualNovelDialogue != null);
                return data != 0 ? data : a.GetInstanceID().CompareTo(b.GetInstanceID());
            });
            foreach (GymVeteranNPC veteran in authoredVeterans) veteran.Initialize(this);
            if (!explicitCandidates)
            {
                List<NPCWander2D> spread = new List<NPCWander2D>();
                foreach (int index in NPCVeteranSelection.SpreadIndices(candidates.Count, veteranCount)) spread.Add(candidates[index]);
                // Fall back to every remaining candidate if a preferred NPC is already registered or disabled.
                foreach (NPCWander2D candidate in candidates) if (!spread.Contains(candidate)) spread.Add(candidate);
                candidates = spread;
            }
            foreach (NPCWander2D candidate in candidates)
            {
                if (veterans.Count >= veteranCount) break;
                if (!candidate.isActiveAndEnabled) continue;
                GymVeteranNPC veteran = candidate.GetComponent<GymVeteranNPC>();
                if (veteran == null)
                {
                    veteran = candidate.gameObject.AddComponent<GymVeteranNPC>();
                    veteran.ConfigureApproach(automaticVeteranSettings, automaticVeteranSpeed, automaticVeteranMinimumCompletedStations);
                }
                if (veteran.enabled) veteran.Initialize(this);
            }
            if (veterans.Count < veteranCount)
                Debug.LogWarning($"Only {veterans.Count}/{veteranCount} veteran NPCs registered. Check NPCSpawner2D or assign active Veteran Candidates.", this);
            RefreshInteractionLock();
        }

        // Read-only discovery is also used by the Editor repair tool. Ambiguity must be resolved
        // explicitly, otherwise a missing Inspector reference could create or bind the wrong UI.
        public bool TryFindExistingUI(out GymCoreUI existing, out string error)
        {
            existing = ui;
            error = null;
            if (existing == null)
            {
                GymCoreUI[] children = GetComponentsInChildren<GymCoreUI>(true);
                if (children.Length > 1) { error = "Multiple GymCoreUI components under " + name + ". Assign Ui explicitly."; return false; }
                if (children.Length == 1) existing = children[0];
            }
            if (existing == null)
            {
                foreach (GameObject root in gameObject.scene.GetRootGameObjects())
                    foreach (GymCoreUI candidate in root.GetComponentsInChildren<GymCoreUI>(true))
                    {
                        if (existing != null) { error = "Multiple GymCoreUI components in this scene. Assign Ui explicitly."; existing = null; return false; }
                        existing = candidate;
                    }
            }
            if (existing == null) { error = "No existing GymCoreUI in scene " + gameObject.scene.name + "."; return false; }
            if (existing.gameObject.scene != gameObject.scene || existing.GetComponent<Canvas>() == null
                || !(existing.transform is RectTransform))
            { error = "Ui must reference an existing Canvas with GymCoreUI in the same scene."; existing = null; return false; }
            return true;
        }

        private T GetOrAdd<T>() where T : Component
        { T component = GetComponent<T>(); return component != null ? component : gameObject.AddComponent<T>(); }
        private void OnFriendlyDialogueCompleted(long token) { if (Anxiety != null) Anxiety.CompleteFriendlyDialogue(token); }
        private void CollectLegacyThoughts()
        {
            foreach (OverthinkingManager manager in FindObjectsByType<OverthinkingManager>(FindObjectsSortMode.None))
            {
                if (manager.gameObject.scene != gameObject.scene || legacyThoughts.Contains(manager)) continue;
                legacyThoughts.Add(manager);
                manager.SetThoughtChannelSuppressed(this, true);
            }
        }
        public void RegisterVeteran(GymVeteranNPC veteran)
        {
            if (veteran == null || veterans.Contains(veteran)) return;
            int ordinal = nextVeteranName++;
            veteran.AssignAutomaticDisplayName(ordinal);
            if (automaticDialogueAppearances != null && ordinal < automaticDialogueAppearances.Length)
                veteran.AssignAutomaticDialogueAppearance(automaticDialogueAppearances[ordinal]);
            veterans.Add(veteran);
        }
        public void UnregisterVeteran(GymVeteranNPC veteran) { ReleaseEncounter(veteran); veterans.Remove(veteran); }
        public bool TryReserveEncounter(GymVeteranNPC requester)
        {
            // Minigames never start new visits even when movement freezing is disabled.
            if (requester == null || IsModal || IsMinigameActive || HasPendingTransformation
                || (Anxiety != null && Anxiety.HasReflection) || !requester.CanDiscoverPlayer) return false;
            if (EncounterOwner != null) return EncounterOwner == requester;
            GymVeteranNPC next = requester;
            foreach (GymVeteranNPC other in veterans)
            {
                if (other == null || other == requester || !other.CanDiscoverPlayer) continue;
                int priority = encounterGate.CompareVisitPriority(other.GetInstanceID(), next.GetInstanceID());
                if (priority < 0 || (priority == 0 && (other.PlayerDistance < next.PlayerDistance
                    || (Mathf.Approximately(other.PlayerDistance, next.PlayerDistance)
                        && other.GetInstanceID() < next.GetInstanceID())))) next = other;
            }
            if (next != requester || !encounterGate.TryAcquire(requester.GetInstanceID(), Time.timeAsDouble)) return false;
            EncounterOwner = requester;
            return true;
        }
        public void BeginEncounterQuietPeriod(GymVeteranNPC veteran)
        {
            if (veteran == null) return;
            encounterGate.BeginQuietPeriod(veteran.GetInstanceID(), Time.timeAsDouble, encounterQuietSeconds);
        }
        public void ReleaseEncounter(GymVeteranNPC veteran)
        {
            if (veteran == null || !encounterGate.IsOwner(veteran.GetInstanceID())) return;
            encounterGate.Release(veteran.GetInstanceID(), Time.timeAsDouble, encounterQuietSeconds);
            EncounterOwner = null;
        }
        private GymVeteranNPC Nearest(bool waiting)
        {
            GymVeteranNPC best = null;
            float distance = float.PositiveInfinity;
            foreach (GymVeteranNPC veteran in veterans)
                if (veteran != null && (waiting ? veteran.CanTalk : veteran.IsAnxietySource) && veteran.PlayerDistance < distance)
                { best = veteran; distance = veteran.PlayerDistance; }
            return best;
        }
        private void LateUpdate() { if (ownsContext) RefreshInteractionLock(); }
        public void RefreshInteractionLock()
        {
            if (!ownsContext || Game == null) return;
            Game.InteractionsBlocked = IsModal;
            bool shouldLock = IsModal && !IsMinigameActive;
            if (player != null)
            {
                if (shouldLock && !playerLocked) { playerWasEnabled = player.enabled; playerLocked = true; }
                if (shouldLock) player.enabled = false;
                else if (playerLocked) { player.enabled = playerWasEnabled; playerLocked = false; }
            }
            foreach (OverthinkingManager manager in legacyThoughts)
                if (manager != null) manager.SetRuntimeSuppressed(this, IsModal);
        }
        public void SetPaused(bool value) { paused = value; RefreshInteractionLock(); }
        public void RestartRound()
        {
            if (Game == null) return;
            paused = false;
            if (Dialogue != null) Dialogue.Cancel();
            Game.ResetForNewRound();
            Progress.ConfigureStations(stations);
            Anxiety.ResetRound();
            foreach (GymVeteranNPC veteran in veterans) if (veteran != null) veteran.ResetForNewRound();
            encounterGate.Reset(); EncounterOwner = null;
            GetOrAdd<GymInnerThoughts>().ResetRound();
            foreach (OverthinkingManager manager in legacyThoughts) if (manager != null) manager.ResetState();
            RefreshInteractionLock();
        }
        private void OnDisable()
        {
            if (!ownsContext) return;
            StopAllCoroutines();
            if (Dialogue != null) Dialogue.Cancel();
            if (ui != null) { ui.HideWindows(); ui.gameObject.SetActive(false); }
            if (Dialogue != null) Dialogue.FriendlyDialogueCompleted -= OnFriendlyDialogueCompleted;
            if (Effects != null) Effects.Unbind(this);
            for (int i = veterans.Count - 1; i >= 0; i--) if (veterans[i] != null) veterans[i].Unbind();
            veterans.Clear();
            encounterGate.Reset(); EncounterOwner = null;
            foreach (OverthinkingManager manager in legacyThoughts) if (manager != null)
            { manager.SetThoughtChannelSuppressed(this, false); manager.SetRuntimeSuppressed(this, false); }
            legacyThoughts.Clear();
            if (playerLocked && player != null) player.enabled = playerWasEnabled;
            playerLocked = false;
            if (Game != null) { Game.UseExternalHud = savedHud; Game.InteractionsBlocked = false; }
            if (Instance == this) Instance = null;
            ownsContext = false;
        }
    }
}
