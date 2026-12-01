using System;

namespace Asteroids.UI
{
    public sealed class MainMenuViewModel
    {
        private readonly IMenuNavigation _navigation;
        private bool _leaving;

        public MainMenuViewModel(IMenuNavigation navigation)
        {
            _navigation = navigation ?? throw new ArgumentNullException(nameof(navigation));
        }

        /// <summary>Starts the default level.</summary>
        public void Play()
        {
            if (!_leaving)
            {
                _leaving = _navigation.TryStartGame();
            }
        }

        /// <summary>Requests the app to quit.</summary>
        public void Quit()
        {
            if (!_leaving)
            {
                _navigation.Quit();
            }
        }
    }
}