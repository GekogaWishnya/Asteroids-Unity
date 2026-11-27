using System;
using Asteroids.Common;
using Asteroids.Core;
using NUnit.Framework;
using UnityEngine;
using Zenject;

namespace Asteroids.UI.Tests
{
    [TestFixture]
    public sealed class MobileControlsViewModelTests
    {
        private sealed class Schemes : IInputSchemes
        {
            private readonly ObservableValue<InputScheme> _active = new(InputScheme.Gameplay);

            public IObservableValue<InputScheme> Active => _active;

            public void Activate(InputScheme scheme) => _active.Value = scheme;
        }

        private sealed class RecordingInput : ITouchShipInput
        {
            public Vector2 Stick { get; private set; }
            public bool FireHeld { get; private set; }

            public event Action ResetPerformed;

            public void SetStick(Vector2 position) => Stick = position;

            public void SetHeld(WeaponSlot slot, bool held) => FireHeld = held;

            public void Reset()
            {
                Stick = Vector2.zero;
                FireHeld = false;
                ResetPerformed?.Invoke();
            }
        }

        [Test]
        public void Desktop_HasNoVisibleHudOrTouchRestartParticipant()
        {
            var container = new DiContainer();
            container.Bind<IInputSchemes>().FromInstance(new Schemes());
            container.Bind<ControlMode>().FromInstance(ControlMode.Desktop);
            UIInstaller.Install(container);

            Assert.That(container.Resolve<MobileControlsViewModel>().IsVisible.Value, Is.False);
            Assert.That(container.ResolveAll<IRestartable>(), Is.Empty);
        }

        [Test]
        public void LeavingGameplay_ResetsInputAndRejectsWritesUntilGameplayResumes()
        {
            var schemes = new Schemes();
            var input = new RecordingInput();
            using var hud = new MobileControlsViewModel(schemes, ControlMode.Touch, input);
            hud.SetStick(Vector2.up);
            hud.SetHeld(WeaponSlot.Primary, true);
            Assert.That(input.FireHeld, Is.True);
            Assert.That(input.Stick, Is.EqualTo(Vector2.up));

            schemes.Activate(InputScheme.None);
            schemes.Activate(InputScheme.UI);
            hud.SetStick(Vector2.one);
            hud.SetHeld(WeaponSlot.Primary, true);

            Assert.That(hud.IsVisible.Value, Is.False);
            Assert.That(input.Stick, Is.EqualTo(Vector2.zero));
            Assert.That(input.FireHeld, Is.False);

            schemes.Activate(InputScheme.Gameplay);

            Assert.That(hud.IsVisible.Value, Is.True);
            Assert.That(input.Stick, Is.EqualTo(Vector2.zero));
            Assert.That(input.FireHeld, Is.False);
        }

        [Test]
        public void InputReset_ClearsStateAndNotifiesTheVisibleHud()
        {
            var container = new DiContainer();
            var input = new RecordingInput();
            container.Bind<IInputSchemes>().FromInstance(new Schemes());
            container.Bind<ControlMode>().FromInstance(ControlMode.Touch);
            container.Bind<ITouchShipInput>().FromInstance(input);
            UIInstaller.Install(container);
            var hud = container.Resolve<MobileControlsViewModel>();
            var resetCount = 0;
            hud.InputReset += () => resetCount++;
            hud.SetStick(Vector2.one);
            hud.SetHeld(WeaponSlot.Primary, true);

            input.Reset();

            Assert.That(hud.IsVisible.Value, Is.True);
            Assert.That(resetCount, Is.EqualTo(1));
            Assert.That(input.Stick, Is.EqualTo(Vector2.zero));
            Assert.That(input.FireHeld, Is.False);
        }

        [TestCase(ControlMode.Touch, false)]
        [TestCase(ControlMode.Desktop, true)]
        public void ModeAndTouchBinding_Disagree_Throws(ControlMode mode, bool hasTouchInput)
        {
            Assert.Throws<InvalidOperationException>(() =>
                new MobileControlsViewModel(new Schemes(), mode, hasTouchInput ? new RecordingInput() : null));
        }
    }
}
