using System;
using Asteroids.Core;
using UnityEngine;
using Zenject;
using SimulatedScreen = UnityEngine.Device.Screen;

namespace Asteroids.UI.Components
{
    [DisallowMultipleComponent]
    public sealed class MobileControlsHud : MonoBehaviour
    {
        [SerializeField] private RectTransform safeArea;
        [SerializeField] private TouchStick stick;
        [SerializeField] private TouchFireButton primaryFire;
        [SerializeField] private TouchFireButton alternateFire;

        private MobileControlsViewModel _viewModel;
        private IDisposable _visibility;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreenSize;

        [Inject]
        private void Construct(MobileControlsViewModel viewModel)
        {
            if (!safeArea || safeArea.parent != transform ||
                !stick || !stick.transform.IsChildOf(safeArea) ||
                !primaryFire || !primaryFire.transform.IsChildOf(safeArea) ||
                !alternateFire || !alternateFire.transform.IsChildOf(safeArea) || primaryFire == alternateFire)
                throw new InvalidOperationException(
                    $"{nameof(MobileControlsHud)} on '{name}' needs a stick and two distinct fire buttons under its safe area.");

            _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            stick.Bind(_viewModel);
            primaryFire.Bind(_viewModel, WeaponSlot.Primary);
            alternateFire.Bind(_viewModel, WeaponSlot.Alternate);
            if (isActiveAndEnabled) Listen();
        }

        private void OnEnable() => Listen();

        private void OnDisable()
        {
            if (_visibility == null) return;

            _visibility.Dispose();
            _visibility = null;
            _viewModel.ResetInput();
            _viewModel.InputReset -= ResetPointers;
            safeArea.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (_viewModel?.IsVisible.Value == true) ApplySafeArea();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) _viewModel?.ResetInput();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) _viewModel?.ResetInput();
        }

        private void Listen()
        {
            if (_viewModel == null || _visibility != null) return;

            _viewModel.InputReset += ResetPointers;
            _visibility = _viewModel.IsVisible.Subscribe(Show);
        }

        private void Show(bool visible)
        {
            if (visible) ApplySafeArea();
            safeArea.gameObject.SetActive(visible);
        }

        private void ResetPointers()
        {
            stick.ResetPointer();
            primaryFire.ResetPointer();
            alternateFire.ResetPointer();
        }

        private void ApplySafeArea()
        {
            var screen = new Vector2Int(SimulatedScreen.width, SimulatedScreen.height);
            var area = SimulatedScreen.safeArea;
            if (screen.x <= 0 || screen.y <= 0 || (screen == _lastScreenSize && area == _lastSafeArea))
                return;

            _lastScreenSize = screen;
            _lastSafeArea = area;
            _viewModel.ResetInput();

            safeArea.anchorMin = new Vector2(area.xMin / screen.x, area.yMin / screen.y);
            safeArea.anchorMax = new Vector2(area.xMax / screen.x, area.yMax / screen.y);
            safeArea.offsetMin = Vector2.zero;
            safeArea.offsetMax = Vector2.zero;
        }
    }
}