using UnityEngine;

[DisallowMultipleComponent]
public class AudioController : MonoBehaviour
{
    private static AudioController legacyOwner;
    public AudioSource audioSource;
    public AudioClip bgmClip;
    public AudioClip sfxClip;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic() { legacyOwner = null; }

    void Start()
    {
        if (GymAudioManager.Instance != null)
        {
            if (audioSource != null && audioSource != GymAudioManager.Instance.BgmSource && audioSource != GymAudioManager.Instance.VoiceSource)
                audioSource.Stop();
            Debug.Log("[GymAudio][Legacy] AudioController hands BGM ownership to GymAudioManager; no restart or volume write.", this);
            enabled = false;
            return;
        }
        if (legacyOwner != null && legacyOwner != this)
        {
            if (audioSource != null && audioSource != legacyOwner.audioSource) audioSource.Stop();
            Debug.LogWarning("[GymAudio][Legacy] Duplicate legacy BGM playback suppressed.", this);
            enabled = false;
            return;
        }
        if (audioSource == null || bgmClip == null)
        { Debug.LogWarning("[GymAudio][Legacy] Missing AudioSource/BGM Clip.", this); return; }
        legacyOwner = this;
        audioSource.clip = bgmClip;
        audioSource.loop = true;
        if (!audioSource.isPlaying) audioSource.Play();
        if (transform.parent == null) DontDestroyOnLoad(gameObject);
        Debug.LogWarning("[GymAudio][Legacy] Legacy fallback is playing; no GymAudioManager exists to duck BGM or play NPC beeps.", this);
    }

    public void PlayButtonSound()
    {
        AudioSource source = GymAudioManager.Instance != null && GymAudioManager.Instance.VoiceSource != null
            ? GymAudioManager.Instance.VoiceSource : audioSource;
        if (source != null && sfxClip != null) source.PlayOneShot(sfxClip, 0.8f);
    }
    private void OnDestroy() { if (legacyOwner == this) legacyOwner = null; }
}
