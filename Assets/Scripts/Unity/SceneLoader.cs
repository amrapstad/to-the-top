using Game.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Unity
{
    public class SceneLoader : MonoBehaviour
    {
        public void LoadScene(string sceneName)
        {
            SceneManager.LoadScene(sceneName);
        }

        public void LoadMenu()
        {
            LoadScene(SceneNames.MainMenu);
        }
    }
}