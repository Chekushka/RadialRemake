using Radial.Feel;
using UnityEngine;

namespace Radial.Balloon
{
    // Visual-only life on the balloon: bob, sway, breathing, cringing away from nearby debris,
    // eyes that track the hole or the threat and blink, a hop on combo milestones.
    // Animates the Visual child only; the collision circle on the root never moves.
    public sealed class BalloonView : MonoBehaviour
    {
        [SerializeField] private Transform _body;
        [SerializeField] private Transform[] _eyes;
        [SerializeField] private Transform[] _pupils;

        [Header("Idle")]
        [SerializeField, Min(0f)] private float _bobAmplitude = 0.07f;
        [SerializeField, Min(0f)] private float _bobSpeed = 1.8f;
        [SerializeField, Min(0f)] private float _swayDegrees = 4f;
        [SerializeField, Min(0f)] private float _swaySpeed = 1.1f;
        [SerializeField, Min(0f)] private float _breath = 0.025f;

        [Header("Fear (dangerous piece nearby)")]
        [SerializeField, Min(0.1f)] private float _alertRadius = 2.5f;
        [SerializeField, Min(0f)] private float _leanDegrees = 14f;
        [SerializeField, Min(0f)] private float _shiverDegrees = 4f;
        [SerializeField, Min(0f)] private float _shiverSpeed = 45f;
        [SerializeField, Min(1f)] private float _wideEyes = 1.3f;
        [SerializeField, Range(0f, 0.5f)] private float _cringe = 0.08f;

        [Header("Eyes")]
        [Tooltip("Pupil travel in eye-local units.")]
        [SerializeField, Min(0f)] private float _pupilTravel = 0.22f;
        [SerializeField] private Vector2 _blinkInterval = new(1.8f, 4.5f);
        [SerializeField, Min(0.01f)] private float _blinkDuration = 0.12f;

        [Header("Cheer")]
        [SerializeField, Min(0.05f)] private float _cheerDuration = 0.45f;
        [SerializeField, Min(0f)] private float _cheerSquash = 0.25f;
        [SerializeField, Min(0f)] private float _cheerHop = 0.25f;

        private Vector3[] _eyeRestScale;
        private Vector3[] _pupilRest;
        private float _time;
        private float _fear;
        private float _cheerAge = float.MaxValue;
        private float _blinkIn;
        private float _blinkAge = float.MaxValue;
        private bool _celebrating;

        public float AlertRadius => _alertRadius;

        private void Awake()
        {
            _eyeRestScale = new Vector3[_eyes.Length];
            for (int i = 0; i < _eyes.Length; i++)
                _eyeRestScale[i] = _eyes[i].localScale;
            _pupilRest = new Vector3[_pupils.Length];
            for (int i = 0; i < _pupils.Length; i++)
                _pupilRest[i] = _pupils[i].localPosition;
            _blinkIn = Random.Range(_blinkInterval.x, _blinkInterval.y);
        }

        public void ResetView()
        {
            _fear = 0f;
            _cheerAge = float.MaxValue;
            _celebrating = false;
        }

        public void Cheer() => _cheerAge = 0f;

        public void Celebrate()
        {
            _celebrating = true;
            Cheer();
        }

        // threatOffset: from balloon to the nearest dangerous piece (valid if hasThreat).
        // lookOffset: from balloon to what the eyes follow otherwise (the hole).
        public void Tick(bool hasThreat, Vector2 threatOffset, Vector2 lookOffset, float deltaTime)
        {
            _time += deltaTime;

            float targetFear = hasThreat ? 1f - Mathf.Clamp01(threatOffset.magnitude / _alertRadius) : 0f;
            // Startles fast, calms down slowly.
            float rate = targetFear > _fear ? 12f : 3f;
            _fear = Mathf.Lerp(_fear, targetFear, 1f - Mathf.Exp(-rate * deltaTime));

            _cheerAge += deltaTime;
            if (_celebrating && _cheerAge > _cheerDuration * 1.4f)
                _cheerAge = 0f;
            float cheer = Ease.Punch(_cheerAge / _cheerDuration);

            // Positive Z roll tips the top left, i.e. away from a threat on the right.
            float lean = hasThreat ? Mathf.Sign(threatOffset.x) * _leanDegrees * _fear : 0f;
            float roll = _swayDegrees * Mathf.Sin(_time * _swaySpeed)
                + lean
                + _shiverDegrees * _fear * _fear * Mathf.Sin(_time * _shiverSpeed);
            float bob = _bobAmplitude * Mathf.Sin(_time * _bobSpeed) + _cheerHop * cheer;
            float breath = _breath * Mathf.Sin(_time * 2.2f);
            float stretch = breath + _cheerSquash * cheer - _cringe * _fear;

            _body.localPosition = new Vector3(0f, bob, 0f);
            _body.localRotation = Quaternion.Euler(0f, 0f, roll);
            _body.localScale = new Vector3(1f - 0.5f * stretch, 1f + stretch, 1f - 0.5f * stretch);

            TickEyes(_fear > 0.05f ? threatOffset : lookOffset, deltaTime);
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
