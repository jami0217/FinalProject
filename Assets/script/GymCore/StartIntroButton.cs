using UnityEngine;
using UnityEngine.SceneManagement;

namespace FinalProject.Gym.Core
{
    public sealed class StartIntroButton : MonoBehaviour
    {
        public void OpenIntroScene()
        {
            SceneManager.LoadScene("IntroScene");
        }
    }
}
