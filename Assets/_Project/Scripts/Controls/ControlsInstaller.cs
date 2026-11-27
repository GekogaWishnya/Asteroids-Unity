using System;
using Asteroids.Core;
using Zenject;

namespace Asteroids.Controls
{
    /// <summary>
    /// Binds the player's input: <see cref="IInputSchemes"/>, <see cref="IMovementInput"/> and
    /// <see cref="IWeaponTriggers"/>, which read as idle unless <see cref="InputScheme.Gameplay"/> is active.
    /// </summary>
    public sealed class ControlsInstaller : Installer<ControlMode, float, ControlsInstaller>
    {
        private readonly ControlMode _mode;
        private readonly float _stickDeadZone;

        /// <exception cref="ArgumentOutOfRangeException"><paramref name="mode"/> is not defined.</exception>
        public ControlsInstaller(ControlMode mode, float stickDeadZone)
        {
            if (!Enum.IsDefined(typeof(ControlMode), mode))
                throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unknown control mode.");

            _mode = mode;
            _stickDeadZone = stickDeadZone;
        }

        public override void InstallBindings()
        {
            Container.BindInterfacesTo<InputSchemes>().AsSingle();
            Container.Bind<ControlMode>().FromInstance(_mode);

            if (_mode == ControlMode.Touch)
            {
                Container.Bind<TouchShipInput>().AsSingle().WithArguments(_stickDeadZone);
                Container.Bind<IShipInputSource>().To<TouchShipInput>().FromResolve();
                Container.Bind<ITouchShipInput>().To<TouchShipInput>().FromResolve();
                Container.Bind<IRestartable>().To<TouchShipInput>().FromResolve();
            }
            else
            {
                Container.Bind<IAxisReader>().To<UnityAxisReader>().AsSingle();
                Container.Bind<ShipInput>().AsSingle();
                Container.Bind<IShipInputSource>().To<ShipInput>().FromResolve();
                Container.Bind<IInitializable>().To<ShipInput>().FromResolve();
            }

            Container.BindInterfacesAndSelfTo<SchemeGatedShipInput>().AsSingle();
        }
    }
}