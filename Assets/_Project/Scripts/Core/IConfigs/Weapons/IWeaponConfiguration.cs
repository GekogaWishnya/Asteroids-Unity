namespace Asteroids.Core.IConfigs
{
    public interface IWeaponConfiguration
    {
        IProjectileWeaponConfig ProjectileFor(string id);
        ILaserWeaponConfig LaserFor(string id);
    }
}