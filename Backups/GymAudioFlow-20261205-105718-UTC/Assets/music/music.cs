using UnityEngine;

public class AudioController : MonoBehaviour
{
    public AudioSource audioSource;
    public AudioClip bgmClip;
    public AudioClip sfxClip;

    void Start()
    {
        // 設定並播放背景音樂
        audioSource.clip = bgmClip;
        audioSource.loop = true; // 開啟循環
        audioSource.Play();
        DontDestroyOnLoad(gameObject);
    }

    public void PlayButtonSound()
    {
        // 播放一次性音效（第二個參數為音量倍率 0.0f ~ 1.0f）
        audioSource.PlayOneShot(sfxClip, 0.8f);
    }
}