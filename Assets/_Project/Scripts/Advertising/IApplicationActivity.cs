using System.Threading;
using Cysharp.Threading.Tasks;

namespace Asteroids.Advertising
{
    /// <summary>Waits until the application is both focused and unpaused.</summary>
    public interface IApplicationActivity
    {
        bool IsActive { get; }
        UniTask WaitUntilActiveAsync(CancellationToken cancellationToken);
    }
}