using UnityEngine;

namespace FinalProject.Gym.Core
{
    // Optional explicit selection for untagged cameras or scenes with a separate UI camera.
    [DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class AnxietyGameplayCamera : MonoBehaviour
    {
        public Camera Camera => GetComponent<Camera>();
        private void OnEnable() { if (AnxietyEffectsController.Instance != null) AnxietyEffectsController.Instance.RebindCamera(); }
        private void OnDisable() { if (AnxietyEffectsController.Instance != null) AnxietyEffectsController.Instance.RebindCamera(); }
    }
}
