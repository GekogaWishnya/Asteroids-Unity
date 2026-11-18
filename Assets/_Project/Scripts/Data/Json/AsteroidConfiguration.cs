using Asteroids.Core.IConfigs;
using Newtonsoft.Json;

namespace Asteroids.Data.Json
{
    [JsonObject(MemberSerialization.OptIn)]
    public sealed class AsteroidConfiguration : IAsteroidTypeConfig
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
        public float MinSpeed { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float MaxSpeed { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float MinSpinSpeed { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float MaxSpinSpeed { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public int ChildCount { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public int PoolPrewarm { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public int PoolMaxIdle { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public string ChildId { get; private set; }

        public EnemyTypeId Type => new EnemyTypeId(Id);
        public EnemyTypeId ChildType => string.IsNullOrEmpty(ChildId) ? default : new EnemyTypeId(ChildId);
    }
}