using System;
using Asteroids.Core;
using NUnit.Framework;
using UnityEngine;

namespace Asteroids.Controls.Tests
{
    [TestFixture]
    public sealed class TouchShipInputTests
    {
        private TouchShipInput _input;
        private IFireInput Primary => _input.For(WeaponSlot.Primary);
        private IFireInput Alternate => _input.For(WeaponSlot.Alternate);

        [SetUp]
        public void SetUp() => _input = new TouchShipInput(0.15f);

        [TestCase(0f, 0.25f, 0.25f)]
        [TestCase(0.5f, 0.25f, 0f)]
        [TestCase(0.5f, 0.75f, 0.5f)]
        public void SetStick_UsesTheConfiguredDeadZone(float deadZone, float position, float expected)
        {
            var input = new TouchShipInput(deadZone);
            input.SetStick(new Vector2(-position, position));
            Assert.That(input.Turn, Is.EqualTo(-expected).Within(0.0001f));
            Assert.That(input.Thrust, Is.EqualTo(expected).Within(0.0001f));
        }

        [TestCase(-0.1f)]
        [TestCase(1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void InvalidDeadZone_Throws(float deadZone) =>
            Assert.Throws<ArgumentOutOfRangeException>(() => new TouchShipInput(deadZone));

        [Test]
        public void New_IsNeutral() => AssertNeutral();

        [TestCase(0.1f, 0.1f, 0f, 0f)]
        [TestCase(-5f, 0f, -1f, 0f)]
        [TestCase(5f, 0f, 1f, 0f)]
        [TestCase(0f, -5f, 0f, 0f)]
        [TestCase(0f, 5f, 0f, 1f)]
        [TestCase(0.575f, 0f, 0.5f, 0f)]
        [TestCase(-3f, 4f, -1f, 1f)]
        [TestCase(0.1f, 1f, 0f, 1f)]
        [TestCase(-1f, 0.1f, -1f, 0f)]
        public void SetStick_AppliesDeadZoneAndClampsEachAxisIndependently(
            float x, float y, float expectedTurn, float expectedThrust)
        {
            _input.SetStick(new Vector2(x, y));

            Assert.That(_input.Turn, Is.EqualTo(expectedTurn).Within(0.0001f));
            Assert.That(_input.Thrust, Is.EqualTo(expectedThrust).Within(0.0001f));
        }

        [Test]
        public void SetHeld_ControlsEachWeaponIndependently()
        {
            _input.SetHeld(WeaponSlot.Primary, true);
            Assert.That(Primary.IsFiring, Is.True);
            Assert.That(Alternate.IsFiring, Is.False);

            _input.SetHeld(WeaponSlot.Alternate, true);
            Assert.That(Primary.IsFiring, Is.True);
            Assert.That(Alternate.IsFiring, Is.True);

            _input.SetHeld(WeaponSlot.Primary, false);
            Assert.That(Primary.IsFiring, Is.False);
            Assert.That(Alternate.IsFiring, Is.True);
        }

        [Test]
        public void Reset_ClearsStickAndBothWeapons()
        {
            _input.SetStick(Vector2.one);
            _input.SetHeld(WeaponSlot.Primary, true);
            _input.SetHeld(WeaponSlot.Alternate, true);

            _input.Reset();

            AssertNeutral();
        }

        [Test]
        public void Reset_NotifiesOnceAfterStateIsNeutral()
        {
            _input.SetStick(Vector2.one);
            _input.SetHeld(WeaponSlot.Primary, true);
            var notifications = 0;
            var wasNeutral = false;
            _input.ResetPerformed += () =>
            {
                notifications++;
                wasNeutral = IsNeutral();
            };

            _input.Reset();

            Assert.That(notifications, Is.EqualTo(1));
            Assert.That(wasNeutral, Is.True);
        }

        [Test]
        public void Restart_NotifiesOnceAfterStateIsNeutral()
        {
            _input.SetStick(Vector2.one);
            _input.SetHeld(WeaponSlot.Alternate, true);
            var notifications = 0;
            var wasNeutral = false;
            _input.ResetPerformed += () =>
            {
                notifications++;
                wasNeutral = IsNeutral();
            };

            ((IRestartable)_input).Restart();

            Assert.That(notifications, Is.EqualTo(1));
            Assert.That(wasNeutral, Is.True);
        }

        [Test]
        public void UnknownWeaponSlot_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _input.For((WeaponSlot)42));
            Assert.Throws<ArgumentOutOfRangeException>(() => _input.SetHeld((WeaponSlot)42, true));
        }

        [Test]
        public void GatedTrigger_EnteringGameplayHeld_RequiresAReleaseBeforeFire()
        {
            var schemes = new InputSchemes();
            using var gated = new SchemeGatedShipInput(_input, schemes);
            var primary = gated.For(WeaponSlot.Primary);
            _input.SetHeld(WeaponSlot.Primary, true);
            schemes.Activate(InputScheme.Gameplay);
            gated.Tick();
            Assert.That(primary.IsFiring, Is.False);

            _input.Reset();
            gated.Tick();
            _input.SetHeld(WeaponSlot.Primary, true);
            Assert.That(primary.IsFiring, Is.True);

            schemes.Activate(InputScheme.UI);
            Assert.That(primary.IsFiring, Is.False);
            schemes.Activate(InputScheme.Gameplay);
            gated.Tick();
            Assert.That(primary.IsFiring, Is.False);
        }

        private void AssertNeutral()
        {
            Assert.That(_input.Turn, Is.Zero);
            Assert.That(_input.Thrust, Is.Zero);
            Assert.That(Primary.IsFiring, Is.False);
            Assert.That(Alternate.IsFiring, Is.False);
        }

        private bool IsNeutral() =>
            _input.Turn == 0f && _input.Thrust == 0f && !Primary.IsFiring && !Alternate.IsFiring;
    }
}
