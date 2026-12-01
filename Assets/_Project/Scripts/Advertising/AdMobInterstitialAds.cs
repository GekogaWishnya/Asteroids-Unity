#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Threading;
using Asteroids.Common;
using Cysharp.Threading.Tasks;
using GoogleMobileAds.Api;
using UnityEngine;
using Zenject;

namespace Asteroids.Advertising
{
    /// <summary>Owns one Android test interstitial and completes waits on close or failure.</summary>
    public sealed class AdMobInterstitialAds : IInterstitialAds, IInitializable, IDisposable
    {
        private const double MaxAgeSeconds = 55 * 60;
        private readonly IErrorLog _errors;
        private readonly HashSet<string> _reported = new();
        private InterstitialAd _loaded;
        private InterstitialAd _shown;
        private UniTaskCompletionSource _completion;
        private Action _closed;
        private Action<AdError> _failed;
        private double _loadedAt;
        private bool _initializationStarted;
        private bool _ready;
        private bool _loading;
        private bool _disposed;
        private bool _audioWasPaused;

        public AdMobInterstitialAds(IErrorLog errors) =>
            _errors = errors ?? throw new ArgumentNullException(nameof(errors));

        public void Initialize()
        {
            if (_disposed || _initializationStarted) return;
            _initializationStarted = true;
            try
            {
                MobileAds.Initialize(status => UniTask.Post(() =>
                {
                    if (_disposed) return;
                    _ready = status != null;
                    if (_ready)
                    {
                        Preload();
                    }
                    else
                    {
                        Report(
                            "initialization",
                            new InvalidOperationException("AdMob returned no initialization status."));
                    }
                }));
            }
            catch (Exception failure)
            {
                Report("initialization", failure);
            }
        }

        public void Preload()
        {
            if (_disposed || !_ready || _loading || _shown != null) return;
            try
            {
                if (HasReadyAd()) return;
                DestroyLoaded();
                _loading = true;
                InterstitialAd.Load(TestAdMobIds.Interstitial, new AdRequest(),
                    (ad, error) => UniTask.Post(() => OnLoaded(ad, error)));
            }
            catch (Exception failure)
            {
                _loading = false;
                Report("load", failure);
            }
        }

        public async UniTask ShowIfReadyAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (_disposed) return;
            if (_shown != null)
            {
                await _completion.Task.AttachExternalCancellation(cancellationToken);
                return;
            }
            if (!HasReadyAd())
            {
                DestroyLoaded();
                Preload();
                return;
            }

            var ad = _loaded;
            _loaded = null;
            _shown = ad;
            var completion = new UniTaskCompletionSource();
            _completion = completion;
            _closed = () => UniTask.Post(() => FinishShow(ad, null));
            _failed = error => UniTask.Post(() => FinishShow(ad, new InvalidOperationException(error.ToString())));
            ad.OnAdFullScreenContentClosed += _closed;
            ad.OnAdFullScreenContentFailed += _failed;
            _audioWasPaused = AudioListener.pause;
            AudioListener.pause = true;
            try
            {
                ad.Show();
            }
            catch (Exception failure)
            {
                FinishShow(ad, failure);
            }
            await completion.Task.AttachExternalCancellation(cancellationToken);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            DestroyLoaded();
            if (_shown != null)
            {
                var shown = _shown;
                DetachShown();
                shown.Destroy();
                AudioListener.pause = _audioWasPaused;
            }
            _completion?.TrySetCanceled();
            _completion = null;
        }

        private bool HasReadyAd() => _loaded != null
            && Time.realtimeSinceStartupAsDouble - _loadedAt < MaxAgeSeconds
            && _loaded.CanShowAd();

        private void OnLoaded(InterstitialAd ad, LoadAdError error)
        {
            _loading = false;
            if (_disposed)
            {
                ad?.Destroy();
                return;
            }
            if (error != null || ad == null)
            {
                ad?.Destroy();
                Report("load", new InvalidOperationException(error?.ToString() ?? "AdMob returned no interstitial."));
                return;
            }
            _loaded = ad;
            _loadedAt = Time.realtimeSinceStartupAsDouble;
        }

        private void FinishShow(InterstitialAd ad, Exception failure)
        {
            if (_shown != ad) return;
            var completion = _completion;
            _completion = null;
            DetachShown();
            ad.Destroy();
            AudioListener.pause = _audioWasPaused;
            if (failure != null)
            {
                Report("show", failure);
            }
            completion.TrySetResult();
            Preload();
        }

        private void DetachShown()
        {
            _shown.OnAdFullScreenContentClosed -= _closed;
            _shown.OnAdFullScreenContentFailed -= _failed;
            _shown = null;
            _closed = null;
            _failed = null;
        }

        private void DestroyLoaded()
        {
            var ad = _loaded;
            _loaded = null;
            ad?.Destroy();
        }

        private void Report(string category, Exception failure)
        {
            if (!_reported.Add(category)) return;
            try
            {
                _errors.Report(failure, "AdMob " + category + " failed; unavailable ads do not delay Replay.");
            }
            catch
            {
                // Diagnostics must not interrupt gameplay.
            }
        }
    }
}
#endif