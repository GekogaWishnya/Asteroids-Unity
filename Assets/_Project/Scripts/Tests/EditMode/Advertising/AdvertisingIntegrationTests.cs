using System;
using System.Reflection;
using System.Threading;
using Asteroids.Core;
using Asteroids.Core.IConfigs;
using Asteroids.Installers;
using Asteroids.UI;
using Asteroids.UI.Components;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace Asteroids.Advertising.Tests
{
    public sealed class AdvertisingIntegrationTests
    {
        [Test]
        public void ProjectInstaller_SharesCounterAdapterAndActivityAcrossSceneContainers()
        {
            var root = new GameObject("advertising composition");
            try
            {
                var project = new DiContainer();
                var installer = root.AddComponent<ProjectInstaller>();
                project.Inject(installer);
                installer.InstallBindings();
                var first = new DiContainer(project);
                var second = new DiContainer(project);
                Assert.That(first.Resolve<CompletedRunAdCounter>(), Is.SameAs(second.Resolve<CompletedRunAdCounter>()));
                Assert.That(first.Resolve<IInterstitialAds>(), Is.TypeOf<SimulatedInterstitialAds>());
                Assert.That(first.Resolve<IInterstitialAds>(), Is.SameAs(second.Resolve<IInterstitialAds>()));
                Assert.That(first.Resolve<IApplicationActivity>(), Is.SameAs(second.Resolve<IApplicationActivity>()));
                Assert.That(root.GetComponentsInChildren<ApplicationActivity>(), Has.Length.EqualTo(1));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void RunEndScreen_DisablesBothButtonsWhileBusyAndRebindsAfterEnable()
        {
            var root = new GameObject("results binding");
            root.SetActive(false);
            var panel = new GameObject("panel");
            panel.transform.SetParent(root.transform);
            var replay = new GameObject("Replay", typeof(RectTransform), typeof(Button)).GetComponent<Button>();
            replay.transform.SetParent(panel.transform);
            var menu = new GameObject("Main Menu", typeof(RectTransform), typeof(Button)).GetComponent<Button>();
            menu.transform.SetParent(panel.transform);
            var session = new AdvertisingPolicyTests.Session();
            var ads = new PendingAds();
            using var vm = new RunEndViewModel(
                session,
                new ScreenConfig(),
                new Navigation(),
                ads,
                new Active(),
                new AdvertisingPolicyTests.Errors());
            try
            {
                var screen = root.AddComponent<RunEndScreen>();
                Set(screen, "panel", panel);
                Set(screen, "replayButton", replay);
                Set(screen, "mainMenuButton", menu);
                typeof(RunEndScreen).GetMethod("Construct", BindingFlags.NonPublic | BindingFlags.Instance)
                    .Invoke(screen, new object[] { vm, ControlMode.Touch });
                root.SetActive(true);
                Invoke(screen, "OnEnable");
                session.Finish(RunOutcome.Defeat);
                replay.onClick.Invoke();
                Assert.That(replay.interactable, Is.False);
                Assert.That(menu.interactable, Is.False);
                Invoke(screen, "OnDisable");
                root.SetActive(false);
                root.SetActive(true);
                Invoke(screen, "OnEnable");
                Assert.That(replay.interactable, Is.False);
                ads.Completion.TrySetResult();
                Assert.That(replay.interactable, Is.True);
                Assert.That(menu.interactable, Is.True);
                Assert.That(session.Restarts, Is.EqualTo(1));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void ApplicationActivity_RequiresFocusAndResumeAndHonorsCancellation()
        {
            var root = new GameObject("application activity");
            try
            {
                var activity = root.AddComponent<ApplicationActivity>();
                Invoke(activity, "Awake");
                Invoke(activity, "OnApplicationFocus", false);
                Invoke(activity, "OnApplicationPause", true);
                Invoke(activity, "OnApplicationFocus", true);
                Assert.That(activity.IsActive, Is.False);
                Invoke(activity, "OnApplicationPause", false);
                Assert.That(activity.IsActive, Is.True);
                using var lifetime = new CancellationTokenSource();
                lifetime.Cancel();
                Assert.Throws<OperationCanceledException>(() =>
                    activity.WaitUntilActiveAsync(lifetime.Token).GetAwaiter().GetResult());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void Set(object target, string name, object value) =>
            target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);

        private static void Invoke(object target, string name, params object[] arguments) =>
            target.GetType().GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(target, arguments);

        private sealed class PendingAds : IBetweenRunAds
        {
            public readonly UniTaskCompletionSource Completion = new();

            public UniTask BeforeReplayAsync(CancellationToken cancellationToken) =>
                Completion.Task.AttachExternalCancellation(cancellationToken);
        }

        private sealed class Active : IApplicationActivity
        {
            public bool IsActive => true;
            public UniTask WaitUntilActiveAsync(CancellationToken cancellationToken) => UniTask.CompletedTask;
        }

        private sealed class ScreenConfig : IRunEndScreenConfig
        {
            public string DefeatTitle => "Defeat";
            public string VictoryTitle => "Victory";
            public string ScoreFormat => "{0}";
            public string WavesFormat => "{0}/{1}";
        }

        private sealed class Navigation : IMenuNavigation
        {
            public bool TryStartGame() => false;
            public bool TryOpenMainMenu() => false;
            public void Quit() { }
        }
    }
}
