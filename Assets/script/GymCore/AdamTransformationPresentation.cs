using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace FinalProject.Gym.Core
{
    internal sealed class AdamTransformationPresentation
    {
        private readonly Player player;
        private readonly AdamVisualAppearance visual;
        private readonly AudioSource assignedSource;
        private readonly float volume;
        private readonly Vector3 offset;
        private readonly float pulsePeak;
        private AudioSource source;
        private bool ownsSource;
        private GameObject effect;
        private RectTransform notice;
        private CanvasGroup group;
        private TMP_Text title, message;
        private Vector3 originalScale;
        private bool pulsing;

        public AdamTransformationPresentation(Player owner, AdamVisualAppearance artwork, AudioSource optionalSfxSource,
            float sfxVolume, Vector3 effectOffset, float scalePeak)
        { player = owner; visual = artwork; assignedSource = optionalSfxSource; volume = sfxVolume; offset = effectOffset; pulsePeak = scalePeak; }

        public void Begin(AdamTransformationStage stage, GymCoreUI ui)
        {
            End();
            pulsing = visual.CanPulse;
            if (pulsing) originalScale = visual.Root.localScale;
            if (stage.transformationVfxPrefab != null)
            {
                if (AdamVisualAppearance.IsVisualOnly(stage.transformationVfxPrefab, out string problem))
                {
                    effect = Object.Instantiate(stage.transformationVfxPrefab, player.transform.position + offset, Quaternion.identity);
                    SceneManager.MoveGameObjectToScene(effect, player.gameObject.scene);
                    foreach (ParticleSystem particles in effect.GetComponentsInChildren<ParticleSystem>(true))
                    { ParticleSystem.MainModule main = particles.main; main.useUnscaledTime = true; particles.Play(true); }
                    foreach (Animator animator in effect.GetComponentsInChildren<Animator>(true)) animator.updateMode = AnimatorUpdateMode.UnscaledTime;
                }
                else Debug.LogWarning("[AdamGrowth] 忽略不安全的變身特效：" + problem, player);
            }
            if (stage.transformationSfx != null)
            { EnsureSfxSource(); source.PlayOneShot(stage.transformationSfx, Mathf.Clamp01(volume)); }
            EnsureNotice(ui);
            if (notice != null)
            {
                title.text = stage.stageName ?? string.Empty; message.text = stage.message ?? string.Empty;
                notice.gameObject.SetActive(!string.IsNullOrWhiteSpace(title.text) || !string.IsNullOrWhiteSpace(message.text));
                notice.SetAsLastSibling(); group.alpha = 0f;
            }
        }

        public void Tick(float elapsed, float duration, float flashDuration)
        {
            if (effect != null) effect.transform.position = player.transform.position + offset;
            if (pulsing && visual.Root != null)
                visual.Root.localScale = originalScale * (1f + (pulsePeak - 1f) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(elapsed / duration)));
            visual.Flash(flashDuration > 0f ? Mathf.Clamp01(1f - elapsed / flashDuration) : 0f);
            if (group != null) group.alpha = Mathf.Min(Mathf.Clamp01(elapsed / 0.1f), Mathf.Clamp01((duration - elapsed) / 0.2f));
        }

        public void CaptureScaleBase()
        {
            if (pulsing && visual.Root != null) originalScale = visual.Root.localScale;
        }

        public void End()
        {
            if (pulsing && visual.Root != null) visual.Root.localScale = originalScale;
            pulsing = false; visual.RestoreColors();
            if (effect != null) { effect.SetActive(false); Object.Destroy(effect); effect = null; }
            if (notice != null) notice.gameObject.SetActive(false);
            // Only the dedicated transformation source may be stopped here.
            if (source != null) source.Stop();
        }

        private void EnsureSfxSource()
        {
            if (source != null) return;
            GymAudioManager audio = GymAudioManager.Instance;
            bool reserved = assignedSource != null && (assignedSource == audio?.BgmSource
                || assignedSource == audio?.VoiceSource || assignedSource == audio?.HeartbeatSource);
            if (assignedSource != null && !reserved && assignedSource.transform.IsChildOf(player.transform)) source = assignedSource;
            else
            {
                if (assignedSource != null) Debug.LogWarning("[AdamGrowth] SFX Source 必須是玩家底下的獨立音源；已改用專用音源，保留 BGM。", player);
                source = player.gameObject.AddComponent<AudioSource>(); ownsSource = true;
            }
            source.playOnAwake = false; source.loop = false; source.spatialBlend = 0f; source.volume = 1f;
        }

        private void EnsureNotice(GymCoreUI ui)
        {
            if (notice != null || ui == null) return;
            notice = GymCoreFactory.Panel("AdamTransformationNotice", ui.transform,
                new Vector2(0.27f, 0.38f), new Vector2(0.73f, 0.6f), new Color32(20, 26, 39, 235));
            group = notice.gameObject.AddComponent<CanvasGroup>();
            group.interactable = group.blocksRaycasts = false;
            title = GymCoreFactory.Label("StageName", notice, string.Empty, new Vector2(0.04f, 0.55f), new Vector2(0.96f, 0.95f), 30f);
            message = GymCoreFactory.Label("Message", notice, string.Empty, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.53f), 24f);
            title.richText = message.richText = false;
            ChineseFontProvider.ApplyToChildren(notice, ui.chineseFont);
            foreach (Graphic graphic in notice.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
        }

        public void Dispose()
        {
            End();
            if (notice != null) Object.Destroy(notice.gameObject);
            if (ownsSource && source != null) Object.Destroy(source);
            source = null;
        }
    }
}
