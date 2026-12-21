using UnityEngine;

namespace Radial.Feel
{
    // Run score: +1 per eaten piece times the combo multiplier, carried across levels until the run ends.
    // The combo grows every FragmentsPerStep pieces eaten without a pause longer than ComboGap.
    public sealed class ScoreCounter
    {
        private readonly FeedbackSettings _settings;
        private float _sinceLastEat;
        private int _levelStart;

        public ScoreCounter(FeedbackSettings settings) => _settings = settings;

        public int Score { get; private set; }
        public int LevelScore => Score - _levelStart;
        public int Combo { get; private set; }
        public int Multiplier { get; private set; } = 1;

        // Returns the points this batch earned.
        public int Add(int fragments)
        {
            if (fragments <= 0)
                return 0;
            Combo += fragments;
            Multiplier = Mathf.Min(_settings.MaxMultiplier, 1 + Combo / _settings.FragmentsPerStep);
            _sinceLastEat = 0f;
            int points = fragments * Multiplier;
            Score += points;
            return points;
        }

        public void Tick(float deltaTime)
        {
            _sinceLastEat += deltaTime;
            if (_sinceLastEat > _settings.ComboGap)
                ResetCombo();
        }

        // A new level keeps the run total; LevelScore counts from here.
        public void StartLevel()
        {
            _levelStart = Score;
            ResetCombo();
        }

        // Replaying the same level drops whatever it had earned.
        public void RewindLevel()
        {
            Score = _levelStart;
            ResetCombo();
        }

        // New run.
        public void Reset()
        {
            Score = _levelStart = 0;
            ResetCombo();
        }

        private void ResetCombo()
        {
            Combo = 0;
            Multiplier = 1;
            _sinceLastEat = 0f;
        }
    }
}
