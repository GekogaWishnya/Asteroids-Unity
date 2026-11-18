namespace Asteroids.Data.Json
{
    public sealed class JsonGameConfiguration
    {
        internal JsonGameConfiguration(
            PlayerConfiguration player, EnemyConfiguration enemies, WorldConfiguration world)
        {
            Player = player;
            Enemies = enemies;
            World = world;
        }

        public PlayerConfiguration Player { get; }
        public EnemyConfiguration Enemies { get; }
        public WorldConfiguration World { get; }
    }
}