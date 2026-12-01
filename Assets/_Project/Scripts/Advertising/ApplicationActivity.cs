using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Asteroids.Advertising
{
    /// <summary>Combines application focus and pause notifications for pending Replay.</summary>
    public sealed class ApplicationActivity : MonoBehaviour, IApplicationActivity
    {
        private bool _focused;
        private bool _paused;
        public bool IsActive => _focused && !_paused;

        private void Awake()
        {
#if UNITY_EDITOR
            _focused = true;
#else
            _focused = Application.isFocused;
#endif
        }

        private void OnApplicationFocus(bool focused) => _focused = focused;
        private void OnApplicationPause(bool paused) => _paused = paused;

        public UniTask WaitUntilActiveAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return IsActive ? UniTask.CompletedTask :
                UniTask.WaitUntil(() => IsActive, cancellationToken: cancellationToken);
        }
    }
}