using UnityEngine;

namespace Radial.Balloon
{
    // Rises at constant speed; the camera follows it in Y. Wind drifts it sideways a little:
    // the drift is real (collision moves with it) and a pure function of flight time, so every retry is identical.
    public sealed class BalloonController : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float _riseSpeed = 2.5f;
        [Tooltip("Smaller than the visual on purpose: grazing a chip should not feel like a loss.")]
        [SerializeField, Min(0.05f)] private float _collisionRadius = 0.4f;
        [Tooltip("Max sideways wind drift from the start X, units. Levels are checked for clearance at this value.")]
        [SerializeField, Min(0f)] private float _windAmplitude = 0.35f;
        [Tooltip("Two summed sines (rad/s): a slow swell and a faster gust.")]
        [SerializeField] private Vector2 _windFrequencies = new(0.45f, 1.1f);
        [SerializeField] private GameObject _visual;
        [SerializeField] private ParticleSystem _popEffect;

        private float _startX;
        private float _flightTime;

        public Vector2 Position => transform.position;
        public Vector2 Velocity { get; private set; }
        public float CollisionRadius => _collisionRadius;
        public float WindAmplitude => _windAmplitude;

        public void ResetTo(Vector2 position)
        {
            transform.position = new Vector3(position.x, position.y, 0f);
            _startX = position.x;
            _flightTime = 0f;
            Velocity = Vector2.zero;
            _visual.SetActive(true);
            _popEffect.Clear();
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
                return;
            _flightTime += deltaTime;
            Vector3 previous = transform.position;
            transform.position = new Vector3(
                _startX + WindOffset(_flightTime, _windAmplitude, _windFrequencies),
                previous.y + _riseSpeed * deltaTime,
                0f);
            Velocity = (transform.position - previous) / deltaTime;
        }

        // Bounded by amplitude: weights sum to 1.
        public static float WindOffset(float time, float amplitude, Vector2 frequencies) =>
            amplitude * (0.65f * Mathf.Sin(frequencies.x * time) + 0.35f * Mathf.Sin(frequencies.y * time + 1.3f));

        public void Pop()
        {
            _visual.SetActive(false);
            _popEffect.Play();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, _collisionRadius);
        }
    }
}
