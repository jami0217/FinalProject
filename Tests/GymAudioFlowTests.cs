// Executes the REAL audio scripts against a small simulated Unity/scene/audio API.
// This checks control flow, not native Unity scheduling, audio hardware or audibility.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using FinalProject.Gym.Core;
using FinalProject.Gym.NPC;

public static class GymAudioFlowTests
{
    private static int checks;
    private sealed class Fixture
    {
        public GameObject root;
        public GymAudioManager manager;
        public AudioSource bgm, voice;
    }
    private static void Set(object owner, string field, object value) => owner.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(owner, value);
    private static void Call(object owner, string method) => owner.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(owner, null);
    private static void Reset()
    {
        UnityEngine.Object.All.Clear(); Debug.Messages.Clear(); SceneManager.Reset(); Time.unscaledTime = 0f; Time.unscaledDeltaTime = 0.1f;
        Time.timeScale = 1f; GymGameManager.Instance = null; GymGameBridge.Instance = null;
        typeof(GymAudioManager).GetMethod("ResetStatic", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
        typeof(AudioController).GetMethod("ResetStatic", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
        SceneManager.Load("gym");
    }
    private static Fixture Create(float fade = 0f, bool voice = true, bool child = false)
    {
        Fixture f = new Fixture { root = new GameObject("BGMmanager") };
        if (child) f.root.transform.parent = new GameObject("ExistingParent").transform;
        f.bgm = f.root.Add<AudioSource>(); f.bgm.clip = new AudioClip { name = "originalBGM" };
        f.bgm.Play(); // Existing PlayOnAwake source must continue, never restart.
        f.voice = voice ? f.root.Add<AudioSource>() : null;
        f.manager = f.root.Add<GymAudioManager>();
        Set(f.manager, "bgmSource", f.bgm); Set(f.manager, "voiceSource", f.voice);
        Set(f.manager, "bgmClip", f.bgm.clip); Set(f.manager, "npcBeepClip", new AudioClip { name = "existingAlienClip" });
        Set(f.manager, "fadeSeconds", fade);
        Call(f.manager, "Awake"); Call(f.manager, "OnEnable"); return f;
    }
    public static int Main()
    {
        try
        {
            AdditiveEnterAndUnloadReturn(); DisableAndEnable(); BeepCadenceAndTail(); DuplicateAndLegacyOwnership();
            MissingVoiceKeepsBgm(); DetectExternalVolume(); UnscaledFade(); ChildDoesNotPersistTheGym();
            ActualNpcTypewriterEventToExistingVoice(); TypewriterAudioSkipsPauseRevealAndOldPages();
            AudiblePcmSkipsSilenceAndPlaysToCompletion(); SilentOrUnreadableAudioHasAudibleFallback();
            HeartbeatsFollowThoughtVisibilityOnce(); HeartbeatOwnershipAndSeparateSources();
            HeartbeatAndDialogueShareDuckReasons(); ActualAnxietyChangesDriveHeartbeat(); AnxietyRiseAndThoughtOverlap();
            Console.WriteLine($"PASS: {checks} audio assertions across 17 simulated runtime scenarios (real audio/anxiety/thought UI scripts; no native sound output).");
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
    private static void AdditiveEnterAndUnloadReturn()
    {
        Reset(); Fixture f = Create(); Near(f.bgm.volume, 0.6f, "Normal volume");
        SceneManager.Load("DialogueScene"); Near(f.bgm.volume, 0.18f, "Entering additive dialogue ducks BGM");
        SceneManager.Activate("DialogueScene"); Near(f.bgm.volume, 0.18f, "Active-scene change keeps the same mix");
        SceneManager.Load("UnrelatedOverlay"); Near(f.bgm.volume, 0.18f, "Other additive loads cannot restore normal BGM early");
        SceneManager.Activate("gym"); Near(f.bgm.volume, 0.18f, "Origin becomes active before dialogue unload; still ducked");
        SceneManager.Unload("DialogueScene"); Near(f.bgm.volume, 0.6f, "Unload restores BGM without loading gym again");
        Check(f.bgm.PlayCalls == 1 && f.bgm.isPlaying, "Scene events never restart or stop the original BGM.");
        Check(Debug.Messages.Any(m => m.Contains("sceneLoaded name=DialogueScene")) && Debug.Messages.Any(m => m.Contains("sceneUnloaded name=DialogueScene")), "Both scene events are diagnosed.");
    }
    private static void DisableAndEnable()
    {
        Reset(); Fixture f = Create(); f.manager.enabled = false; Call(f.manager, "OnDisable");
        SceneManager.Load("DialogueScene"); Near(f.bgm.volume, 0.6f, "Disabled manager no longer receives load events");
        f.manager.enabled = true; Call(f.manager, "OnEnable"); Near(f.bgm.volume, 0.18f, "Re-enable synchronizes already loaded dialogue");
        Call(f.manager, "OnEnable"); SceneManager.Unload("DialogueScene"); Near(f.bgm.volume, 0.6f, "Repeated subscriptions stay idempotent");
    }
    private static void BeepCadenceAndTail()
    {
        Reset(); Fixture f = Create();
        foreach (char c in "你， 好！") f.manager.NotifyNpcCharacterRevealed(c);
        Check(f.voice.OneShots == 0, "Spaces and punctuation do not consume the three-character cadence.");
        f.manager.NotifyNpcCharacterRevealed('呀'); Check(f.voice.OneShots == 1 && f.voice.isPlaying, "The third eligible NPC character plays a beep.");
        Time.unscaledTime += 0.09f; Call(f.manager, "LateUpdate");
        Check(!f.voice.isPlaying && f.bgm.isPlaying, "Long source clips are cut to a short beep without stopping BGM.");
        f.manager.ResetTypingBeep(); f.manager.NotifyNpcCharacterRevealed('新'); f.manager.NotifyNpcCharacterRevealed('頁');
        Check(f.voice.OneShots == 1, "A fresh page has a fresh cadence.");
        f.manager.NotifyNpcCharacterRevealed('面'); Check(f.voice.OneShots == 2, "The fresh page's third character triggers once.");
        f.manager.StopTypingBeep(); Check(!f.voice.isPlaying, "Return/disable can stop the voice immediately.");
        f.manager.ResetTypingBeep(); Set(f.manager, "charactersPerBeep", 0); f.manager.NotifyNpcCharacterRevealed('字');
        Check(f.voice.OneShots == 3, "An invalid serialized zero cadence is bounded instead of dividing by zero.");
        f.voice.mute = true; f.manager.TestNpcBeep();
        Check(f.voice.OneShots == 3 && Debug.Messages.Any(m => m.Contains("BeepBlocked")), "Blocked voice playback has a useful diagnostic.");
    }
    private static void DuplicateAndLegacyOwnership()
    {
        Reset(); Fixture f = Create(); GameObject copy = new GameObject("CopiedAudioRoot");
        AudioSource extra = copy.Add<AudioSource>(); extra.Play(); GymAudioManager duplicate = copy.Add<GymAudioManager>();
        Set(duplicate, "bgmSource", extra); Call(duplicate, "Awake"); Call(duplicate, "OnDisable");
        Check(GymAudioManager.Instance == f.manager && !extra.isPlaying, "A duplicate cannot own BGM or leave its autoplay source running.");
        Check(duplicate.destroyed && !copy.destroyed, "Only the duplicate component is removed, never its host game object.");
        AudioController old = copy.Add<AudioController>(); old.audioSource = extra; old.bgmClip = new AudioClip();
        Call(old, "Start"); Check(!old.enabled && !extra.isPlaying && f.bgm.PlayCalls == 1, "Legacy controller yields to the existing manager without restarting music.");
        Check(Debug.Messages.Any(m => m.Contains("[Duplicate]")), "Duplicate manager IDs are logged.");
    }
    private static void MissingVoiceKeepsBgm()
    {
        Reset(); Fixture f = Create(voice: false); Check(f.manager.IsReady, "Missing voice configuration must not disable BGM management.");
        SceneManager.Load("DialogueScene"); Near(f.bgm.volume, 0.18f, "BGM still ducks without a voice source");
        f.manager.TestNpcBeep(); Check(Debug.Messages.Any(m => m.Contains("BeepBlocked")), "Missing voice configuration is reported instead of silently ignored.");
    }
    private static void DetectExternalVolume()
    {
        Reset(); Fixture f = Create(); f.bgm.volume = 0.95f; Call(f.manager, "LateUpdate");
        Check(Debug.Messages.Any(m => m.Contains("VolumeChanged")), "An external volume writer is detected.");
        Near(f.bgm.volume, 0.95f, "Diagnostics do not fight another writer every frame");
        f.manager.SetDialogueMix(false); Near(f.bgm.volume, 0.6f, "An explicit mix request restores its target");
    }
    private static void UnscaledFade()
    {
        Reset(); Fixture f = Create(0.7f); SceneManager.Load("DialogueScene");
        float previous = f.bgm.volume;
        for (int i = 0; i < 12; i++)
        {
            Time.unscaledTime += 0.1f; f.manager.AdvanceCoroutines();
            Check(f.bgm.volume <= previous && f.bgm.volume >= 0.18f - 0.001f, "Fade moves monotonically towards the ducked target using unscaled time.");
            previous = f.bgm.volume;
        }
        Near(f.bgm.volume, 0.18f, "Fade finishes at the dialogue target");
        SceneManager.Unload("DialogueScene");
        for (int i = 0; i < 12; i++) f.manager.AdvanceCoroutines();
        Near(f.bgm.volume, 0.6f, "Returning fades back to the normal target");
    }
    private static void ChildDoesNotPersistTheGym()
    {
        Reset(); Fixture f = Create(child: true);
        Check(f.manager.IsReady && Debug.Messages.Any(m => m.Contains("[Lifetime]")), "Incorrect child placement is diagnosed without the native DontDestroyOnLoad error.");
        Check(!f.root.persistent && !f.root.transform.root.gameObject.persistent, "The audio script never makes an arbitrary gym/UI parent persistent.");
    }
    private static void ConnectTyping(VisualNovelDialogueModel model, GymAudioManager audio, List<int> indices)
    {
        // Same event and character-index translation used by VisualNovelDialogueView;
        // TMP supplies the cached character array in the native view.
        model.DialogueCharactersRevealed += (first, end) =>
        {
            char[] characters = model.Text.ToCharArray();
            for (int i = first; i < end; i++)
            { indices.Add(i); audio.NotifyNpcCharacterRevealed(characters[i]); }
        };
    }
    private static void ActualNpcTypewriterEventToExistingVoice()
    {
        Reset(); Fixture f = Create(voice: false); SceneManager.Load("DialogueScene");
        AudioSource npcVoice = new GameObject("NPCVoice").Add<AudioSource>();
        npcVoice.clip = new AudioClip { name = "confirmedStandaloneVoiceClip" };
        Set(f.manager, "npcBeepClip", null);
        string text = "甲，乙。丙 丁戊己";
        VisualNovelDialogueModel m = new VisualNovelDialogueModel(new[] { new VisualNovelDialogueEntry { text = text } }, "玩家回覆", null, 10f);
        List<int> indices = new List<int>(); ConnectTyping(m, f.manager, indices); m.MarkPresented(1);
        for (int i = 0; i < 20; i++) { Time.unscaledTime += 0.1f; m.Tick(0.1f, false); }
        Check(indices.SequenceEqual(Enumerable.Range(0, text.Length)), "The real NPC typewriter event emits each new character exactly once.");
        Check(f.manager.VoiceSource == npcVoice && npcVoice.LastOneShot.Data.Any(s => Math.Abs(s) > 0.01f), "The existing NPCVoice receives audible PCM extracted from its confirmed clip.");
        Check(npcVoice.OneShots == 2, "Six NPC characters play twice; punctuation and whitespace do not count.");
        Near(f.bgm.volume, 0.18f, "Voice binding and typing leave the working dialogue mix intact");
        Check(m.Advance(2) == VisualNovelAction.Choices, "NPC finishes normally after the audio events.");
        AudioClip npcBlip = npcVoice.LastOneShot;
        m.MarkPresented(3); m.ChooseFriendly(4); f.manager.ResetTypingBeep(); indices.Clear(); m.MarkPresented(5);
        Time.unscaledTime += 0.31f; m.Tick(0.31f, false);
        Check(npcVoice.OneShots == 3 && indices.Count == 3, "The player reply also plays after three naturally revealed characters.");
        Check(f.manager.VoiceSource == npcVoice && npcVoice.LastOneShot == npcBlip, "NPC and player use exactly the same source and prepared PCM sound.");
        Time.unscaledTime += 0.11f; m.Tick(0.11f, false);
        Check(indices.SequenceEqual(Enumerable.Range(0, m.Text.Length)) && npcVoice.OneShots == 3, "The player's remaining characters are notified once without an extra beep before the next three.");
        m.Advance(6); m.Tick(1f, false);
        Check(m.Stage == VisualNovelStage.Reflecting && npcVoice.OneShots == 3 && indices.Count == 4, "Player inner thoughts stay silent.");
    }
    private static void TypewriterAudioSkipsPauseRevealAndOldPages()
    {
        Reset(); Fixture f = Create();
        VisualNovelDialogueModel m = new VisualNovelDialogueModel(new[] { new VisualNovelDialogueEntry { text = "甲乙丙丁戊己" } }, null, null, 10f);
        List<int> indices = new List<int>(); ConnectTyping(m, f.manager, indices);
        m.ConfigurePage(0, 3, 2); m.Tick(1f, false);
        Check(indices.Count == 0, "An unpresented page emits no sound.");
        m.MarkPresented(1); m.Tick(1f, true);
        Check(indices.Count == 0, "Paused typing emits no sound.");
        m.Tick(0.31f, false); Check(f.voice.OneShots == 1, "The first page emits three characters and one beep.");
        m.Advance(2); m.ConfigurePage(3, 6, 2); f.manager.ResetTypingBeep(); m.MarkPresented(3); m.Tick(0.31f, false);
        Check(indices.SequenceEqual(Enumerable.Range(0, 6)) && f.voice.OneShots == 2, "The next page uses its own character range without repeating previous-page sounds.");
        f.manager.ResetTypingBeep();
        m = new VisualNovelDialogueModel(new[] { new VisualNovelDialogueEntry { text = "甲乙丙丁戊己" } }, null, null, 10f);
        indices.Clear(); ConnectTyping(m, f.manager, indices); m.MarkPresented(4); m.Tick(0.11f, false);
        m.Advance(5); m.Tick(1f, false);
        Check(indices.SequenceEqual(new[] { 0 }) && f.voice.OneShots == 2, "E/Space reveal never emits a burst of skipped-character sounds.");
    }
    private static void AudiblePcmSkipsSilenceAndPlaysToCompletion()
    {
        Reset(); Fixture f = Create();
        const int rate = 24000;
        float[] original = new float[rate * 2];
        for (int i = rate / 2; i < rate * 3 / 2; i++) original[i] = 0.3f * (float)Math.Sin(i * 2 * Math.PI * 330 / rate);
        float[] copy = (float[])original.Clone();
        AudioClip source = AudioClip.Create("voiceWithSilentHead", original.Length, 1, rate, false);
        source.SetData(original, 0); Set(f.manager, "npcBeepClip", source);
        foreach (char c in "甲乙丙") f.manager.NotifyNpcCharacterRevealed(c);
        AudioClip played = f.voice.LastOneShot;
        Check(original.Take((int)(rate * 0.08f)).All(s => s == 0f), "The regression source's old 80ms head is actually silent.");
        Check(played != source && played.Data.Any(s => Math.Abs(s) > 0.1f), "Playback uses a non-silent extracted PCM clip instead of the silent compressed head.");
        Check(played.length >= 0.06f && played.length <= 0.2f && original.SequenceEqual(copy), "The blip is short and leaves the original audio untouched.");
        int stops = f.voice.StopCalls;
        Time.unscaledTime += 0.02f; Call(f.manager, "LateUpdate");
        Check(f.voice.isPlaying && f.voice.StopCalls == stops, "The audio thread can play the short clip without a wall-clock cutoff.");
        foreach (char c in "丁戊己") f.manager.NotifyNpcCharacterRevealed(c);
        Check(f.voice.OneShots == 1 && f.voice.StopCalls == stops, "A new notification never cuts a still-playing blip short.");
        Time.unscaledTime += 0.1f; Call(f.manager, "LateUpdate");
        Check(!f.voice.isPlaying && f.voice.StopCalls == stops, "The PCM clip ends naturally rather than being forcibly stopped.");
        foreach (char c in "庚辛壬") f.manager.NotifyNpcCharacterRevealed(c);
        Check(f.voice.OneShots == 2, "Later NPC characters can play after natural completion.");
        Near(f.bgm.volume, 0.6f, "PCM preparation leaves BGM volume intact");
        Check(Debug.Messages.Any(m => m.Contains("VoicePCM prepared") && m.Contains("fallback=False")), "Diagnostics report real PCM content, not only a PlayOneShot call.");
    }
    private static void SilentOrUnreadableAudioHasAudibleFallback()
    {
        NpcVoiceBlip silent = NpcVoiceBlipBuilder.Build(new float[24000], 1, 24000, 0.08f);
        Check(silent.GeneratedFallback && silent.Rms > 0.1f && silent.Peak > 0.3f, "An all-silent source produces an audible fallback instead of a silent success log.");
        NpcVoiceBlip missing = NpcVoiceBlipBuilder.Build(null, 0, 0, 0.08f);
        Check(missing.GeneratedFallback && missing.Samples.Any(s => Math.Abs(s) > 0.1f), "Unreadable PCM has a useful sound fallback.");
        float[] stereo = new float[24000 * 2];
        for (int i = 0; i < 24000; i++) stereo[i * 2 + 1] = 0.4f * (float)Math.Sin(i * 0.1f);
        NpcVoiceBlip rightChannel = NpcVoiceBlipBuilder.Build(stereo, 2, 24000, 0.08f);
        Check(!rightChannel.GeneratedFallback && rightChannel.Rms > 0.1f, "A silent left channel cannot hide an audible right channel.");
    }
    private static ThoughtBubbleUI CreateThought(string name)
    {
        GameObject root = new GameObject(name);
        root.Add<Canvas>();
        ThoughtBubbleUI ui = root.Add<ThoughtBubbleUI>();
        ui.Configure(root.Add<TMPro.TMP_Text>(), root.Add<CanvasGroup>());
        return ui;
    }
    private static void HeartbeatsFollowThoughtVisibilityOnce()
    {
        Reset(); Fixture f = Create();
        AudioClip clip = new AudioClip { name = "heartbeats" }; Set(f.manager, "heartbeatClip", clip);
        ThoughtBubbleUI thought = CreateThought("PlayerThought"); thought.Show("他為什麼一直看我？");
        AudioSource heartbeat = f.manager.HeartbeatSource;
        Check(heartbeat != null && heartbeat.clip == clip && heartbeat.isPlaying, "Ordinary player thoughts play the selected heartbeat clip.");
        Check(heartbeat != f.bgm && heartbeat != f.voice && !heartbeat.loop && !heartbeat.playOnAwake, "Heartbeat uses one separate non-looping source.");
        thought.Hide(); Check(!heartbeat.isPlaying, "Hiding the thought stops its heartbeat.");
        GameObject owner = new GameObject("ReflectionManager");
        thought.ShowManaged("好像也沒那麼恐怖", 0, owner);
        int starts = heartbeat.PlayCalls;
        for (int i = 0; i < 60; i++) thought.ShowManaged("好像也沒那麼恐怖", i, owner);
        Check(heartbeat.PlayCalls == starts, "Per-frame reflection/typewriter refreshes never restart the heartbeat.");
        thought.ShowManaged("另一句反思", 0, owner);
        Check(heartbeat.PlayCalls == starts + 1, "A genuinely new thought starts one new heartbeat.");
        Call(thought, "OnDisable"); Check(!heartbeat.isPlaying, "Disabling a thought panel stops its heartbeat.");
        Check(f.bgm.isPlaying && f.bgm.PlayCalls == 1, "Thought effects never restart or stop BGM.");
    }
    private static void HeartbeatOwnershipAndSeparateSources()
    {
        Reset(); Fixture f = Create(); Set(f.manager, "heartbeatClip", new AudioClip { name = "heartbeats" });
        ThoughtBubbleUI gymThought = CreateThought("GymThought"), reflection = CreateThought("DialogueReflection");
        GameObject owner = new GameObject("ReflectionManager");
        gymThought.Show("負面內心話"); AudioSource heartbeat = f.manager.HeartbeatSource;
        reflection.ShowManaged("好像也沒那麼恐怖", 0, owner);
        int stops = heartbeat.StopCalls;
        gymThought.Hide();
        Check(heartbeat.isPlaying && heartbeat.StopCalls == stops, "A different hidden panel cannot stop the active reflection's heartbeat.");
        foreach (char c in "甲乙丙") f.manager.NotifyNpcCharacterRevealed(c);
        Check(f.voice.OneShots == 1 && heartbeat.isPlaying, "Dialogue blips and heartbeat do not interrupt each other's source.");
        reflection.Hide(); Check(!heartbeat.isPlaying && f.voice.isPlaying, "Ending a thought stops only heartbeat, not spoken dialogue.");
        Near(f.bgm.volume, 0.6f, "Heartbeat leaves normal BGM volume intact");
        SceneManager.Load("DialogueScene"); Near(f.bgm.volume, 0.18f, "Existing dialogue duck still works");
        reflection.ShowManaged("內心話", 0, owner);
        Check(f.manager.HeartbeatSource == heartbeat, "Later thoughts reuse the existing heartbeat source.");
        f.manager.enabled = false; Call(f.manager, "OnDisable");
        Check(!heartbeat.isPlaying, "Disabling the audio manager stops the thought effect.");
    }
    private static void HeartbeatAndDialogueShareDuckReasons()
    {
        Reset(); Fixture f = Create(); Set(f.manager, "heartbeatClip", new AudioClip { name = "heartbeats" });
        ThoughtBubbleUI thought = CreateThought("PlayerThought");
        thought.Show("內心話"); Near(f.bgm.volume, 0.18f, "Thought appearance ducks music without entering DialogueScene");
        SceneManager.Load("DialogueScene"); Near(f.bgm.volume, 0.18f, "Overlapping effects never multiply the duck ratios");
        thought.Hide(); Near(f.bgm.volume, 0.18f, "Ending a thought cannot restore music while dialogue remains open");
        thought.Show("新的內心話"); SceneManager.Unload("DialogueScene");
        Near(f.bgm.volume, 0.18f, "Unloading dialogue cannot restore music while a thought remains visible");
        thought.Hide(); Near(f.bgm.volume, 0.6f, "Only releasing all mix reasons restores normal BGM");
        Check(f.bgm.PlayCalls == 1, "Mix arbitration never restarts the BGM track.");
    }
    private static void ActualAnxietyChangesDriveHeartbeat()
    {
        Reset(); Fixture f = Create(); Set(f.manager, "heartbeatClip", new AudioClip { name = "heartbeats" });
        AnxietyManager anxiety = new GameObject("AnxietyManager").Add<AnxietyManager>();
        anxiety.SetValue(20f); Near(f.bgm.volume, 0.6f, "An unchanged anxiety value creates no rise cue");
        anxiety.SetValue(30f);
        AudioSource heartbeat = f.manager.HeartbeatSource;
        Check(heartbeat != null && heartbeat.isPlaying && heartbeat.loop, "A real AnxietyManager increase starts sustained heartbeat.");
        Near(f.bgm.volume, 0.18f, "Anxiety rise ducks the music without a thought panel");
        int starts = heartbeat.PlayCalls;
        for (int i = 0; i < 20; i++)
        { Time.unscaledTime += 0.02f; anxiety.SetValue(31f + i); Call(f.manager, "LateUpdate"); }
        Check(heartbeat.PlayCalls == starts && heartbeat.isPlaying, "Continuous rise refreshes its lifetime without restarting the heartbeat every frame.");
        anxiety.SetValue(10f); Time.unscaledTime += 1.1f; Call(f.manager, "LateUpdate");
        Check(!heartbeat.isPlaying, "Heartbeat stops after anxiety stops increasing and the brief hold expires.");
        Near(f.bgm.volume, 0.6f, "Music recovers when the anxiety cue ends");
        anxiety.SetValue(5f); starts = heartbeat.PlayCalls; anxiety.ResetRound();
        Check(heartbeat.PlayCalls == starts && !heartbeat.isPlaying, "Resetting to the initial anxiety value is not treated as a new rise.");
        Near(f.bgm.volume, 0.6f, "Reset clears the anxiety mix reason");
    }
    private static void AnxietyRiseAndThoughtOverlap()
    {
        Reset(); Fixture f = Create(); Set(f.manager, "heartbeatClip", new AudioClip { name = "heartbeats" });
        ThoughtBubbleUI thought = CreateThought("PlayerThought");
        f.manager.ReportAnxietyIncrease(); AudioSource heartbeat = f.manager.HeartbeatSource;
        int starts = heartbeat.PlayCalls; thought.Show("內心話");
        Check(heartbeat.PlayCalls == starts, "Thought appearance does not restart an already sustained anxiety heartbeat.");
        f.manager.StopAnxietyHeartbeat();
        Check(heartbeat.isPlaying, "Ending anxiety rise does not stop the visible thought's heartbeat.");
        Near(f.bgm.volume, 0.18f, "A visible thought keeps the music ducked after anxiety rise ends");
        f.manager.ReportAnxietyIncrease(); thought.Hide();
        Check(heartbeat.isPlaying && heartbeat.loop, "Hiding the thought leaves the ongoing rise cue running.");
        Near(f.bgm.volume, 0.18f, "Ongoing rise keeps music ducked after thought dismissal");
        SceneManager.Load("DialogueScene"); Time.unscaledTime += 1.1f; Call(f.manager, "LateUpdate");
        Check(!heartbeat.isPlaying, "The expired rise cue ends even inside dialogue.");
        Near(f.bgm.volume, 0.18f, "Existing dialogue attenuation survives the heartbeat ending");
        SceneManager.Unload("DialogueScene"); Near(f.bgm.volume, 0.6f, "The last reason releasing restores music");
    }
    private static void Near(float a, float b, string message) => Check(Math.Abs(a - b) < 0.001f, message + $": {a} != {b}");
    private static void Check(bool value, string message) { checks++; if (!value) throw new InvalidOperationException(message); }
}

namespace UnityEngine
{
    public class Object
    {
        public static readonly List<Object> All = new List<Object>();
        public virtual string name { get; set; } = "TestObject";
        public bool destroyed;
        public HideFlags hideFlags;
        public Object() { All.Add(this); }
        public int GetInstanceID() => GetHashCode();
        public static void Destroy(Object value) { value.destroyed = true; }
        public static void DontDestroyOnLoad(Object value)
        { GameObject g = value as GameObject; if (g.transform.parent != null) throw new Exception("Cannot persist a child"); g.persistent = true; }
        public static T[] FindObjectsByType<T>(FindObjectsInactive inactive, FindObjectsSortMode sort) where T : Object
            => All.OfType<T>().Where(o => !o.destroyed).ToArray();
    }
    public class GameObject : Object
    {
        public Transform transform;
        public bool activeInHierarchy = true, persistent;
        private readonly List<Component> components = new List<Component>();
        public GameObject(string label) { name = label; transform = new Transform { gameObject = this }; }
        public T Add<T>() where T : Component, new() { T component = new T { gameObject = this }; components.Add(component); return component; }
        public T AddComponent<T>() where T : Component, new() => Add<T>();
        public T GetComponent<T>() where T : Component => components.OfType<T>().FirstOrDefault();
    }
    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public override string name { get => gameObject != null ? gameObject.name : base.name; set => base.name = value; }
        public T GetComponent<T>() where T : Component => gameObject.GetComponent<T>();
        public T GetComponentInParent<T>() where T : Component
        {
            for (Transform node = transform; node != null; node = node.parent)
            { T value = node.gameObject.GetComponent<T>(); if (value != null) return value; }
            return null;
        }
    }
    public class Transform : Component
    {
        public Transform parent;
        public Transform root => parent != null ? parent.root : this;
        public bool IsChildOf(Transform target) => this == target || (parent != null && parent.IsChildOf(target));
    }
    public class Behaviour : Component { public bool enabled = true; public bool isActiveAndEnabled => enabled && gameObject.activeInHierarchy; }
    public class Canvas : Behaviour { public Canvas rootCanvas => this; }
    public class CanvasGroup : Component { public float alpha; public bool interactable, blocksRaycasts; }
    public static class Application { public static bool isPlaying = true; }
    public class Coroutine { public IEnumerator routine; }
    public class MonoBehaviour : Behaviour
    {
        private readonly List<Coroutine> routines = new List<Coroutine>();
        public Coroutine StartCoroutine(IEnumerator routine)
        { Coroutine c = new Coroutine { routine = routine }; if (routine.MoveNext()) routines.Add(c); return c; }
        public void StopCoroutine(Coroutine routine) { routines.Remove(routine); }
        public void AdvanceCoroutines() { foreach (Coroutine c in routines.ToArray()) if (!c.routine.MoveNext()) routines.Remove(c); }
    }
    public class AudioClip : Object
    {
        public int channels = 1, frequency = 24000;
        public float[] Data = Enumerable.Range(0, 24000).Select(i => 0.3f * (float)Math.Sin(i * 0.1)).ToArray();
        public int samples => Data.Length / channels;
        public float length => (float)samples / frequency;
        public bool LoadAudioData() => true;
        public bool GetData(float[] output, int offset) { Array.Copy(Data, offset * channels, output, 0, output.Length); return true; }
        public bool SetData(float[] source, int offset) { Array.Copy(source, 0, Data, offset * channels, source.Length); return true; }
        public static AudioClip Create(string name, int samples, int channels, int frequency, bool stream)
            => new AudioClip { name = name, channels = channels, frequency = frequency, Data = new float[samples * channels] };
    }
    public class AudioSource : Behaviour
    {
        public AudioClip clip;
        public AudioClip LastOneShot;
        public bool playOnAwake, loop, mute;
        private bool playing;
        private float endsAt;
        public bool isPlaying => playing && (loop || Time.unscaledTime < endsAt);
        public float spatialBlend, volume = 1f;
        public int PlayCalls, OneShots, StopCalls;
        public void Play() { PlayCalls++; playing = true; endsAt = Time.unscaledTime + (clip != null ? clip.length : 1f); }
        public void Stop() { StopCalls++; playing = false; }
        public void PlayOneShot(AudioClip clip, float volume) { OneShots++; LastOneShot = clip; playing = true; endsAt = Time.unscaledTime + clip.length; }
    }
    public static class AudioListener { public static float volume = 1f; public static bool pause; }
    public static class Time { public static float unscaledTime, unscaledDeltaTime, deltaTime = 0.1f, timeScale = 1f; }
    public static class Mathf
    {
        public static float Clamp01(float f) => Clamp(f, 0f, 1f);
        public static int Min(int a, int b) => Math.Min(a, b);
        public static float Min(float a, float b) => Math.Min(a, b);
        public static float Max(float a, float b) => Math.Max(a, b);
        public static float Clamp(float f, float min, float max) => Math.Max(min, Math.Min(max, f));
        public static int Clamp(int f, int min, int max) => Math.Max(min, Math.Min(max, f));
        public static bool Approximately(float a, float b) => Math.Abs(a - b) < 0.00001f;
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
    }
    public static class Debug
    {
        public static readonly List<string> Messages = new List<string>();
        public static void Log(object text, Object context) { Messages.Add(text.ToString()); }
        public static void LogWarning(object text, Object context) { Messages.Add(text.ToString()); }
        public static void LogError(object text, Object context) { Messages.Add(text.ToString()); }
    }
    public enum RuntimeInitializeLoadType { SubsystemRegistration }
    public enum HideFlags { DontSave }
    public enum FindObjectsInactive { Include }
    public enum FindObjectsSortMode { None }
    public sealed class DisallowMultipleComponent : Attribute { }
    public sealed class SerializeField : Attribute { }
    public sealed class HeaderAttribute : Attribute { public HeaderAttribute(string s) { } }
    public sealed class RangeAttribute : Attribute { public RangeAttribute(float a, float b) { } }
    public sealed class MinAttribute : Attribute { public MinAttribute(float a) { } }
    public sealed class ContextMenu : Attribute { public ContextMenu(string s) { } }
    public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
}
namespace UnityEngine.SceneManagement
{
    public enum LoadSceneMode { Single, Additive }
    public struct Scene { public string name; public bool isLoaded; }
    public static class SceneManager
    {
        private static readonly List<Scene> scenes = new List<Scene>();
        private static Scene active;
        public static event Action<Scene, LoadSceneMode> sceneLoaded;
        public static event Action<Scene> sceneUnloaded;
        public static event Action<Scene, Scene> activeSceneChanged;
        public static int sceneCount => scenes.Count;
        public static Scene GetSceneAt(int i) => scenes[i];
        public static Scene GetActiveScene() => active;
        public static void Reset() { scenes.Clear(); active = default; sceneLoaded = null; sceneUnloaded = null; activeSceneChanged = null; }
        public static void Load(string name) { Scene s = new Scene { name = name, isLoaded = true }; scenes.Add(s); if (scenes.Count == 1) active = s; sceneLoaded?.Invoke(s, LoadSceneMode.Additive); }
        public static void Unload(string name) { Scene s = scenes.First(s => s.name == name); scenes.Remove(s); s.isLoaded = false; sceneUnloaded?.Invoke(s); }
        public static void Activate(string name) { Scene before = active; active = scenes.First(s => s.name == name); activeSceneChanged?.Invoke(before, active); }
    }
}

namespace TMPro
{
    public class TMP_FontAsset : UnityEngine.Object { }
    public class TMP_Text : UnityEngine.Behaviour { public string text = ""; public int maxVisibleCharacters; public bool richText; }
}
namespace FinalProject.Gym.Core
{
    public static class ChineseFontProvider
    { public static void ApplyToChildren(UnityEngine.Transform root, TMPro.TMP_FontAsset font = null) { } }
    public class GymGameBridge
    {
        public static GymGameBridge Instance;
        public bool IsPaused, IsModal, IsMinigameActive;
        public object NearestAnxietySource;
    }
}
public class GymGameManager : UnityEngine.MonoBehaviour { public static GymGameManager Instance; }
