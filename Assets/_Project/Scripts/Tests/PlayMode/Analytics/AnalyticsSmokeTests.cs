using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Asteroids.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Zenject;

namespace Asteroids.Analytics.PlayModeTests
{
    public sealed class AnalyticsSmokeTests
    {
        [UnityTest]
        public IEnumerator MenuGameplayReplayAndSceneReentry_ReportRunsWithoutRetainingOldTrackers()
        {
            var events = new List<string>();
            void Record(string message, string trace, LogType type)
            {
                if (message.StartsWith("level_start ") || message.StartsWith("level_end "))
                {
                    events.Add(message);
                }
            }
            Application.logMessageReceived += Record;
            try
            {
                yield return SceneManager.LoadSceneAsync("MainMenuScene");
                yield return null;
                Assert.That(events, Is.Empty);
                yield return SceneManager.LoadSceneAsync("GameplayScene");
                yield return null;
                var context = Object.FindObjectOfType<SceneContext>();
                var session = context.Container.Resolve<IGameSession>();
                Assert.That(events.Count, Is.EqualTo(1));
                Assert.That(events[0], Does.Contain("start_source=initial"));
                session.Pause();
                yield return null;
                session.Resume();
                session.Finish(RunOutcome.Defeat);
                Assert.That(events.Count, Is.EqualTo(2));
                Assert.That(events[1], Does.Contain("outcome=defeat"));
                session.Restart();
                Assert.That(events.Count, Is.EqualTo(3));
                Assert.That(events[2], Does.Contain("start_source=replay"));
                yield return SceneManager.LoadSceneAsync("MainMenuScene");
                yield return null;
                Assert.That(events.Count, Is.EqualTo(3));
                yield return SceneManager.LoadSceneAsync("GameplayScene");
                yield return null;
                Assert.That(events.Count, Is.EqualTo(4));
                Assert.That(events.Last(), Does.Contain("start_source=initial"));
                var current = Object.FindObjectOfType<SceneContext>().Container.Resolve<IGameSession>();
                current.Finish(RunOutcome.Victory);
                Assert.That(events.Count, Is.EqualTo(5));
                Assert.That(events.Last(), Does.Contain("outcome=victory"));
            }
            finally
            {
                Application.logMessageReceived -= Record;
            }
        }
    }
}
