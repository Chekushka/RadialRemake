using NUnit.Framework;
using Radial.Balloon;
using Radial.Debris;
using Radial.Feel;
using UnityEngine;

namespace Radial.Tests
{
    public sealed class FeelTests
    {
        private const float Dt = 1f / 60f;

        private FeedbackSettings _settings;

        [SetUp]
        public void SetUp() => _settings = ScriptableObject.CreateInstance<FeedbackSettings>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_settings);

        [Test]
        public void HitStop_Overlapping_LongestWins_ThenTimeScaleReturnsToOne()
        {
            var feel = new GameFeel(_settings);
            feel.HitStop(0.1f);
            Tick(feel, 0.03f);
            feel.HitStop(0.05f); // shorter stop 30 ms later must not cut the first one short...
            Tick(feel, 0.06f);
            Assert.That(feel.TimeScale, Is.EqualTo(_settings.StopTimeScale), "first stop still running");
            Tick(feel, 0.02f);
            Assert.That(feel.TimeScale, Is.EqualTo(1f)); // ...nor extend it
        }

        [Test]
        public void Trauma_DecaysToZero_AndShakeReturnsToRest()
        {
            var feel = new GameFeel(_settings);
            feel.AddTrauma(1f);
            Tick(feel, 1f / _settings.TraumaDecay + Dt);
            Assert.That(feel.Trauma, Is.EqualTo(0f));
            Assert.That(feel.ShakeOffset, Is.EqualTo(Vector2.zero));
            Assert.That(feel.ShakeRoll, Is.EqualTo(0f));
        }

        [Test]
        public void Consume_TraumaNeverExceedsCap_BurstTriggersOneStopPerCooldown()
        {
            var feel = new GameFeel(_settings);
            feel.OnConsumed(_settings.BurstThreshold);
            Assert.That(feel.Trauma, Is.LessThanOrEqualTo(_settings.ConsumeTraumaCap));
            Assert.That(feel.TimeScale, Is.LessThan(1f), "burst should hit-stop");

            Tick(feel, _settings.BurstStop + Dt);
            feel.OnConsumed(_settings.BurstThreshold);
            Assert.That(feel.TimeScale, Is.EqualTo(1f), "second burst inside cooldown");
        }

        [Test]
        public void Score_ComboMultipliesPoints_ResetsAfterGap()
        {
            var score = new ScoreCounter(_settings);
            Assert.That(score.Add(_settings.FragmentsPerStep - 1), Is.EqualTo(_settings.FragmentsPerStep - 1));
            Assert.That(score.Add(1), Is.EqualTo(2), "step reached: x2");
            Assert.That(score.Multiplier, Is.EqualTo(2));

            score.Tick(_settings.ComboGap + Dt);
            Assert.That(score.Multiplier, Is.EqualTo(1));
            Assert.That(score.Add(1), Is.EqualTo(1));
            Assert.That(score.Score, Is.EqualTo(_settings.FragmentsPerStep + 2));
        }

        [Test]
        public void Score_CarriesAcrossLevels_RewindDropsOnlyCurrentLevel()
        {
            var score = new ScoreCounter(_settings);
            score.Add(5);
            score.StartLevel(); // level 2
            score.Add(3);
            Assert.That(score.Score, Is.EqualTo(8));
            Assert.That(score.LevelScore, Is.EqualTo(3));

            score.RewindLevel();
            Assert.That(score.Score, Is.EqualTo(5));
            Assert.That(score.LevelScore, Is.EqualTo(0));

            score.Reset();
            Assert.That(score.Score, Is.EqualTo(0));
        }

        [Test]
        public void Score_MultiplierCapped()
        {
            var score = new ScoreCounter(_settings);
            score.Add(_settings.FragmentsPerStep * (_settings.MaxMultiplier + 5));
            Assert.That(score.Multiplier, Is.EqualTo(_settings.MaxMultiplier));
        }

        [Test]
        public void WindOffset_StaysWithinAmplitude()
        {
            var frequencies = new Vector2(0.45f, 1.1f);
            for (float t = 0f; t < 60f; t += 0.05f)
                Assert.That(Mathf.Abs(BalloonController.WindOffset(t, 0.35f, frequencies)), Is.LessThanOrEqualTo(0.35f + 1e-5f));
        }

        [Test]
        public void DetachScale_PopsThenRestsAtOne()
        {
            Assert.That(DebrisSystem.DetachScale(0f, 0.3f, 0.2f), Is.EqualTo(1f).Within(1e-5f));
            Assert.That(DebrisSystem.DetachScale(0.1f, 0.3f, 0.2f), Is.EqualTo(1.3f).Within(1e-5f));
            Assert.That(DebrisSystem.DetachScale(0.5f, 0.3f, 0.2f), Is.EqualTo(1f));
        }

        [Test]
        public void Ease_PunchStartsAndEndsAtRest_OutBackEndsAtOne()
        {
            Assert.That(Ease.Punch(0f), Is.EqualTo(0f));
            Assert.That(Ease.Punch(1f), Is.EqualTo(0f));
            Assert.That(Ease.Punch(0.3f), Is.GreaterThan(0f));
            Assert.That(Ease.OutBack(1f), Is.EqualTo(1f).Within(1e-5f));
            Assert.That(Ease.OutBack(0f), Is.EqualTo(0f).Within(1e-5f));
        }

        private static void Tick(GameFeel feel, float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt)
                feel.Tick(Mathf.Min(Dt, seconds - t));
        }
    }
}
