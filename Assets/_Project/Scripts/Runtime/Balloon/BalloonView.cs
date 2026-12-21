using Radial.Feel;
using UnityEngine;

namespace Radial.Balloon
{
    // Visual-only life on the balloon's Visual child (pivot near the envelope centre, so the basket swings):
    // a damped pendulum driven by the wind drift, gusts, buoyancy bob, a burner that flares now and then,
    // eyes that track the hole or the nearest threat. The collision circle on the root never rotates or scales.
    public sealed class BalloonView : MonoBehaviour
    {
        [SerializeField] private Transform _body;
        [SerializeField] private Transform[] _eyes;
        [SerializeField] private Transform[] _pupils;
        [SerializeField] private ParticleSystem _flame;

        [Header("Pendulum")]
        [Tooltip("Natural swing frequency, rad/s.")]
        [SerializeField, Min(0.1f)] private float _swingFrequency = 2.4f;
        [SerializeField, Range(0f, 1f)] private float _swingDamping = 0.22f;
        [Tooltip("Tilt per unit of sideways speed: the envelope leads, the basket trails.")]
        [SerializeField, Min(0f)] private float _windLean = 14f;
        [Tooltip("Random gust tilt, degrees.")]
        [SerializeField, Min(0f)] private float _gustDegrees = 3f;
        [SerializeField, Min(0f)] private float _gustSpeed = 0.6f;

        [Header("Buoyancy")]
        [SerializeField, Min(0f)] private float _bobAmplitude = 0.05f;
        [SerializeField, Min(0f)] private float _bobSpeed = 1.3f;
        [Tooltip("Upward surge when the burner flares on a combo step, units.")]
        [SerializeField, Min(0f)] private float _burnLift = 0.12f;

        [Header("Burner")]
        [SerializeField, Min(0f)] private float _pilotRate = 6f;
        [SerializeField, Min(0f)] private float _flareRate = 60f;
        [SerializeField, Min(0.05f)] private float _flareDuration = 0.4f;
        [SerializeField] private Vector2 _flareInterval = new(2.5f, 5f);

        [Header("Fear (dangerous piece nearby)")]
        [SerializeField, Min(0.1f)] private float _alertRadius = 2.5f;
        [SerializeField, Min(0f)] private float _fearLean = 8f;
        [SerializeField, Min(1f)] private float _wideEyes = 1.3f;

        [Header("Eyes")]
        [Tooltip("Pupil travel in eye-local units.")]
        [SerializeField, Min(0f)] private float _pupilTravel = 0.22f;
        [SerializeField] private Vector2 _blinkInterval = new(1.8f, 4.5f);
        [SerializeField, Min(0.01f)] private float _blinkDuration = 0.12f;

        private Vector3[] _eyeRestScale;
        private Vector3[] _pupilRest;
        private float _time;
        private float _angle;
        private float _angularVelocity;
        private float _liftAge = float.MaxValue;
        private float _fear;
        private float _flareLeft;
        private float _flareIn;
        private bool _celebrating;
        private float _blinkIn;
        private float _blinkAge = float.MaxValue;

        public float AlertRadius => _alertRadius;

        // Fires when the burner flares (random or on a combo step): sound hook.
        public event System.Action BurnerFired;

        private void Awake()
        {
            _eyeRestScale = new Vector3[_eyes.Length];
            for (int i = 0; i < _eyes.Length; i++)
                _eyeRestScale[i] = _eyes[i].localScale;
            _pupilRest = new Vector3[_pupils.Length];
            for (int i = 0; i < _pupils.Length; i++)
                _pupilRest[i] = _pupils[i].localPosition;
            _blinkIn = Random.Range(_blinkInterval.x, _blinkInterval.y);
            _flareIn = Random.Range(_flareInterval.x, _flareInterval.y);
        }

        public void ResetView()
        {
            _angle = _angularVelocity = _fear = _flareLeft = 0f;
            _liftAge = float.MaxValue;
            _celebrating = false;
            _flame.Clear();
        }

