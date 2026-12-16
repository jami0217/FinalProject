using UnityEngine;
using UnityEngine.SceneManagement;

namespace FinalProject.Gym.Core
{
    public static class IntroSceneBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "gym" || !IntroSceneController.introSeen) return;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Transform introPanel = FindChild(root.transform, "IntroStory");
                if (introPanel == null) continue;
                introPanel.gameObject.SetActive(false);
                return;
            }
        }

        private static Transform FindChild(Transform parent, string targetName)
        {
            if (parent.name == targetName) return parent;
            foreach (Transform child in parent)
            {
                Transform found = FindChild(child, targetName);
                if (found != null) return found;
            }
            return null;
        }
    }
}
