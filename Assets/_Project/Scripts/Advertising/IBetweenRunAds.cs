using System.Threading;
using Cysharp.Threading.Tasks;

namespace Asteroids.Advertising
{
    public interface IBetweenRunAds
    {
        UniTask BeforeReplayAsync(CancellationToken cancellationToken);
    }
}