using System;

namespace Radial.Core
{
    public enum GameState
    {
        Playing,
        Lost,
        Won,
    }

    // Attempt state. Restart resets systems in place: no scene reload, so retry is instant.
    public sealed class GameSession
    {
        public GameState State { get; private set; }

        public event Action Lost;
        public event Action Won;
        public event Action Restarted;

        public void Lose()
        {
            if (State != GameState.Playing)
                return;
            State = GameState.Lost;
            Lost?.Invoke();
        }

        public void Win()
        {
            if (State != GameState.Playing)
                return;
            State = GameState.Won;
            Won?.Invoke();
        }

        public void Restart()
        {
            State = GameState.Playing;
            Restarted?.Invoke();
        }
    }
}
