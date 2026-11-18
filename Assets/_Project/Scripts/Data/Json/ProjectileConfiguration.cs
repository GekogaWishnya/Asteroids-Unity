using Asteroids.Core.IConfigs;
using Newtonsoft.Json;

namespace Asteroids.Data.Json
{
    [JsonObject(MemberSerialization.OptIn)]
    public sealed class ProjectileConfiguration : IProjectileWeaponConfig
    {
        [JsonProperty(Required = Required.Always)]
        public string Id { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float FireInterval { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float MuzzleOffset { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float ProjectileSpeed { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float ProjectileLifetime { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public int ProjectileDamage { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public int PoolPrewarm { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public int PoolMaxIdle { get; private set; }
    }
}