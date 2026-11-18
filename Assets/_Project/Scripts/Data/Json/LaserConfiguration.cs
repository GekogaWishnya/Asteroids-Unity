using Asteroids.Core.IConfigs;
using Newtonsoft.Json;

namespace Asteroids.Data.Json
{
    [JsonObject(MemberSerialization.OptIn)]
    public sealed class LaserConfiguration : ILaserWeaponConfig
    {
        [JsonProperty(Required = Required.Always)]
        public string Id { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float MaxEnergy { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float DrainPerSecond { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float RefillPerSecond { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float RefillDelay { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float MinEnergyToFire { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public int HitDamage { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float HitInterval { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float MuzzleOffset { get; private set; }
    }
}