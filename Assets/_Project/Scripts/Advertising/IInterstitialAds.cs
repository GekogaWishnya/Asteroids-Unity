using System.Threading;
using Cysharp.Threading.Tasks;

namespace Asteroids.Advertising
{
    public interface IInterstitialAds
    {
        void Preload();
        UniTask ShowIfReadyAsync(CancellationToken cancellationToken);
    }
}