using Asteroids.Core.IConfigs;
using Newtonsoft.Json;

namespace Asteroids.Data.Json
{
    [JsonObject(MemberSerialization.OptIn)]
    public sealed class UfoConfiguration : IUfoTypeConfig
    {
        [JsonProperty(Required = Required.Always)]
        public string Id { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public int MaxHealth { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public int ContactDamage { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public int ScorePoints { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float LaunchSpeed { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float Thrust { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float TurnSpeed { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float MaxSpeed { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float LinearDamping { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float MinKnockbackSpeed { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float StunSeconds { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public int PoolPrewarm { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public int PoolMaxIdle { get; private set; }

        public EnemyTypeId Type => new EnemyTypeId(Id);
    }
}