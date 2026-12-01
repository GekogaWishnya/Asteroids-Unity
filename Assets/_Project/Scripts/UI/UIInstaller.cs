using Asteroids.Core;
using Asteroids.Core.IConfigs;
using Zenject;

namespace Asteroids.UI
{
    /// <summary>
    /// Requires <see cref="IPlayerHealth"/>, <see cref="IScore"/>, <see cref="IShipTelemetry"/>,
    /// <see cref="IGameSession"/>, <see cref="IRunEndScreenConfig"/> and advertising services to be bound.
    /// <see cref="ILaserStatus"/> is optional.
    /// View models are created when the first view asks for them and are disposed together with the container.
    /// <see cref="ShipTelemetryViewModel"/> is created at startup.
    /// </summary>
    public sealed class UIInstaller : Installer<UIInstaller>
    {
        public override void InstallBindings()
        {
            Container.Bind<IMenuNavigation>().To<UnityMenuNavigation>().AsSingle();
            Container.BindInterfacesAndSelfTo<RunEndViewModel>().AsSingle();
            Container.BindInterfacesAndSelfTo<MobileControlsViewModel>().AsSingle();

            Container.BindInterfacesAndSelfTo<HealthViewModel>().AsSingle();
            Container.BindInterfacesAndSelfTo<ScoreViewModel>().AsSingle();

            Container.BindInterfacesAndSelfTo<ShipTelemetryViewModel>().AsSingle();
            Container.Bind<ViewModelRefresher>().AsSingle();

            // Only exists when the loadout carries a laser.
            Container.BindInterfacesAndSelfTo<LaserViewModel>().AsSingle()
                .When(context => context.Container.HasBinding<ILaserStatus>());
        }
    }
}