        // Combo step: the pilot fires the burner and the balloon surges up a touch.
        public void Cheer()
        {
            Flare();
            _liftAge = 0f;
        }

        public void Celebrate()
        {
            _celebrating = true;
            Cheer();
        }

        // windVelocity: the balloon's real sideways speed. threatOffset: balloon -> nearest dangerous piece.
        // lookOffset: balloon -> what the eyes follow otherwise (the hole).
        public void Tick(float windVelocity, bool hasThreat, Vector2 threatOffset, Vector2 lookOffset, float deltaTime)
        {
            if (deltaTime <= 0f)
                return;
            _time += deltaTime;

            float targetFear = hasThreat ? 1f - Mathf.Clamp01(threatOffset.magnitude / _alertRadius) : 0f;
            float rate = targetFear > _fear ? 12f : 3f; // startles fast, calms slowly
            _fear = Mathf.Lerp(_fear, targetFear, 1f - Mathf.Exp(-rate * deltaTime));

            // Positive Z tips the top left. Wind to the right leans the top right; a threat on the right leans it left.
            float gust = _gustDegrees * (Mathf.PerlinNoise(_time * _gustSpeed, 3.7f) * 2f - 1f);
            float fearLean = hasThreat ? Mathf.Sign(threatOffset.x) * _fearLean * _fear : 0f;
            float target = -_windLean * windVelocity + gust + fearLean;
            float w = _swingFrequency;
            _angularVelocity += (-w * w * (_angle - target) - 2f * _swingDamping * w * _angularVelocity) * deltaTime;
            _angle += _angularVelocity * deltaTime;

            _liftAge += deltaTime;
            float bob = _bobAmplitude * Mathf.Sin(_time * _bobSpeed) + _burnLift * Ease.Punch(_liftAge / 0.8f);
            _body.localPosition = new Vector3(0f, bob, 0f);
            _body.localRotation = Quaternion.Euler(0f, 0f, _angle);

            TickBurner(deltaTime);
            TickEyes(_fear > 0.05f ? threatOffset : lookOffset, deltaTime);
        }

        private void TickBurner(float deltaTime)
        {
            _flareIn -= deltaTime;
            if (_flareIn <= 0f || (_celebrating && _flareLeft <= 0f))
                Flare();

            _flareLeft -= deltaTime;
            ParticleSystem.EmissionModule emission = _flame.emission;
            emission.rateOverTime = _flareLeft > 0f ? _flareRate : _pilotRate;
        }

        private void Flare()
        {
            _flareLeft = _flareDuration;
            _flareIn = Random.Range(_flareInterval.x, _flareInterval.y);
            BurnerFired?.Invoke();
        }

        private void TickEyes(Vector2 lookOffset, float deltaTime)
        {
            _blinkIn -= deltaTime;
            if (_blinkIn <= 0f)
            {
                _blinkAge = 0f;
                _blinkIn = Random.Range(_blinkInterval.x, _blinkInterval.y);
            }

            _blinkAge += deltaTime;
            float blink = _blinkAge < _blinkDuration ? 1f - Mathf.Sin(Mathf.PI * _blinkAge / _blinkDuration) * 0.9f : 1f;
            float wide = Mathf.Lerp(1f, _wideEyes, _fear);
            for (int i = 0; i < _eyes.Length; i++)
            {
                Vector3 rest = _eyeRestScale[i];
                _eyes[i].localScale = new Vector3(rest.x * wide, rest.y * wide * blink, rest.z);
            }

            Vector2 look = lookOffset.sqrMagnitude > 1e-4f ? lookOffset.normalized * _pupilTravel : Vector2.zero;
            for (int i = 0; i < _pupils.Length; i++)
                _pupils[i].localPosition = _pupilRest[i] + new Vector3(look.x, look.y, 0f);
        }
    }
}
