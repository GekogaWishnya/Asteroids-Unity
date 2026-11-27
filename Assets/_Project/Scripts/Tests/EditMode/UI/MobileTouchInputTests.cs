using Asteroids.UI.Components;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Asteroids.UI.Tests
{
    [TestFixture]
    public sealed class MobileTouchInputTests
    {
        private TouchRoutingState _routing;

        [SetUp]
        public void SetUp()
        {
            _routing = new TouchRoutingState();
            _routing.Reset(true);
        }

        [Test]
        public void MissingTouch_DispatchesOneCancellation()
        {
            Sample(Touch(7, TouchPhase.Began));

            Sample();
            Assert.That(Count(7, TouchPhase.Canceled), Is.EqualTo(1));

            Sample();
            Assert.That(Count(7, TouchPhase.Canceled), Is.Zero);
        }

        [Test]
        public void InterruptedTouches_AreCanceledBeforeFreshPresses()
        {
            Sample(Touch(7, TouchPhase.Began));
            _routing.Interrupt();

            Sample(Touch(8, TouchPhase.Began));

            Assert.That(_routing.Count, Is.EqualTo(2));
            Assert.That(_routing.GetTouch(0).fingerId, Is.EqualTo(7));
            Assert.That(_routing.GetTouch(0).phase, Is.EqualTo(TouchPhase.Canceled));
            Assert.That(_routing.GetTouch(1).fingerId, Is.EqualTo(8));
            Assert.That(_routing.GetTouch(1).phase, Is.EqualTo(TouchPhase.Began));
        }

        [Test]
        public void EnablingRouting_RequiresAFreshGesture()
        {
            _routing.Reset(false);
            _routing.Reset(true);

            Sample(Touch(7, TouchPhase.Moved));

            Assert.That(_routing.Count, Is.Zero);
        }

        [Test]
        public void ContinuingTouch_IsForwardedUntilReleased()
        {
            Sample(Touch(7, TouchPhase.Began));

            Sample(Touch(7, TouchPhase.Moved));
            Assert.That(_routing.Count, Is.EqualTo(1));
            Assert.That(Count(7, TouchPhase.Moved), Is.EqualTo(1));

            Sample(Touch(7, TouchPhase.Ended));
            Assert.That(_routing.Count, Is.EqualTo(1));
            Assert.That(Count(7, TouchPhase.Ended), Is.EqualTo(1));

            Sample();
            Assert.That(_routing.Count, Is.Zero);
        }

        [Test]
        public void ReusedFingerId_CancelsThePreviousGestureBeforeTheNewPress()
        {
            Sample(Touch(7, TouchPhase.Began));

            Sample(Touch(7, TouchPhase.Began));

            Assert.That(_routing.Count, Is.EqualTo(2));
            Assert.That(_routing.GetTouch(0).fingerId, Is.EqualTo(7));
            Assert.That(_routing.GetTouch(0).phase, Is.EqualTo(TouchPhase.Canceled));
            Assert.That(_routing.GetTouch(1).fingerId, Is.EqualTo(7));
            Assert.That(_routing.GetTouch(1).phase, Is.EqualTo(TouchPhase.Began));
        }

        [Test]
        public void AttachTo_ReusesOneAdapterAndValidatesTheEventSystem()
        {
            var root = new GameObject(nameof(AttachTo_ReusesOneAdapterAndValidatesTheEventSystem));
            try
            {
                root.AddComponent<EventSystem>();
                var module = root.AddComponent<StandaloneInputModule>();
                var first = MobileTouchInput.AttachTo(module);
                var second = MobileTouchInput.AttachTo(module);

                Assert.That(second, Is.SameAs(first));
                Assert.That(module.inputOverride, Is.SameAs(first));
                Assert.That(root.GetComponents<MobileTouchInput>(), Has.Length.EqualTo(1));
                Assert.Throws<System.ArgumentNullException>(() => MobileTouchInput.AttachTo(null));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private void Sample(params Touch[] touches)
        {
            Assert.That(_routing.BeginFrame(), Is.True);
            foreach (var touch in touches)
                _routing.Route(touch);
            _routing.CompleteFrame();
        }

        private int Count(int fingerId, TouchPhase phase)
        {
            var count = 0;
            for (var i = 0; i < _routing.Count; i++)
            {
                var touch = _routing.GetTouch(i);
                if (touch.fingerId == fingerId && touch.phase == phase) count++;
            }

            return count;
        }

        private static Touch Touch(int fingerId, TouchPhase phase) =>
            new() { fingerId = fingerId, phase = phase, type = TouchType.Direct };
    }
}
