using System.Reflection;
using Asteroids.Common;
using Asteroids.Core;
using Asteroids.UI.Components;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using Zenject;

namespace Asteroids.UI.Tests
{
    [TestFixture]
    public sealed class InputModuleSchemeToggleTests
    {
        [TestCase(InputScheme.Gameplay)]
        [TestCase(InputScheme.UI)]
        public void FirstTouchScheme_EnablesPointerInputWithoutNavigation(InputScheme scheme)
        {
            var root = new GameObject(nameof(InputModuleSchemeToggleTests));
            root.SetActive(false);

            try
            {
                var eventSystem = root.AddComponent<EventSystem>();
                var module = root.AddComponent<StandaloneInputModule>();
                var toggle = root.AddComponent<InputModuleSchemeToggle>();
                var schemes = new Schemes();
                schemes.Activate(scheme);
                var container = new DiContainer();
                container.Bind<IInputSchemes>().FromInstance(schemes);
                container.Bind<ControlMode>().FromInstance(ControlMode.Touch);
                container.Inject(toggle);

                root.SetActive(true);
                // Initialize only this component in EditMode.
                typeof(InputModuleSchemeToggle)
                    .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(toggle, null);

                Assert.That(module.enabled, Is.True);
                Assert.That(module.inputOverride, Is.TypeOf<MobileTouchInput>());
                Assert.That(eventSystem.sendNavigationEvents, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private sealed class Schemes : IInputSchemes
        {
            private readonly ObservableValue<InputScheme> _active = new(InputScheme.None);

            public IObservableValue<InputScheme> Active => _active;

            public void Activate(InputScheme scheme) => _active.Value = scheme;
        }
    }
}
