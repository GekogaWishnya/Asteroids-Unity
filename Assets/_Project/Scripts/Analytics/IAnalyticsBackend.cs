using System.Threading;
using Cysharp.Threading.Tasks;

namespace Asteroids.Analytics
{
    public interface IAnalyticsBackend : IRunAnalyticsSink
    {
        UniTask InitializeAsync(CancellationToken cancellationToken);
    }
}