using System;
using System.Collections.Generic;
using Asteroids.Common;
using Asteroids.Core;
using NUnit.Framework;

namespace Asteroids.Analytics.Tests
{
    public sealed class RunAnalyticsTrackerTests
    {
        [Test]
        public void InitializeTwice_ReportsOneInitialStart()
        {
            var sink = new RecordingSink();
            using var tracker = Tracker(new Session(), sink);
            tracker.Initialize();
            tracker.Initialize();
            Assert.That(sink.Starts, Is.EqualTo(new[] { false }));
            Assert.That(sink.Level, Is.EqualTo("Level1"));
            Assert.That(sink.World, Is.EqualTo("space"));
        }

        [Test]
        public void EndingAndReplay_FreezeResultsAndExcludePauseAndEndDelay()
        {
            var session = new Session();
            var sink = new RecordingSink();
            using var tracker = Tracker(session, sink);
            tracker.Initialize();
            tracker.Tick(0.02f);
            tracker.Tick(0.02f);
            tracker.Tick(0.02f);
            session.IsPaused = true;
            tracker.Tick(1f);
            var result = new RunResult(RunOutcome.Victory, 125, 2, 3);
            session.Value.Value = RunState.Ending(result);
            tracker.Tick(1f);
            session.Value.Value = RunState.Ended(result);
            Assert.That(sink.Results, Is.EqualTo(new[] { result }));
            Assert.That(sink.Durations[0], Is.EqualTo(0.06).Within(0.00001));
            session.Value.Value = RunState.Playing;
            session.IsPaused = false;
            tracker.Tick(0.02f);
            session.Finish(RunOutcome.Defeat);
            Assert.That(sink.Starts, Is.EqualTo(new[] { false, true }));
            Assert.That(sink.Durations[1], Is.EqualTo(0.02).Within(0.00001));
        }

        [Test]
        public void TerminalSnapshotAndDisposal_DoNotInventEvents()
        {
            var session = new Session();
            session.Finish(RunOutcome.Defeat);
            var sink = new RecordingSink();
            var tracker = Tracker(session, sink);
            tracker.Initialize();
            Assert.That(sink.Results, Is.Empty);
            session.Restart();
            tracker.Dispose();
            session.Finish(RunOutcome.Defeat);
            tracker.Initialize();
            Assert.That(sink.Starts.Count, Is.EqualTo(1));
            Assert.That(sink.Results, Is.Empty);
        }

        [Test]
        public void SinkAndErrorLogFailures_DoNotEscapeGameplay()
        {
            var session = new Session();
            var errors = new Errors { Throws = true };
            using var tracker = new RunAnalyticsTracker(session, new ThrowingSink(), errors, "level", "world");
            Assert.DoesNotThrow(tracker.Initialize);
            Assert.DoesNotThrow(() => session.Finish(RunOutcome.Defeat));
            Assert.That(errors.Count, Is.EqualTo(1));
        }

        [Test]
        public void Registration_IsInputAndOwnedOnce()
        {
            var loop = new Loop();
            using var tracker = Tracker(new Session(), new RecordingSink());
            var registration = new RunAnalyticsRegistration(loop, tracker);
            registration.Initialize();
            registration.Initialize();
            Assert.That(loop.Count, Is.EqualTo(1));
            Assert.That(loop.Phase, Is.EqualTo(SimulationPhase.Input));
            registration.Dispose();
            registration.Dispose();
            registration.Initialize();
            Assert.That(loop.Disposals, Is.EqualTo(1));
            Assert.That(loop.Count, Is.EqualTo(1));
        }

        [Test]
        public void Constructor_RejectsMissingDependenciesAndIdentity()
        {
            Assert.Throws<ArgumentNullException>(() => new RunAnalyticsTracker(
                null,
                new RecordingSink(),
                new Errors(),
                "l",
                "w"));
            Assert.Throws<ArgumentNullException>(() => new RunAnalyticsTracker(
                new Session(),
                null,
                new Errors(),
                "l",
                "w"));
            Assert.Throws<ArgumentNullException>(() => new RunAnalyticsTracker(
                new Session(),
                new RecordingSink(),
                null,
                "l",
                "w"));
            Assert.Throws<ArgumentException>(() => Tracker(new Session(), new RecordingSink(), " "));
        }

        private static RunAnalyticsTracker Tracker(Session session, RecordingSink sink, string level = "Level1") =>
            new(session, sink, new Errors(), level, "space");

        internal sealed class Session : IGameSession
        {
            public readonly ObservableValue<RunState> Value = new(RunState.Playing);
            public bool IsPaused { get; set; }
            public IObservableValue<RunState> State => Value;
            public void Pause() => IsPaused = true;
            public void Resume() => IsPaused = false;
            public void Finish(RunOutcome outcome) => Value.Value = RunState.Ended(new RunResult(outcome, 1, 0, 1));
            public void Restart() => Value.Value = RunState.Playing;
        }

        internal sealed class Errors : IErrorLog
        {
            public int Count;
            public bool Throws;

            public void Report(Exception failure, string context)
            {
                Count++;
                if (Throws)
                    throw failure;
            }
        }

        internal sealed class RecordingSink : IRunAnalyticsSink
        {
            public readonly List<bool> Starts = new();
            public readonly List<RunResult> Results = new();
            public readonly List<double> Durations = new();
            public string Level;
            public string World;

            public void Started(string levelName, string worldId, bool isReplay)
            {
                Level = levelName;
                World = worldId;
                Starts.Add(isReplay);
            }

            public void Ended(string levelName, string worldId, RunResult result, double durationSeconds)
            {
                Results.Add(result);
                Durations.Add(durationSeconds);
            }
        }

        private sealed class ThrowingSink : IRunAnalyticsSink
        {
            public void Started(string levelName, string worldId, bool isReplay) => throw new Exception("send failed");
            public void Ended(string levelName, string worldId, RunResult result, double durationSeconds) =>
                throw new Exception("send failed");
        }

        private sealed class Loop : ISimulationLoop
        {
            public int Count;
            public int Disposals;
            public SimulationPhase Phase;

            public IDisposable Register(SimulationPhase phase, ISimulationStep step)
            {
                Count++;
                Phase = phase;
                return new Handle(this);
            }

            private sealed class Handle : IDisposable
            {
                private readonly Loop _owner;
                public Handle(Loop owner) => _owner = owner;
                public void Dispose() => _owner.Disposals++;
            }
        }
    }
}
