using UnityEngine;

namespace Asteroids.UI.Components
{
    [DisallowMultipleComponent]
    public sealed class MainMenuScreen : MonoBehaviour
    {
        private MainMenuViewModel _viewModel;

        private void Awake() => _viewModel = new MainMenuViewModel(new UnityMenuNavigation());

        public void Play() => _viewModel.Play();

        public void Quit() => _viewModel.Quit();
    }
}