namespace Asteroids.UI
{
    public interface IMenuNavigation
    {
        /// <summary>Returns whether the transition was successful.</summary>
        bool TryStartGame();

        /// <summary>Returns whether the transition was successful.</summary>
        bool TryOpenMainMenu();

        void Quit();
    }
}