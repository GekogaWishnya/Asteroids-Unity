using Asteroids.Analytics;
using Asteroids.Advertising;
using Asteroids.Common;
using Asteroids.Core.IConfigs;
using Asteroids.Data.Json;
using Asteroids.Simulation;
using Zenject;

namespace Asteroids.Installers
{
    public class ProjectInstaller : MonoInstaller
    {
        public override void InstallBindings()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            UnityEngine.Application.targetFrameRate = 60;
#endif

            SignalBusInstaller.Install(Container);

            var advertising = AdvertisingConfigurationLoader.LoadResources();
            var errors = new UnityErrorLog();
            Container.Bind<IAdvertisingConfig>().FromInstance(advertising);
            Container.Bind<CompletedRunAdCounter>().AsSingle();
            Container.Bind<IErrorLog>().FromInstance(errors);
            Container.Bind<ApplicationActivity>().FromNewComponentOnNewGameObject()
                .WithGameObjectName("ApplicationActivity").UnderTransform(transform).AsSingle();
            Container.Bind<IApplicationActivity>().To<ApplicationActivity>().FromResolve();

#if UNITY_ANDROID && !UNITY_EDITOR
            if (advertising.Enabled)
            {
                Container.BindInterfacesAndSelfTo<AdMobInterstitialAds>().AsSingle();
            }
            else
            {
                Container.Bind<IInterstitialAds>().To<SimulatedInterstitialAds>().AsSingle();
            }
            
            Container.Bind<IAnalyticsBackend>().To<FirebaseAnalyticsBackend>().AsSingle();
#else
            Container.Bind<IInterstitialAds>().To<SimulatedInterstitialAds>().AsSingle();
            Container.Bind<IAnalyticsBackend>().To<LoggingAnalyticsBackend>().AsSingle();
#endif

            Container.Bind<BufferedRunAnalytics>().AsSingle().WithArguments(new UnityErrorLog());
            Container.Bind<IRunAnalyticsSink>().To<BufferedRunAnalytics>().FromResolve();
            Container.Bind<IInitializable>().To<BufferedRunAnalytics>().FromResolve();
            Container.Bind<System.IDisposable>().To<BufferedRunAnalytics>().FromResolve();
        }
    }
}