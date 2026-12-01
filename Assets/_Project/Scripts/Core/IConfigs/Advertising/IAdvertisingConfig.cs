namespace Asteroids.Core.IConfigs
{
    public interface IAdvertisingConfig
    {
        bool Enabled { get; }
        int RunsBetweenInterstitials { get; }
    }
}