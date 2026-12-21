using UnityEngine;

namespace Radial.Feel
{
    // Single owner of camera shake (decaying trauma) and hit-stop. Ticks on real time,
    // so neither freezes during its own stop. The caller applies TimeScale and the shake pose.
    public sealed class GameFeel
    {
        private readonly FeedbackSettings _settings;
        private float _trauma;
        private float _phase;
        private float _stopLeft;
        private float _cooldown;
        private float _burst;

        public GameFeel(FeedbackSettings settings) => _settings = settings;

        public float Trauma => _trauma;
        public float TimeScale => _stopLeft > 0f ? _settings.StopTimeScale : 1f;
        public Vector2 ShakeOffset { get; private set; }
        public float ShakeRoll { get; private set; }

        public void AddTrauma(float amount) => _trauma = Mathf.Clamp01(_trauma + Mathf.Max(0f, amount));

        // Overlapping stops share one deadline: the longest wins, none cuts another short.
        public void HitStop(float duration) => _stopLeft = Mathf.Max(_stopLeft, duration);

        public void OnConsumed(int count)
        {
            if (count <= 0)
                return;
            if (_trauma < _settings.ConsumeTraumaCap)
                _trauma = Mathf.Min(_settings.ConsumeTraumaCap, _trauma + count * _settings.TraumaPerConsumed);

            _burst += count;
            if (_burst >= _settings.BurstThreshold && _cooldown <= 0f)
            {
                HitStop(_settings.BurstStop);
                _cooldown = _settings.HitStopCooldown;
                _burst = 0f;
            }
        }

        public void Tick(float realDeltaTime)
        {
            _stopLeft = Mathf.Max(0f, _stopLeft - realDeltaTime);
            _cooldown -= realDeltaTime;
            _burst *= Mathf.Exp(-realDeltaTime / _settings.BurstWindow);
            _trauma = Mathf.Max(0f, _trauma - _settings.TraumaDecay * realDeltaTime);

            // Squared trauma: small hits barely move, big ones kick. Smooth noise, not per-frame random.
            float shake = _trauma * _trauma * _settings.ShakeStrength;
            _phase += realDeltaTime * _settings.ShakeFrequency;
            ShakeOffset = new Vector2(
                _settings.MaxShakeOffset.x * shake * Noise(_phase, 0f),
                _settings.MaxShakeOffset.y * shake * Noise(_phase, 7.3f));
            ShakeRoll = _settings.MaxShakeRoll * shake * Noise(_phase, 13.1f);
        }

        public void Reset()
        {
            _trauma = _stopLeft = _cooldown = _burst = 0f;
            ShakeOffset = Vector2.zero;
            ShakeRoll = 0f;
        }

        private static float Noise(float x, float seed) => Mathf.PerlinNoise(x, seed) * 2f - 1f;
    }
}
