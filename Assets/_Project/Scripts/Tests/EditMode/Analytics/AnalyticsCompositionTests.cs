using System;
using Asteroids.Core;
using Asteroids.Installers;
using Asteroids.Simulation;
using NUnit.Framework;
using UnityEngine;
using Zenject;

namespace Asteroids.Analytics.Tests
{
    public sealed class AnalyticsCompositionTests
    {
        [Test, Category("Unity")]
        public void ProjectInstaller_UsesOneLoggingSinkAcrossChildScenes()
        {
            var root = new GameObject("analytics composition test");
            try
            {
                var project = new DiContainer();
                var installer = root.AddComponent<ProjectInstaller>();
                project.Inject(installer);
                installer.InstallBindings();
                var sink = project.Resolve<IRunAnalyticsSink>();
                Assert.That(sink, Is.SameAs(project.Resolve<BufferedRunAnalytics>()));
                Assert.That(project.Resolve<IAnalyticsBackend>(), Is.TypeOf<LoggingAnalyticsBackend>());
                Assert.That(project.ResolveAll<IInitializable>(), Does.Contain(sink));
                Assert.That(project.ResolveAll<IDisposable>(), Does.Contain(sink));
                Assert.That(new DiContainer(project).Resolve<IRunAnalyticsSink>(), Is.SameAs(sink));
                Assert.That(new DiContainer(project).Resolve<IRunAnalyticsSink>(), Is.SameAs(sink));
                ((IDisposable)sink).Dispose();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void SceneReentry_DoesNotRetainOldCallbacksAndCountsTerminalTick()
        {
            var backend = new BufferedRunAnalyticsTests.Backend();
            using var sink = new BufferedRunAnalytics(backend, new RunAnalyticsTrackerTests.Errors());
            sink.Initialize();
            backend.Ready.TrySetResult();
            var old = new RunAnalyticsTrackerTests.Session();
            using (var tracker = new RunAnalyticsTracker(
                old,
                sink,
                new RunAnalyticsTrackerTests.Errors(),
                "old",
                "world"))
            {
                tracker.Initialize();
            }
            old.Finish(RunOutcome.Defeat);
            old.Restart();
            var current = new RunAnalyticsTrackerTests.Session();
            var loop = new SimulationLoop(new Time(), new RunAnalyticsTrackerTests.Errors());
            using var next = new RunAnalyticsTracker(
                current,
                sink,
                new RunAnalyticsTrackerTests.Errors(),
                "next",
                "world");
            using var registration = new RunAnalyticsRegistration(loop, next);
            next.Initialize();
            registration.Initialize();
            using var terminal = loop.Register(SimulationPhase.Collision, new Finish(current));
            loop.Tick();
            Assert.That(backend.Events.Count, Is.EqualTo(3));
            Assert.That(backend.Events[0], Is.EqualTo("old/world/False"));
            Assert.That(backend.Events[1], Is.EqualTo("next/world/False"));
            Assert.That(backend.Events[2], Does.StartWith("Defeat/1/0/"));
            Assert.That(backend.LastDuration, Is.EqualTo(0.02).Within(0.00001));
        }

        private sealed class Time : ISimulationTime
        {
            public float DeltaTime => 0.02f;
        }

        private sealed class Finish : ISimulationStep
        {
            private readonly IGameSession _session;

            public Finish(IGameSession session) => _session = session;

            public void Tick(float deltaTime) => _session.Finish(RunOutcome.Defeat);
        }
    }
}
