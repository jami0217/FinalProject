using System.Collections;
using FinalProject.Gym.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class GymAudioManager : MonoBehaviour
{
    public static GymAudioManager Instance { get; private set; }

    [Header("Audio Sources")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource voiceSource;
    [Header("Audio Clips")]
    [SerializeField] private AudioClip bgmClip;
    [SerializeField] private AudioClip npcBeepClip;
    [Header("Volumes")]
    [Range(0f, 1f)] [SerializeField] private float normalBgmVolume = 0.6f;
    [Range(0f, 1f)] [SerializeField] private float dialogueVolumeRatio = 0.3f;
    [Min(0f)] [SerializeField] private float fadeSeconds = 0.7f;
    [Header("Scene")]
    [SerializeField] private string dialogueSceneName = "DialogueScene";
    [Header("NPC Beep")]
    [Range(0f, 1f)] [SerializeField] private float npcBeepVolume = 0.5f;
    [Range(1, 10)] [SerializeField] private int charactersPerBeep = 3;
    [SerializeField, Range(0.02f, 0.2f)] private float npcBeepSeconds = 0.08f;
    [Header("Inner Thought Heartbeat")]
    [SerializeField] private AudioSource heartbeatSource;
    [SerializeField] private AudioClip heartbeatClip;
    [SerializeField, Range(0f, 1f)] private float heartbeatVolume = 0.5f;
    [SerializeField, Range(0f, 1f)] private float heartbeatBgmVolumeRatio = 0.3f;
    [SerializeField, Min(0.1f)] private float anxietyHeartbeatHoldSeconds = 1f;
    [Header("Diagnostics")]
    [SerializeField] private bool logDiagnostics = true;

    private Coroutine fadeRoutine;
    private int visibleCharacterCounter, beepCount;
    private float targetVolume, lastWrittenVolume, nextVolumeWarning;
    private AudioClip preparedNpcBeep, preparedFrom;
    private float preparedSeconds;
    private bool ready, dialogueMix, missingVoiceReported;
    private Object heartbeatOwner;
    private bool anxietyHeartbeatActive;
    private float anxietyHeartbeatUntil;
    public AudioSource BgmSource => bgmSource;
    public AudioSource VoiceSource => voiceSource;
    public AudioSource HeartbeatSource => heartbeatSource;
    public bool IsReady => ready && isActiveAndEnabled && Instance == this;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic() { Instance = null; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning($"[GymAudio][Duplicate] Ignoring manager #{GetInstanceID()} on {name}; owner is #{Instance.GetInstanceID()} on {Instance.name}.", this);
            StopDuplicateSource(bgmSource != null ? bgmSource : GetComponent<AudioSource>());
            StopDuplicateSource(voiceSource);
            enabled = false;
            Destroy(this); // Never delete a camera, canvas or other owner object.
            return;
        }
        Instance = this;
        if (bgmSource == null) bgmSource = GetComponent<AudioSource>();
        if (bgmClip == null && bgmSource != null) bgmClip = bgmSource.clip;
        if (bgmSource == null || bgmClip == null)
        {
            Debug.LogError($"[GymAudio][Init] Manager #{GetInstanceID()} needs BGM Source and BGM Clip. No scene events will be registered.", this);
            enabled = false;
            return;
        }
        TryBindExistingNpcVoice();
        if (voiceSource == bgmSource)
        {
            Debug.LogError("[GymAudio][Init] Voice Source must differ from BGM Source; NPC beeps are disabled, BGM mixing remains available.", this);
            voiceSource = null;
        }
        if (transform.parent == null)
            DontDestroyOnLoad(gameObject);
        else
            Debug.LogWarning($"[GymAudio][Lifetime] {name} is a child of {transform.parent.name}. Place this component on the dedicated BGMmanager ROOT; the whole gym/UI will not be made persistent.", this);
        if (!bgmSource.transform.IsChildOf(transform) || (voiceSource != null && !voiceSource.transform.IsChildOf(transform)))
            Debug.LogWarning("[GymAudio][Lifetime] An AudioSource is outside this audio root and will not follow it across Single scene changes.", this);

        bgmSource.playOnAwake = false;
        bgmSource.loop = true;
        bgmSource.spatialBlend = 0f;
        if (bgmSource.clip != bgmClip) bgmSource.clip = bgmClip;
        if (voiceSource != null)
        {
            voiceSource.playOnAwake = false;
            voiceSource.loop = false;
            voiceSource.spatialBlend = 0f;
            voiceSource.volume = 1f;
        }
        if (npcBeepClip != null) npcBeepClip.LoadAudioData();
        if (heartbeatClip != null) heartbeatClip.LoadAudioData();
        ready = true;
        dialogueMix = HasLoadedDialogueScene();
        targetVolume = normalBgmVolume * (dialogueMix ? dialogueVolumeRatio : 1f);
        WriteVolume(targetVolume);
        if (!bgmSource.isPlaying) bgmSource.Play();
        Trace($"Init manager=#{GetInstanceID()} root={transform.root.name} BGM={SourceLabel(bgmSource)} voice={SourceLabel(voiceSource)} clip={bgmClip.name} beep={(npcBeepClip != null ? npcBeepClip.name : "NONE")} volume={bgmSource.volume:F3}");
        if (voiceSource == null || npcBeepClip == null)
            Debug.LogWarning("[GymAudio][Init] Voice Source or NPC Beep Clip is missing; BGM still works. Use Test NPC Beep after assigning both.", this);
    }
    private void StopDuplicateSource(AudioSource source)
    {
        if (source == null || source == Instance.bgmSource || source == Instance.voiceSource) return;
        source.playOnAwake = false;
        source.Stop();
    }
    private void OnEnable()
    {
        if (!IsReady) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
        SceneManager.activeSceneChanged += OnActiveSceneChanged;
        RefreshSceneMix("Subscribed sceneLoaded/sceneUnloaded/activeSceneChanged");
    }
    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        if (fadeRoutine != null) { StopCoroutine(fadeRoutine); fadeRoutine = null; }
        if (Instance == this)
        {
            StopTypingBeep();
            heartbeatOwner = null; anxietyHeartbeatActive = false;
            RefreshHeartbeat(false);
            Trace("Disabled: scene event listeners removed.");
        }
    }
    private void OnDestroy()
    {
        if (preparedNpcBeep != null) Destroy(preparedNpcBeep);
        if (Instance == this) Instance = null;
    }
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    { RefreshSceneMix($"sceneLoaded name={scene.name} mode={mode}"); }
    private void OnSceneUnloaded(Scene scene)
    { RefreshSceneMix($"sceneUnloaded name={scene.name}"); if (!dialogueMix) StopTypingBeep(); }
    private void OnActiveSceneChanged(Scene before, Scene after)
    { RefreshSceneMix($"activeSceneChanged {before.name} -> {after.name}"); }
    private bool HasLoadedDialogueScene()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (scene.isLoaded && scene.name == dialogueSceneName) return true;
        }
        return false;
    }
    private void RefreshSceneMix(string reason)
    {
        bool loaded = HasLoadedDialogueScene();
        Trace($"{reason}; active={SceneManager.GetActiveScene().name} dialogueLoaded={loaded} sourceVolume={(bgmSource != null ? bgmSource.volume : -1f):F3}");
        // Another additive scene must not un-duck BGM while DialogueScene remains loaded.
        SetDialogueMix(loaded);
    }
    public void SetDialogueMix(bool dialogueActive)
    {
        if (!IsReady) return;
        dialogueMix = dialogueActive;
        RefreshBgmVolume();
    }
    private void RefreshBgmVolume()
    {
        if (!IsReady) return;
        float ratio = dialogueMix ? Mathf.Clamp01(dialogueVolumeRatio) : 1f;
        if (heartbeatOwner != null || anxietyHeartbeatActive)
            ratio = Mathf.Min(ratio, Mathf.Clamp01(heartbeatBgmVolumeRatio));
        float target = Mathf.Clamp01(normalBgmVolume) * ratio;
        if (Mathf.Approximately(target, targetVolume)
            && (fadeRoutine != null || Mathf.Approximately(bgmSource.volume, target))) return;
        targetVolume = target;
        if (fadeRoutine != null) { StopCoroutine(fadeRoutine); fadeRoutine = null; }
        Trace($"Mix dialogue={dialogueMix} thought={heartbeatOwner != null} anxietyRising={anxietyHeartbeatActive} source={SourceLabel(bgmSource)} from={bgmSource.volume:F3} target={target:F3} seconds={fadeSeconds:F2}");
        if (fadeSeconds <= 0f) WriteVolume(target);
        else fadeRoutine = StartCoroutine(FadeTo(target));
    }
    private IEnumerator FadeTo(float target)
    {
        float from = bgmSource.volume;
        float elapsed = 0f;
        while (elapsed < fadeSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            WriteVolume(Mathf.Lerp(from, target, Mathf.Clamp01(elapsed / fadeSeconds)));
            yield return null;
        }
        WriteVolume(target);
        fadeRoutine = null;
        Trace($"Fade complete volume={target:F3}");
    }
    private void WriteVolume(float volume) { bgmSource.volume = volume; lastWrittenVolume = volume; }
    private void LateUpdate()
    {
        if (!IsReady) return;
        if (anxietyHeartbeatActive && Time.unscaledTime >= anxietyHeartbeatUntil) StopAnxietyHeartbeat();
        if (logDiagnostics && !Mathf.Approximately(bgmSource.volume, lastWrittenVolume) && Time.unscaledTime >= nextVolumeWarning)
        {
            Debug.LogWarning($"[GymAudio][VolumeChanged] {SourceLabel(bgmSource)} lastWritten={lastWrittenVolume:F3} actual={bgmSource.volume:F3} target={targetVolume:F3}; changed by Inspector/another writer. AudioController itself does not set volume.", this);
            nextVolumeWarning = Time.unscaledTime + 2f;
        }
    }
    public void ResetTypingBeep()
    {
        if (visibleCharacterCounter > 0) Trace($"Typing page ended: eligibleCharacters={visibleCharacterCounter} beeps={beepCount}");
        visibleCharacterCounter = beepCount = 0;
        missingVoiceReported = false;
        StopTypingBeep();
    }
    public void StopTypingBeep()
    {
        if (voiceSource != null && voiceSource != bgmSource) voiceSource.Stop();
    }
    public void PlayHeartbeat(Object owner)
    {
        if (!IsReady || owner == null) return;
        heartbeatOwner = owner;
        RefreshHeartbeat(true);
        RefreshBgmVolume();
    }
    public void StopHeartbeat(Object owner)
    {
        // Another hidden thought panel cannot release the currently visible panel.
        if (heartbeatOwner != owner) return;
        heartbeatOwner = null;
        RefreshHeartbeat(false);
        RefreshBgmVolume();
    }
    public void ReportAnxietyIncrease()
    {
        if (!IsReady) return;
        anxietyHeartbeatUntil = Time.unscaledTime + Mathf.Max(0.1f, anxietyHeartbeatHoldSeconds);
        if (anxietyHeartbeatActive) return; // Renew the cue without restarting sound/fade each frame.
        anxietyHeartbeatActive = true;
        RefreshHeartbeat(false);
        RefreshBgmVolume();
    }
    public void StopAnxietyHeartbeat()
    {
        if (!anxietyHeartbeatActive) return;
        anxietyHeartbeatActive = false;
        RefreshHeartbeat(false);
        RefreshBgmVolume();
    }
    private void RefreshHeartbeat(bool newThought)
    {
        bool wanted = heartbeatOwner != null || anxietyHeartbeatActive;
        if (!wanted || heartbeatClip == null || heartbeatVolume <= 0f)
        {
            if (heartbeatSource != null && heartbeatSource != bgmSource && heartbeatSource != voiceSource)
            { heartbeatSource.loop = false; heartbeatSource.Stop(); }
            return;
        }
        // Keep the thought effect independent of both music and spoken-dialogue blips.
        if (heartbeatSource == bgmSource || heartbeatSource == voiceSource) heartbeatSource = null;
        if (heartbeatSource == null) heartbeatSource = gameObject.AddComponent<AudioSource>();
        heartbeatSource.playOnAwake = false;
        heartbeatSource.loop = anxietyHeartbeatActive;
        heartbeatSource.spatialBlend = 0f;
        heartbeatSource.volume = Mathf.Clamp01(heartbeatVolume);
        heartbeatSource.clip = heartbeatClip;
        if ((newThought && !anxietyHeartbeatActive) || !heartbeatSource.isPlaying)
        {
            heartbeatSource.Stop();
            heartbeatSource.Play();
            Trace($"Heartbeat started thought={heartbeatOwner != null} anxietyRising={anxietyHeartbeatActive} source={SourceLabel(heartbeatSource)} clip={heartbeatClip.name}");
        }
    }
    public void NotifyNpcCharacterRevealed(char character)
    {
        if (!IsReady || char.IsWhiteSpace(character) || char.IsPunctuation(character) || char.IsControl(character)) return;
        visibleCharacterCounter++;
        if (visibleCharacterCounter == 1) Trace($"Typing notification received; every={Mathf.Clamp(charactersPerBeep, 1, 10)} characters.");
        if (visibleCharacterCounter % Mathf.Clamp(charactersPerBeep, 1, 10) == 0) PlayBeep(false);
    }
    private bool TryBindExistingNpcVoice()
    {
        if (voiceSource != null && voiceSource != bgmSource)
        {
            if (npcBeepClip == null && voiceSource.clip != null)
            { npcBeepClip = voiceSource.clip; npcBeepClip.LoadAudioData(); }
            return true;
        }
        AudioSource candidate = null;
        foreach (AudioSource source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (source == bgmSource || source.gameObject.name != "NPCVoice") continue;
            if (candidate != null)
            {
                if (!missingVoiceReported) Debug.LogWarning("[GymAudio][VoiceBinding] Multiple NPCVoice sources exist; assign the intended Voice Source explicitly.", this);
                missingVoiceReported = true;
                return false;
            }
            candidate = source;
        }
        if (candidate == null) return false;
        voiceSource = candidate;
        voiceSource.playOnAwake = false;
        voiceSource.loop = false;
        voiceSource.spatialBlend = 0f;
        voiceSource.volume = 1f;
        if (npcBeepClip == null && voiceSource.clip != null)
        { npcBeepClip = voiceSource.clip; npcBeepClip.LoadAudioData(); }
        Trace($"VoiceBinding reused existing NPCVoice source={SourceLabel(voiceSource)}; no BGM settings changed.");
        return true;
    }
    private void PlayBeep(bool test)
    {
        if (IsReady) TryBindExistingNpcVoice();
        if (!IsReady || voiceSource == null || npcBeepClip == null || !voiceSource.isActiveAndEnabled || voiceSource.mute || npcBeepVolume <= 0f)
        {
            if (!missingVoiceReported || test)
                Debug.LogWarning("[GymAudio][BeepBlocked] Check enabled manager, separate enabled Voice Source, NPC Beep Clip, Mute and NPC Beep Volume.", this);
            missingVoiceReported = true;
            return;
        }
        // Let a short PCM blip finish on the audio thread. Repeated Stop calls and a
        // wall-clock 80 ms cutoff can silence compressed-clip startup entirely.
        if (!test && voiceSource.isPlaying) return;
        if (test) voiceSource.Stop();
        PrepareNpcBeep();
        voiceSource.PlayOneShot(preparedNpcBeep, npcBeepVolume);
        if (++beepCount == 1 || test) Trace($"Beep PCM playback requested source={SourceLabel(voiceSource)} clip={preparedNpcBeep.name} volume={npcBeepVolume:F2} duration={preparedNpcBeep.length:F3} test={test}");
    }
    private void PrepareNpcBeep()
    {
        float seconds = Mathf.Clamp(npcBeepSeconds, 0.06f, 0.2f);
        if (preparedNpcBeep != null && preparedFrom == npcBeepClip && Mathf.Approximately(seconds, preparedSeconds)) return;
        float[] samples = null;
        int frequency = npcBeepClip.frequency, channels = npcBeepClip.channels;
        try
        {
            npcBeepClip.LoadAudioData();
            int frames = Mathf.Min(npcBeepClip.samples, frequency * 10);
            if (frames > 0 && channels > 0 && channels <= 8)
            {
                samples = new float[frames * channels];
                if (!npcBeepClip.GetData(samples, 0)) samples = null;
            }
        }
        catch (System.Exception error)
        { Debug.LogWarning("[GymAudio][VoicePCM] Could not read source PCM; using an audible short blip. " + error.Message, this); }
        NpcVoiceBlip blip = NpcVoiceBlipBuilder.Build(samples, channels, frequency, seconds);
        if (preparedNpcBeep != null) Destroy(preparedNpcBeep);
        preparedNpcBeep = AudioClip.Create(npcBeepClip.name + " (NPC PCM blip)", blip.Samples.Length / blip.Channels,
            blip.Channels, blip.Frequency, false);
        preparedNpcBeep.hideFlags = HideFlags.DontSave;
        preparedNpcBeep.SetData(blip.Samples, 0);
        preparedFrom = npcBeepClip; preparedSeconds = seconds;
        Trace($"VoicePCM prepared source={npcBeepClip.name} sourceStart={blip.SourceStartSeconds:F3}s duration={preparedNpcBeep.length:F3}s rms={blip.Rms:F4} peak={blip.Peak:F3} fallback={blip.GeneratedFallback}");
    }
    [ContextMenu("Test NPC Beep")]
    public void TestNpcBeep() { PlayBeep(true); }
    [ContextMenu("Log Audio State")]
    public void LogAudioState()
    {
        Debug.Log($"[GymAudio][State] owner={(Instance != null ? Instance.GetInstanceID() : 0)} this={GetInstanceID()} ready={IsReady} dialogueLoaded={HasLoadedDialogueScene()} target={targetVolume:F3} listenerVolume={AudioListener.volume:F2} listenerPause={AudioListener.pause}", this);
        foreach (GymAudioManager manager in FindObjectsByType<GymAudioManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Debug.Log($"[GymAudio][Manager] id={manager.GetInstanceID()} root={manager.transform.root.name} enabled={manager.isActiveAndEnabled}", manager);
        foreach (AudioController legacy in FindObjectsByType<AudioController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Debug.Log($"[GymAudio][Legacy] id={legacy.GetInstanceID()} object={legacy.name} enabled={legacy.isActiveAndEnabled} source={SourceLabel(legacy.audioSource)}", legacy);
        foreach (AudioSource source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Debug.Log($"[GymAudio][Source] {SourceLabel(source)} playing={source.isPlaying} enabled={source.isActiveAndEnabled} volume={source.volume:F3} mute={source.mute} loop={source.loop} clip={(source.clip != null ? source.clip.name : "NONE / OneShot")}", source);
    }
    private void Trace(string message) { if (logDiagnostics) Debug.Log("[GymAudio] " + message, this); }
    private static string SourceLabel(AudioSource source) => source != null ? $"{source.name}#{source.GetInstanceID()}" : "NONE";
}
