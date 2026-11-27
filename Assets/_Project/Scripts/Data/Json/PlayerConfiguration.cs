using Asteroids.Core.IConfigs;
using Newtonsoft.Json;

namespace Asteroids.Data.Json
{
    [JsonObject(MemberSerialization.OptIn)]
    public sealed class PlayerConfiguration : IShipHealthConfig, IShipRamConfig, IInvulnerabilityConfig,
        IWaveProtectionConfig, IControlLossConfig, IShipMovementConfig, IWeaponConfiguration
    {
        [JsonProperty(Required = Required.Always)]
        public int MaxHealth { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public int RamDamage { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float InvulnerabilitySeconds { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float ControlLossSeconds { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float WaveStartProtectionSeconds { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float StickDeadZone { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float Thrust { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float MaxSpeed { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float TurnSpeed { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float MinKnockbackSpeed { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float LinearDamping { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public ProjectileConfiguration Projectile { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public LaserConfiguration Laser { get; private set; }

        public CollisionLayer KeptLayers => CollisionLayer.None;

        /// <exception cref="System.InvalidOperationException">
        /// The definition has no matching configuration entry.
        /// </exception>
        public IProjectileWeaponConfig ProjectileFor(string id) => id == Projectile.Id
            ? Projectile
            : throw new System.InvalidOperationException(
                $"player.json: Projectile.Id '{Projectile.Id}' does not match weapon '{id}'.");

        /// <exception cref="System.InvalidOperationException">
        /// The definition has no matching configuration entry.
        /// </exception>
        public ILaserWeaponConfig LaserFor(string id) => id == Laser.Id
            ? Laser
            : throw new System.InvalidOperationException(
                $"player.json: Laser.Id '{Laser.Id}' does not match weapon '{id}'.");
    }
}
