using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace FinalProject.Gym.Core
{
    [DisallowMultipleComponent]
    public sealed class AnxietyEffectsController : MonoBehaviour
    {
        [SerializeField, Tooltip("Optional gameplay camera. Empty: choose a camera in the active scene.")]
        private Camera targetCamera;
        [SerializeField] private bool shakeEnabled = true;
        [SerializeField] private bool reduceMotion;
        [SerializeField] private AnxietyShakeProfile shakeProfile = new AnxietyShakeProfile();
        // A new serialized name intentionally replaces the old scene's saved 12 Hz value.
        [SerializeField, Range(0.25f, 8f), Tooltip("Oscillations per second. 2 is the slower default; try 1 for gentler motion.")]
        private float shakeFrequencyHz = 2f;
        [SerializeField, Min(0.1f)] private float perspectiveReferenceDepth = 10f;
        private GymGameBridge bridge;
        private AnxietyManager anxiety;
        private AnxietyVignetteGraphic vignette;
        private Camera appliedCamera;
        private Matrix4x4 originalMatrix;
        private bool originalWasAutomatic;
        private bool matrixApplied;
        private bool ownsService;
        private bool configured;
        private bool applicationPaused;
        private float amplitude;
        private float phase;
        private float nextCameraCheck;
        public static AnxietyEffectsController Instance { get; private set; }
        public event Action<float> OptionalDistortionIntensityChanged;
        public float Intensity { get; private set; }
        public float AnxietyNormalized => anxiety != null ? anxiety.AnxietyNormalized : 0f;
        public Vector2 OffsetAt720Pixels { get; private set; }
        public Camera GameplayCamera => targetCamera;
        public float OptionalDistortionIntensity => reduceMotion ? 0f : Intensity;
        public bool ReduceMotion
        {
            get => reduceMotion;
            set
            {
                if (reduceMotion == value) return;
                reduceMotion = value;
                if (value) { RestoreCamera(); OffsetAt720Pixels = Vector2.zero; }
                OptionalDistortionIntensityChanged?.Invoke(OptionalDistortionIntensity);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() { Instance = null; }

        public static AnxietyEffectsController EnsureInstance(GymGameManager game)
        {
            AnxietyEffectsController effects = game.GetComponent<AnxietyEffectsController>();
            return effects != null ? effects : game.gameObject.AddComponent<AnxietyEffectsController>();
        }

        // Scene components are Inspector presets. Only the component on the existing
        // persistent GymGameManager subscribes to rendering, including after the gym unloads.
        public void Bind(GymGameBridge context, AnxietyVignetteGraphic graphic, AnxietyEffectsController preset = null)
        {
            bridge = context;
            if (vignette != null && vignette != graphic) vignette.SetIntensity(0f);
            vignette = graphic;
            anxiety = context.Anxiety;
            if (preset != null && preset != this)
            {
                shakeProfile = (preset.shakeProfile ?? new AnxietyShakeProfile()).NormalizedCopy();
                shakeEnabled = preset.shakeEnabled;
                shakeFrequencyHz = preset.shakeFrequencyHz;
                perspectiveReferenceDepth = preset.perspectiveReferenceDepth;
                targetCamera = preset.targetCamera;
                if (!configured) reduceMotion = preset.reduceMotion;
            }
            configured = true;
            RebindCamera();
        }

        public void Unbind(GymGameBridge context)
        {
            if (bridge != context) return;
            if (vignette != null) vignette.SetIntensity(0f);
            vignette = null;
            bridge = null; // Keep shared anxiety/effects alive for standalone minigame scenes.
            RestoreCamera();
        }

        private void OnEnable()
        {
            if (!Application.isPlaying || GetComponent<GymGameManager>() == null) return;
            if (Instance != null && Instance != this) return;
            ownsService = true;
            Instance = this;
            shakeProfile = (shakeProfile ?? new AnxietyShakeProfile()).NormalizedCopy();
            anxiety = GetComponent<AnxietyManager>();
            RenderPipelineManager.beginCameraRendering += BeginSrp;
            RenderPipelineManager.endCameraRendering += EndSrp;
            Camera.onPreCull += BeginBuiltin;
            Camera.onPostRender += EndBuiltin;
            SceneManager.sceneLoaded += SceneLoaded;
            SceneManager.activeSceneChanged += ActiveSceneChanged;
            SceneManager.sceneUnloaded += SceneUnloaded;
            RebindCamera();
        }

        private void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            RestoreCamera(); RebindCamera();
        }
        private void ActiveSceneChanged(Scene before, Scene after) { RestoreCamera(); RebindCamera(); }
        private void SceneUnloaded(Scene scene) { RestoreCamera(); RebindCamera(); }

        public void RebindCamera()
        {
            if (!ownsService) return;
            Scene active = SceneManager.GetActiveScene();
            Camera chosen = null;
            foreach (AnxietyGameplayCamera binding in FindObjectsByType<AnxietyGameplayCamera>(FindObjectsSortMode.None))
                if (binding.gameObject.scene == active && binding.isActiveAndEnabled && Usable(binding.Camera))
                { chosen = binding.Camera; break; }
            if (chosen == null && Usable(targetCamera) && targetCamera.gameObject.scene == active) chosen = targetCamera;
            Camera main = Camera.main;
            if (chosen == null && Usable(main) && main.gameObject.scene == active) chosen = main;
            if (chosen == null)
                foreach (Camera camera in Camera.allCameras)
                    if (Usable(camera) && camera.gameObject.scene == active && (chosen == null || camera.depth < chosen.depth)) chosen = camera;
            targetCamera = chosen;
            nextCameraCheck = Time.unscaledTime + 0.5f;
        }

        private static bool Usable(Camera camera) => camera != null && camera.isActiveAndEnabled
            && camera.cameraType == CameraType.Game && camera.targetTexture == null;

        private void LateUpdate()
        {
            if (!ownsService) return;
            if (anxiety == null) anxiety = GetComponent<AnxietyManager>();
            if (Time.unscaledTime >= nextCameraCheck) RebindCamera();
            bool suspended = applicationPaused || Time.timeScale <= 0f
                || (bridge != null && bridge.isActiveAndEnabled && bridge.IsModal);
            float previous = OptionalDistortionIntensity;
            float target = anxiety != null ? shakeProfile.Evaluate(anxiety.Value) : 0f;
            amplitude = suspended ? 0f : shakeProfile.Smooth(amplitude, target, Time.unscaledDeltaTime);
            Intensity = shakeProfile.maximumPixels > 0f ? Mathf.Clamp01(amplitude / shakeProfile.maximumPixels) : 0f;
            phase += suspended ? 0f : Time.unscaledDeltaTime * shakeFrequencyHz * Mathf.PI * 2f;
            Vector2 noise = new Vector2(Mathf.Sin(phase + 0.4f * Mathf.Sin(phase * 0.31f)),
                Mathf.Sin(phase * 1.17f + 1.3f));
            OffsetAt720Pixels = shakeEnabled && !reduceMotion && !suspended
                ? Vector2.ClampMagnitude(noise, 1f) * Mathf.Min(amplitude, shakeProfile.pixelLimit) : Vector2.zero;
            if (suspended || reduceMotion || !shakeEnabled) RestoreCamera();
            if (vignette != null) vignette.SetIntensity(Intensity);
            if (!Mathf.Approximately(previous, OptionalDistortionIntensity)) OptionalDistortionIntensityChanged?.Invoke(OptionalDistortionIntensity);
        }

        private void BeginSrp(ScriptableRenderContext context, Camera camera) { ApplyCamera(camera); }
        private void EndSrp(ScriptableRenderContext context, Camera camera) { if (camera == appliedCamera) RestoreCamera(); }
        private void BeginBuiltin(Camera camera) { if (GraphicsSettings.currentRenderPipeline == null) ApplyCamera(camera); }
        private void EndBuiltin(Camera camera) { if (GraphicsSettings.currentRenderPipeline == null && camera == appliedCamera) RestoreCamera(); }

        private void ApplyCamera(Camera camera)
        {
            if (!ownsService || camera != targetCamera || OffsetAt720Pixels.sqrMagnitude < 0.0001f) return;
            RestoreCamera();
            float viewHeight = camera.orthographic ? camera.orthographicSize * 2f
                : 2f * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * 0.5f) * perspectiveReferenceDepth;
            Vector2 offset = OffsetAt720Pixels * (viewHeight / 720f);
            appliedCamera = camera;
            originalMatrix = camera.worldToCameraMatrix;
            Matrix4x4 automatic = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * camera.transform.worldToLocalMatrix;
            originalWasAutomatic = true;
            for (int i = 0; i < 16; i++)
                if (Mathf.Abs(originalMatrix[i] - automatic[i]) > 0.00001f) { originalWasAutomatic = false; break; }
            camera.worldToCameraMatrix = Matrix4x4.Translate(new Vector3(-offset.x, -offset.y, 0f)) * originalMatrix;
            matrixApplied = true;
        }

        private void RestoreCamera()
        {
            if (matrixApplied && appliedCamera != null)
            {
                if (originalWasAutomatic) appliedCamera.ResetWorldToCameraMatrix();
                else appliedCamera.worldToCameraMatrix = originalMatrix;
            }
            matrixApplied = false;
            appliedCamera = null;
        }

        private void OnApplicationPause(bool value) { applicationPaused = value; if (value) ClearImmediately(); }
        private void OnDisable()
        {
            if (!ownsService) return;
            RenderPipelineManager.beginCameraRendering -= BeginSrp;
            RenderPipelineManager.endCameraRendering -= EndSrp;
            Camera.onPreCull -= BeginBuiltin;
            Camera.onPostRender -= EndBuiltin;
            SceneManager.sceneLoaded -= SceneLoaded;
            SceneManager.activeSceneChanged -= ActiveSceneChanged;
            SceneManager.sceneUnloaded -= SceneUnloaded;
            ClearImmediately();
            if (Instance == this) Instance = null;
            ownsService = false;
        }

        public void ClearImmediately()
        {
            RestoreCamera(); amplitude = 0f; Intensity = 0f; OffsetAt720Pixels = Vector2.zero;
            if (vignette != null) vignette.SetIntensity(0f);
            OptionalDistortionIntensityChanged?.Invoke(0f);
        }

        private void OnValidate()
        {
            shakeProfile = (shakeProfile ?? new AnxietyShakeProfile()).NormalizedCopy();
            shakeFrequencyHz = Mathf.Clamp(shakeFrequencyHz, 0.25f, 8f);
        }
    }
}
