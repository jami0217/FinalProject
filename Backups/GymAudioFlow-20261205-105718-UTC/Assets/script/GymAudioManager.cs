using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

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

    private Coroutine fadeRoutine;
    private int visibleCharacterCounter;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (bgmSource == null)
            bgmSource = GetComponent<AudioSource>();
        if (bgmSource == null || voiceSource == null || bgmClip == null)
        {
            Debug.LogError("GymAudioManager: Assign BGM Source, Voice Source and BGM Clip in Inspector.", this);
            enabled = false;
            return;
        }
        if (bgmSource == voiceSource)
        {
            Debug.LogError("GymAudioManager: BGM and Voice Sources must be different.", this);
            enabled = false;
            return;
        }
        bgmSource.playOnAwake = false;
        bgmSource.loop = true;
        bgmSource.spatialBlend = 0f;
        bgmSource.clip = bgmClip;
        bgmSource.volume = SceneManager.GetActiveScene().name == dialogueSceneName
            ? normalBgmVolume * dialogueVolumeRatio : normalBgmVolume;

        voiceSource.playOnAwake = false;
        voiceSource.loop = false;
        voiceSource.spatialBlend = 0f;
        voiceSource.volume = 1f;
        if (!bgmSource.isPlaying) bgmSource.Play();
    }

    private void OnEnable()
    {
        if (Instance == this)
            SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SetDialogueMix(scene.name == dialogueSceneName);
        ResetTypingBeep();
    }

    public void SetDialogueMix(bool dialogueActive)
    {
        if (bgmSource == null) return;
        float target = normalBgmVolume * (dialogueActive ? dialogueVolumeRatio : 1f);
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeTo(target));
    }

    private IEnumerator FadeTo(float target)
    {
        float from = bgmSource.volume;
        if (fadeSeconds <= 0f)
        {
            bgmSource.volume = target;
            fadeRoutine = null;
            yield break;
        }
        float elapsed = 0f;
        while (elapsed < fadeSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            bgmSource.volume = Mathf.Lerp(from, target, Mathf.Clamp01(elapsed / fadeSeconds));
            yield return null;
        }
        bgmSource.volume = target;
        fadeRoutine = null;
    }

    public void ResetTypingBeep() => visibleCharacterCounter = 0;

    // Call ONCE for each newly revealed character from your existing typewriter coroutine.
    public void NotifyNpcCharacterRevealed(char character)
    {
        if (npcBeepClip == null || voiceSource == null || char.IsWhiteSpace(character) || char.IsPunctuation(character)) return;
        visibleCharacterCounter++;
        if (visibleCharacterCounter % charactersPerBeep == 0)
            voiceSource.PlayOneShot(npcBeepClip, npcBeepVolume);
    }

    // Useful to test the clip independently from the dialogue system.
    public void TestNpcBeep()
    {
        if (npcBeepClip != null && voiceSource != null)
            voiceSource.PlayOneShot(npcBeepClip, npcBeepVolume);
    }
}
