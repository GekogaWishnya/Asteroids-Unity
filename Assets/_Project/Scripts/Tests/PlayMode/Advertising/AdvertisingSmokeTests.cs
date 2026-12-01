using System.Collections;
using System.Collections.Generic;
using Asteroids.Core;
using Asteroids.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Zenject;

namespace Asteroids.Advertising.PlayModeTests
{
    public sealed class AdvertisingSmokeTests
    {
        [UnityTest]
        public IEnumerator Replay_ShowsEverySecondOpportunityAcrossMenuAndKeepsAnalyticsOrdered()
        {
            var events = new List<string>();
            void Record(string message, string trace, LogType type)
            {
                if (message.StartsWith("level_start "))
                {
                    events.Add("start");
                }
                if (message.StartsWith("level_end "))
                {
                    events.Add("end");
                }
                if (message == "Simulated between-run interstitial opportunity.")
                {
                    events.Add("ad");
                }
            }

            var previousProject = UnityEngine.Object.FindObjectOfType<ProjectContext>();
            if (previousProject != null)
            {
                UnityEngine.Object.Destroy(previousProject.gameObject);
                yield return null;
            }

            Application.logMessageReceived += Record;
            try
            {
                yield return SceneManager.LoadSceneAsync("MainMenuScene");
                yield return SceneManager.LoadSceneAsync("GameplayScene");
                yield return null;
                var context = UnityEngine.Object.FindObjectOfType<SceneContext>();
                var adapter = context.Container.Resolve<IInterstitialAds>();
                Assert.That(adapter, Is.TypeOf<SimulatedInterstitialAds>());

                for (var completed = 1; completed <= 4; completed++)
                {
                    var session = context.Container.Resolve<IGameSession>();
                    if (completed == 1)
                    {
                        session.Pause();
                        yield return null;
                        session.Resume();
                    }
                    session.Finish(completed % 2 == 0 ? RunOutcome.Victory : RunOutcome.Defeat);
                    var deadline = Time.realtimeSinceStartup + 10;
                    while (session.State.Value.Phase != RunPhase.Ended && Time.realtimeSinceStartup < deadline)
                    {
                        yield return null;
                    }
                    Assert.That(session.State.Value.Phase, Is.EqualTo(RunPhase.Ended));

                    if (completed == 3)
                    {
                        yield return SceneManager.LoadSceneAsync("MainMenuScene");
                        yield return SceneManager.LoadSceneAsync("GameplayScene");
                        yield return null;
                        context = UnityEngine.Object.FindObjectOfType<SceneContext>();
                        Assert.That(context.Container.Resolve<IInterstitialAds>(), Is.SameAs(adapter));
                        continue;
                    }

                    var activity = context.Container.Resolve<IApplicationActivity>();
                    ((ApplicationActivity)activity).SendMessage("OnApplicationFocus", true);
                    var results = context.Container.Resolve<RunEndViewModel>();
                    results.Replay();
                    results.Replay();
                    yield return null;
                    Assert.That(results.IsBusy.Value, Is.False);
                    Assert.That(session.State.Value.Phase, Is.EqualTo(RunPhase.Playing));
                    Assert.That(events.FindAll(value => value == "ad").Count, Is.EqualTo(completed / 2));
                }

                Assert.That(events, Is.EqualTo(new[]
                {
                    "start", "end", "start", "end", "ad", "start",
                    "end", "start", "end", "ad", "start"
                }));
                yield return SceneManager.LoadSceneAsync("MainMenuScene");
            }
            finally
            {
                Application.logMessageReceived -= Record;
            }
        }
    }
}