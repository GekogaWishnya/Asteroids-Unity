using Asteroids.Analytics;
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

#if UNITY_ANDROID && !UNITY_EDITOR
            Container.Bind<IAnalyticsBackend>().To<FirebaseAnalyticsBackend>().AsSingle();
#else
            Container.Bind<IAnalyticsBackend>().To<LoggingAnalyticsBackend>().AsSingle();
#endif

            Container.Bind<BufferedRunAnalytics>().AsSingle().WithArguments(new UnityErrorLog());
            Container.Bind<IRunAnalyticsSink>().To<BufferedRunAnalytics>().FromResolve();
            Container.Bind<IInitializable>().To<BufferedRunAnalytics>().FromResolve();
            Container.Bind<System.IDisposable>().To<BufferedRunAnalytics>().FromResolve();
        }
    }
}