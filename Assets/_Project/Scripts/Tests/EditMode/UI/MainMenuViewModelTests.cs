using System;
using NUnit.Framework;

namespace Asteroids.UI.Tests
{
    [TestFixture]
    public sealed class MainMenuViewModelTests
    {
        private sealed class FakeNavigation : IMenuNavigation
        {
            public int Starts { get; private set; }
            public int Quits { get; private set; }
            public bool CanStart { get; set; } = true;

            public bool TryStartGame()
            {
                Starts++;
                return CanStart;
            }

            public bool TryOpenMainMenu() => throw new NotSupportedException();

            public void Quit() => Quits++;
        }

        [Test]
        public void Play_AfterTransitionStarts_IgnoresPlayAndQuit()
        {
            var navigation = new FakeNavigation();
            var viewModel = new MainMenuViewModel(navigation);

            viewModel.Play();
            viewModel.Play();
            viewModel.Quit();

            Assert.That(navigation.Starts, Is.EqualTo(1));
            Assert.That(navigation.Quits, Is.Zero);
        }

        [Test]
        public void Play_WhenTransitionDoesNotStart_AllowsRetry()
        {
            var navigation = new FakeNavigation { CanStart = false };
            var viewModel = new MainMenuViewModel(navigation);

            viewModel.Play();
            navigation.CanStart = true;
            viewModel.Play();

            Assert.That(navigation.Starts, Is.EqualTo(2));
        }

        [Test]
        public void Quit_BeforeTransition_RequestsApplicationExit()
        {
            var navigation = new FakeNavigation();
            var viewModel = new MainMenuViewModel(navigation);

            viewModel.Quit();

            Assert.That(navigation.Quits, Is.EqualTo(1));
        }
    }
}
