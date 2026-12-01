using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Asteroids.Advertising
{
    public sealed class SimulatedInterstitialAds : IInterstitialAds
    {
        public void Preload() { }

        public UniTask ShowIfReadyAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Debug.Log("Simulated between-run interstitial opportunity.");
            return UniTask.CompletedTask;
        }
    }
}