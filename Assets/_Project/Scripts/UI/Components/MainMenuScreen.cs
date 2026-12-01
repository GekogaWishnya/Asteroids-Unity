using System;
using Asteroids.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using SimulatedApplication = UnityEngine.Device.Application;

namespace Asteroids.UI.Components
{
    [DisallowMultipleComponent]
    public sealed class MainMenuScreen : MonoBehaviour
    {
        [SerializeField] private StandaloneInputModule inputModule;

        private MainMenuViewModel _viewModel;

        private void Awake()
        {
            _viewModel = new MainMenuViewModel(new UnityMenuNavigation());
            var controlMode = SimulatedApplication.isMobilePlatform ? ControlMode.Touch : ControlMode.Desktop;
            if (controlMode != ControlMode.Touch) return;

            if (!inputModule)
                throw new InvalidOperationException(
                    $"{nameof(MainMenuScreen)} on '{name}' needs the menu input module.");

            MobileTouchInput.AttachTo(inputModule).ResetRouting(true);
            var eventSystem = inputModule.GetComponent<EventSystem>();
            eventSystem.firstSelectedGameObject = null;
            eventSystem.sendNavigationEvents = false;
            foreach (var button in GetComponentsInChildren<Button>(true))
            {
                button.navigation = new Navigation { mode = Navigation.Mode.None };
            }
        }

        public void Play() => _viewModel.Play();

        public void Quit() => _viewModel.Quit();
    }
}