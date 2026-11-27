using Asteroids.Core;
using NUnit.Framework;
using Zenject;

namespace Asteroids.Controls.Tests
{
    /// <summary>
    /// The game must read the scheme-gated input, never the raw one, and the raw one must still validate the
    /// Input Manager axes at startup.
    /// </summary>
    [TestFixture]
    public sealed class ControlsInstallerTests
    {
        private static DiContainer Install(bool useTouch = false, float stickDeadZone = 0.15f)
        {
            var container = new DiContainer();
            ControlsInstaller.Install(container, useTouch ? ControlMode.Touch : ControlMode.Desktop, stickDeadZone);
            return container;
        }

        [Test]
        public void MovementAndTriggers_AreTheSchemeGatedInput()
        {
            var container = Install();

            Assert.That(container.Resolve<IMovementInput>(), Is.InstanceOf<SchemeGatedShipInput>());
            Assert.That(container.Resolve<IWeaponTriggers>(), Is.SameAs(container.Resolve<IMovementInput>()));
        }

        /// <summary>
        /// The frame schedule ticks the gated input by its concrete type, so it must resolve to the very instance the
        /// game reads; a second instance would sample triggers nobody fires with.
        /// </summary>
        [Test]
        public void GatedInput_ResolvesByItsOwnTypeToTheSameInstance()
        {
            var container = Install();

            Assert.That(container.Resolve<SchemeGatedShipInput>(), Is.SameAs(container.Resolve<IMovementInput>()));
        }

        /// <summary>Nothing in Controls may tick itself any more; the frame schedule owns every tick.</summary>
        [Test]
        public void NothingIsAZenjectTickable()
        {
            var container = Install();

            Assert.That(container.ResolveAll<ITickable>(), Is.Empty);
        }

        [Test]
        public void RawInput_IsInitializedToCheckTheAxes()
        {
            var container = Install();

            Assert.That(container.ResolveAll<IInitializable>(), Has.Some.InstanceOf<ShipInput>());
            Assert.That(container.HasBinding<ITouchShipInput>(), Is.False);
        }

        [Test]
        public void TouchMode_UsesTheSameSourceForUiWritesAndGatedReads()
        {
            var container = Install(useTouch: true);
            var writer = container.Resolve<ITouchShipInput>();
            var gated = container.Resolve<SchemeGatedShipInput>();
            container.Resolve<IInputSchemes>().Activate(InputScheme.Gameplay);
            gated.Tick();

            writer.SetHeld(WeaponSlot.Primary, true);

            Assert.That(container.Resolve<IWeaponTriggers>(), Is.SameAs(gated));
            Assert.That(gated.For(WeaponSlot.Primary).IsFiring, Is.True);
            Assert.That(container.ResolveAll<IInitializable>(), Is.Empty);
            Assert.That(container.HasBinding<IAxisReader>(), Is.False);
            Assert.That(container.ResolveAll<IRestartable>(), Has.Exactly(1).SameAs(writer));
        }

        [Test]
        public void TouchMode_PassesTheConfiguredDeadZoneToTheSource()
        {
            var container = Install(useTouch: true, stickDeadZone: 0.5f);
            container.Resolve<IInputSchemes>().Activate(InputScheme.Gameplay);
            container.Resolve<ITouchShipInput>().SetStick(new UnityEngine.Vector2(0.75f, 0.25f));
            var input = container.Resolve<IMovementInput>();
            Assert.That(input.Turn, Is.EqualTo(0.5f));
            Assert.That(input.Thrust, Is.Zero);
        }

        [Test]
        public void InputSchemes_IsASingleton()
        {
            var container = Install();

            Assert.That(container.Resolve<IInputSchemes>(), Is.SameAs(container.Resolve<IInputSchemes>()));
        }
    }
}
