using NUnit.Framework;
using Radial.Core;

namespace Radial.Tests
{
    public sealed class GameSessionTests
    {
        [Test]
        public void Lose_FiresOnce_AndBlocksWin()
        {
            GameSession session = new();
            int lost = 0, won = 0;
            session.Lost += () => lost++;
            session.Won += () => won++;

            session.Lose();
            session.Lose();
            session.Win();

            Assert.That(session.State, Is.EqualTo(GameState.Lost));
            Assert.That(lost, Is.EqualTo(1));
            Assert.That(won, Is.EqualTo(0));
        }

        [Test]
        public void Restart_ReturnsToPlaying_AndAllowsLosingAgain()
        {
            GameSession session = new();
            int lost = 0, restarted = 0;
            session.Lost += () => lost++;
            session.Restarted += () => restarted++;

            session.Win();
            session.Restart();
            session.Lose();

            Assert.That(restarted, Is.EqualTo(1));
            Assert.That(lost, Is.EqualTo(1));
            Assert.That(session.State, Is.EqualTo(GameState.Lost));
        }
    }
}
