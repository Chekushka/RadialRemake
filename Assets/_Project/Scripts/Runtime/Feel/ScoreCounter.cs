using UnityEngine;

namespace Radial.Feel
{
    // +1 per eaten piece times the combo multiplier; the combo grows every FragmentsPerStep
    // pieces eaten without a pause longer than ComboGap.
    public sealed class ScoreCounter
    {
        private readonly FeedbackSettings _settings;
        private float _sinceLastEat;

        public ScoreCounter(FeedbackSettings settings) => _settings = settings;

        public int Score { get; private set; }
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
            {
                Combo = 0;
                Multiplier = 1;
            }
        }

        public void Reset()
        {
            Score = Combo = 0;
            Multiplier = 1;
            _sinceLastEat = 0f;
        }
    }
}
