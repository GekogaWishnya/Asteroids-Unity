using UnityEngine;
using UnityEngine.SceneManagement;

namespace Asteroids.UI
{
    public sealed class UnityMenuNavigation : IMenuNavigation
    {
        public bool TryStartGame() => TryLoadScene("GameplayScene");

        public bool TryOpenMainMenu() => TryLoadScene("MainMenuScene");

        public void Quit() => Application.Quit();

        private static bool TryLoadScene(string sceneName)
        {
            if (Application.CanStreamedLevelBeLoaded(sceneName))
                return SceneManager.LoadSceneAsync(sceneName) != null;

            Debug.LogError($"Cannot load scene '{sceneName}'. Make sure it is enabled in Build Settings.");
            return false;
        }
    }
}