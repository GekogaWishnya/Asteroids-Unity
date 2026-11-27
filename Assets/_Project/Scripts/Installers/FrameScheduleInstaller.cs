using Asteroids.Common;
using Asteroids.Controls;
using Asteroids.Core;
using Asteroids.Physics;
using Asteroids.Simulation;
using Asteroids.Ticking;
using Asteroids.UI;
using Cysharp.Threading.Tasks;
using Zenject;

namespace Asteroids.Installers
{
    /// <summary>
    /// Binds all <see cref="IFrameTick"/> to their player loop timings.
    /// Binding order decides the update order inside one timing.
    /// Requires every scheduled type, bound to itself, and <see cref="Asteroids.Common.IErrorLog"/>.
    /// </summary>
    public sealed class FrameScheduleInstaller : Installer<FrameScheduleInstaller>
    {
        private readonly ControlMode _controlMode;

        public FrameScheduleInstaller(ControlMode controlMode) => _controlMode = controlMode;

        public override void InstallBindings()
        {
            Container.Bind<IFrameSource>().To<PlayerLoopFrameSource>().AsSingle();
            Container.BindFrameTick<SchemeGatedShipInput>(PlayerLoopTiming.PreUpdate);

            // Touch presses and releases are dispatched by uGUI during MonoBehaviour.Update.
            var simulationTiming = _controlMode == ControlMode.Touch
                ? PlayerLoopTiming.LastUpdate
                : PlayerLoopTiming.Update;
            Container.BindFrameTick<SimulationLoop>(simulationTiming);

            Container.BindFrameTick<PoseViewSync>(PlayerLoopTiming.PreLateUpdate);
            Container.BindFrameTick<ViewModelRefresher>(PlayerLoopTiming.PreLateUpdate);
        }
    }
}