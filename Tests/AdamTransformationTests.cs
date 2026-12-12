using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FinalProject.Gym.Core;
using UnityEngine;

public static class AdamTransformationTests
{
    private static int checks;
    public static int Main()
    {
        try
        {
            AllEquipmentOrders(); PendingAndSceneReturns(); PreviewAndReset(); SkippedPolicy(); RepeatedEnable(); ReflectionBeforeVictory(); TreadmillCompletionAdapter(); LegacyStationIds();
            Console.WriteLine($"PASS: {checks} Adam growth assertions using real progress/session/model/treadmill scripts (120 equipment orders, legacy IDs, repeats, deferred milestones, scene presenters, interruption, preview, skip metadata, reset, reflection-before-victory and subscription lifetime; no native Unity rendering).");
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }

    private static (GymGameManager game, GymProgressManager progress, AdamGrowthSession session, MonoBehaviour owner) Create(bool includeSkipped = true)
    {
        var game = new GameObject().AddComponent<GymGameManager>();
        var session = AdamGrowthSession.EnsureOn(game);
        var owner = new GameObject().AddComponent<MonoBehaviour>();
        Check(session.RegisterPresenter(owner, includeSkipped), "One presenter binds to the existing game session");
        return (game, game.Progress, session, owner);
    }
    private static IEnumerable<string[]> Permutations(string[] values, int start = 0)
    {
        if (start == values.Length) { yield return (string[])values.Clone(); yield break; }
        for (int i = start; i < values.Length; i++)
        {
            (values[start], values[i]) = (values[i], values[start]);
            foreach (string[] next in Permutations(values, start + 1)) yield return next;
            (values[start], values[i]) = (values[i], values[start]);
        }
    }
    private static void AllEquipmentOrders()
    {
        int orders = 0;
        foreach (string[] order in Permutations(GymStationDefinition.Defaults().Select(s => s.id).ToArray()))
        {
            orders++; var f = Create(); int wins = 0, transforms = 0;
            f.progress.AllStationsCompleted += () => wins++;
            for (int i = 0; i < order.Length; i++)
            {
                f.progress.StartStation(order[i]);
                Check(f.progress.CompleteStation(order[i]), "Each different station completes once");
                Check(!f.progress.CompleteStation(order[i]), "Replaying a completed station cannot advance a second time");
                Check(f.progress.CompletedCount == i + 1, "The official unique count remains the only completion authority");
                int expected = AdamTransformationModel.StageForCount(i + 1);
                Check(f.session.AchievedStage == expected, "Stage thresholds are independent of equipment order");
                if (i == 1 || i == 3)
                {
                    Check(f.session.TryBeginTransformation(f.owner, out int stage) && stage == expected, "Exactly the second and fourth stations trigger their respective stage");
                    Check(f.session.ShouldDelayVictory && f.session.IsPresenting, "The presentation owns its modal interval");
                    f.session.ReleasePresentation(f.owner); transforms++;
                }
                Check(!f.session.TryBeginTransformation(f.owner, out _), "A handled stage never plays again on another event/frame");
            }
            Check(transforms == 2 && f.session.PresentedStage == 2, "Five stations retain stage two, with no third transformation");
            Check(wins == 1 && f.progress.AllCompleted && !f.session.ShouldDelayVictory, "Existing 5/5 victory remains available after the effects");
        }
        Check(orders == 120, "All five-equipment completion orders were exercised");
    }
    private static void PendingAndSceneReturns()
    {
        var f = Create();
        f.session.UnregisterPresenter(f.owner); // Original player unloads for a Single-mode minigame.
        foreach (var station in f.progress.Stations.Take(4)) f.progress.CompleteStation(station.id);
        Check(f.session.PendingCount == 2 && f.session.PresentedStage == 0, "Milestones reached without a gym player stay queued in the existing persistent manager");
        Check(!f.session.ShouldDelayVictory, "An absent/disabled presenter cannot hide another scene's UI indefinitely");
        var returned = new GameObject().AddComponent<MonoBehaviour>();
        Check(AdamGrowthSession.EnsureOn(f.game) == f.session, "Returning to gym reuses the exact session component");
        Check(f.session.RegisterPresenter(returned, true), "The new scene player can present the queued effects");
        Check(f.session.TryBeginTransformation(returned, out int stage) && stage == 1, "Queued stages keep their order");
        f.session.UnregisterPresenter(returned); // Scene changes during the first effect, before it finishes.
        Check(f.session.PresentedStage == 1 && f.session.PendingCount == 1, "An interrupted stage is committed once; future stages remain queued");
        Check(f.session.RegisterPresenter(f.owner, true), "The restored player can bind again");
        Check(f.session.TryBeginTransformation(f.owner, out stage) && stage == 2, "Only the remaining fourth-station effect plays after interruption");
        f.session.ReleasePresentation(f.owner);
        for (int i = 0; i < 5; i++)
        { f.session.UnregisterPresenter(f.owner); f.session.RegisterPresenter(f.owner, true); Check(f.session.PresentedStage == 2 && !f.session.HasPending, "Repeated dialogue/gym presenter returns preserve the final appearance silently"); }
    }
    private static void PreviewAndReset()
    {
        var f = Create();
        Check(f.session.TryBeginPreview(f.owner), "An idle session allows an Editor-only visual preview");
        Check(f.progress.CompletedCount == 0 && f.session.AchievedStage == 0 && f.session.PresentedStage == 0, "Preview never changes task or milestone progress");
        Check(!f.session.TryBeginPreview(f.owner), "Only one presentation may claim the player");
        f.session.ReleasePresentation(f.owner);
        foreach (var station in f.progress.Stations) f.progress.CompleteStation(station.id);
        Check(f.session.PendingCount == 2 && f.session.ShouldDelayVictory, "If several stations complete before returning, the original victory waits for the two pending effects");
        Check(!f.session.TryBeginPreview(f.owner), "Preview cannot consume or bypass pending real milestones");
        int resetEvents = 0; f.session.SessionReset += () => resetEvents++;
        int previousRound = f.progress.RoundVersion;
        f.progress.ResetRound();
        Check(f.progress.RoundVersion == previousRound + 1 && f.progress.CompletedCount == 0, "Existing new-round API resets its own progress");
        Check(resetEvents == 1 && f.session.PresentedStage == 0 && f.session.PendingCount == 0 && !f.session.IsPresenting,
            "The same reset clears the appearance, queue and modal owner");
        f.progress.CompleteStation("Dumbbell"); f.progress.CompleteStation("Treadmill");
        Check(f.session.TryBeginTransformation(f.owner, out int stage) && stage == 1, "The new round can transform at two stations again");
    }
    private static void SkippedPolicy()
    {
        var included = Create();
        included.progress.CompleteStation("Dumbbell"); included.progress.SkipStation("Treadmill");
        Check(included.session.AchievedStage == 1, "Default counting includes skipped equipment in official progress");
        Check(included.progress.GetCompletionSource("Treadmill") == GymStationCompletionSource.Skipped, "Provenance is available without a second completion list");
        Check(!included.progress.CompleteStation("Treadmill") && included.progress.GetCompletionSource("Treadmill") == GymStationCompletionSource.Skipped,
            "A replay cannot rewrite a completed station's skip origin");
        included.session.TryBeginTransformation(included.owner, out _); included.session.ReleasePresentation(included.owner);
        included.session.SetCountingPolicy(included.owner, false);
        Check(included.session.PresentedStage == 1 && !included.session.HasPending && included.session.EligibleCompletedCount == 1,
            "Changing counting policy never removes a body stage already earned in this round");
        var excluded = Create(false);
        excluded.progress.CompleteStation("Dumbbell"); excluded.progress.SkipStation("Treadmill");
        Check(excluded.progress.CompletedCount == 2 && excluded.session.EligibleCompletedCount == 1 && !excluded.session.HasPending,
            "Excluding skipped equipment affects only transformation eligibility, never official 5/5");
        excluded.progress.CompleteStation("Squat");
        Check(excluded.session.HasPending && excluded.session.AchievedStage == 1, "Two actual workouts still unlock stage one");
        excluded.progress.ResetRound();
        Check(excluded.progress.GetCompletedCount(false) == 0, "New-round reset clears provenance together with completion");
        Check(!excluded.progress.SkipStation("unregistered"), "Unknown IDs never count as skipped/completed equipment");

        var game = new GameObject().AddComponent<GymGameManager>();
        game.Progress.CompleteStation("Dumbbell"); game.Progress.SkipStation("Treadmill");
        var session = AdamGrowthSession.EnsureOn(game);
        var owner = new GameObject().AddComponent<MonoBehaviour>();
        session.RegisterPresenter(owner, false);
        Check(session.PresentedStage == 0 && !session.HasPending, "Initial silent restore respects the configured skip policy before choosing an appearance");
        game.Progress.CompleteStation("Squat");
        Check(session.HasPending, "A later genuine threshold still queues after a silent initialization");
    }
    private static void RepeatedEnable()
    {
        var f = Create(); int resetCalls = 0;
        f.session.SessionReset += () => resetCalls++;
        for (int i = 0; i < 12; i++)
        {
            f.session.enabled = false; Invoke(f.session, "OnDisable");
            f.session.enabled = true; Invoke(f.session, "OnEnable");
            f.session.RegisterPresenter(f.owner, true);
        }
        f.progress.CompleteStation("Dumbbell"); f.progress.CompleteStation("Treadmill");
        Check(f.session.PendingCount == 1, "Repeated enables do not add repeated threshold presentations");
        Check(!f.session.RegisterPresenter(new GameObject().AddComponent<MonoBehaviour>(), true), "A second live presenter cannot steal the player");
        f.progress.ResetRound();
        Check(resetCalls == 1, "Repeated enables retain only one live reset subscription");
        f.progress.CompleteStation("Dumbbell"); f.progress.CompleteStation("Treadmill");
        f.session.TryBeginTransformation(f.owner, out _); f.session.ReleasePresentation(f.owner);
        f.session.enabled = false; Invoke(f.session, "OnDisable");
        f.progress.ResetRound(); // Reset happens while this optional service is disabled.
        f.session.enabled = true; Invoke(f.session, "OnEnable"); f.session.RegisterPresenter(f.owner, true);
        Check(f.session.PresentedStage == 0 && !f.session.HasPending, "Round generation catches a reset missed while the service was disabled");
    }
    private static void ReflectionBeforeVictory()
    {
        var f = Create();
        Check(!f.session.AllowReflectionBeforeVictory, "Normal gym reflection behavior stays unchanged");
        foreach (var station in f.progress.Stations) f.progress.CompleteStation(station.id);
        Check(f.session.AllowReflectionBeforeVictory, "A last-station reflection may finish before pending growth effects and victory");
        var reflection = new AnxietyReflectionModel(new AnxietyReflectionSettings());
        Check(reflection.CompleteDialogue(41), "Friendly dialogue produces the existing reflection sequence");
        float relief = 0f;
        for (int i = 0; i < 1000 && reflection.IsBusy; i++)
        {
            bool reading = reflection.Phase == AnxietyReflectionPhase.Reflecting;
            float amount = reflection.Tick(0.05f, f.progress.AllCompleted && !f.session.AllowReflectionBeforeVictory, true);
            if (reading) Check(amount == 0f, "Anxiety is never reduced before the reflection has been read");
            relief += amount;
        }
        Check(!reflection.IsBusy && Math.Abs(relief - 25f) < 0.001f, "5/5 plus pending growth cannot deadlock the original reflection/reduction sequence");
        Check(f.session.TryBeginTransformation(f.owner, out _), "Growth can start after the reflection finishes");
        Check(!f.session.AllowReflectionBeforeVictory, "The growth presentation itself never permits overlapping reflection UI");
    }
    private static void TreadmillCompletionAdapter()
    {
        var f = Create(); f.progress.CompleteStation("Dumbbell"); f.session.UnregisterPresenter(f.owner);
        GymGameManager.Instance = f.game;
        TreadmillGame game = TreadmillFixture();
        game.StartGame(); game.progressBar.value = 1f; Invoke(game, "Update");
        Check(game.resultText.text == "SUCCESS!" && f.progress.IsCompleted("Treadmill"), "The real standalone treadmill success branch reports the existing Treadmill ID");
        Check(f.progress.CompletedCount == 2 && f.session.PendingCount == 1 && f.session.PresentedStage == 0,
            "A threshold completed in the real minigame stays pending until a gym presenter returns");
        game.RetryGame(); game.progressBar.value = 1f; Invoke(game, "Update");
        Check(f.progress.CompletedCount == 2 && f.session.PendingCount == 1, "Repeated treadmill success preserves the same unique completion and pending effect");
        var failed = Create(); GymGameManager.Instance = failed.game;
        TreadmillGame failure = TreadmillFixture(); failure.StartGame(); failure.staminaBar.value = 0f; Invoke(failure, "Update");
        Check(failure.resultText.text == "FAIL..." && failed.progress.CompletedCount == 0 && !failed.session.HasPending,
            "Treadmill failure never completes an equipment item or queues a transformation");
    }
    private static void LegacyStationIds()
    {
        var f = Create();
        Check(f.progress.StartStation("spinning bike"), "The actual saved BikeInteraction ID starts the canonical Bike station");
        Check(f.progress.CompleteStation("spinning bike") && f.progress.IsCompleted("Bike") && f.progress.IsCompleted("spinning bike"),
            "Bike completion and world labels share the same official state through the legacy alias");
        Check(!f.progress.CompleteStation("Bike") && f.progress.CompletedCount == 1, "Legacy and canonical IDs cannot count as two different stations");
        Check(f.progress.SkipStation("leg press machine") && f.progress.IsCompleted("LegPress"), "The actual saved LegPressInteraction ID reaches the fifth-station registry");
        Check(f.progress.GetCompletionSource("leg press machine") == GymStationCompletionSource.Skipped && f.progress.GetCompletedCount(false) == 1,
            "Canonical provenance preserves the skip option for legacy IDs");
        Check(f.session.PendingCount == 1 && f.progress.CompletedCount == 2, "Saved legacy interactables can trigger the real two-station milestone");
    }
    private static TreadmillGame TreadmillFixture()
    {
        var game = new GameObject().AddComponent<TreadmillGame>();
        game.progressBar = new UnityEngine.UI.Slider(); game.staminaBar = new UnityEngine.UI.Slider();
        game.resultText = new TMPro.TMP_Text(); game.startPanel = new GameObject(); game.retryButton = new GameObject();
        Invoke(game, "Start"); return game;
    }
    private static void Invoke(object target, string method) => target.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(target, null);
    private static void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
}

// Minimal lifetime/component doubles; actual progress/session/model implementations are compiled above.
namespace UnityEngine
{
    public class Object { }
    public class Component : Object
    {
        public GameObject gameObject;
        public T GetComponent<T>() where T : Component => gameObject.GetComponent<T>();
    }
    public class MonoBehaviour : Component
    { public bool enabled = true; public bool isActiveAndEnabled => enabled && gameObject != null && gameObject.activeSelf; }
    public class GameObject : Object
    {
        private readonly List<Component> components = new List<Component>();
        public bool activeSelf = true;
        public void SetActive(bool value) { activeSelf = value; }
        public T AddComponent<T>() where T : Component, new()
        { var result = new T { gameObject = this }; components.Add(result); return result; }
        public T GetComponent<T>() where T : Component => components.OfType<T>().FirstOrDefault();
    }
    public sealed class SerializeField : Attribute { }
    public sealed class DisallowMultipleComponent : Attribute { }
    public sealed class Tooltip : Attribute { public Tooltip(string value) { } }
    public enum KeyCode { A, D }
    public static class Input { public static bool GetKeyDown(KeyCode key) => false; }
    public static class Time { public static float timeScale = 1f, deltaTime = 1f / 60f; }
    public static class Debug { public static void LogWarning(object message, Object context) { } }
}
public sealed class GymGameManager : MonoBehaviour
{
    public static GymGameManager Instance;
    public static GymGameManager EnsureInstance() => Instance ?? (Instance = new GameObject().AddComponent<GymGameManager>());
    public GymProgressManager Progress => GetComponent<GymProgressManager>() ?? gameObject.AddComponent<GymProgressManager>();
}
namespace UnityEngine.UI { public sealed class Slider { public float value; } }
namespace TMPro { public sealed class TMP_Text { public string text; } }
namespace FinalProject.Gym.Core
{
    public sealed class GymGameBridge { public static GymGameBridge Instance; public bool IsPaused; }
    public sealed class AnxietyManager : MonoBehaviour
    {
        public static AnxietyManager Current => null;
        public AnxietyGameplayModifiers GameplayModifiers => new AnxietyGameplayModifiers(0f, new AnxietySettings());
        public void ReportGameplaySuccess() { }
        public void ReportGameplayMistake() { }
    }
    public static class AnxietyEffectsController { public static void EnsureInstance(GymGameManager manager) { } }
}
