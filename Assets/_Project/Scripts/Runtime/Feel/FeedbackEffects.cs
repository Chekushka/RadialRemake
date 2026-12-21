using UnityEngine;

namespace Radial.Feel
{
    // Pooled one-shot particles driven by Emit(EmitParams): no GameObject per effect, no allocations.
    public sealed class FeedbackEffects : MonoBehaviour
    {
        [Tooltip("Sparks sucked into the hole on every eaten piece.")]
        [SerializeField] private ParticleSystem _sparks;
        [Tooltip("Crumbs puffed off an obstacle when a piece is torn away.")]
        [SerializeField] private ParticleSystem _dust;
        [SerializeField] private ParticleSystem _confetti;
        [Tooltip("Camera-local streaks falling past behind the play plane: sense of climbing, bent by the wind.")]
        [SerializeField] private ParticleSystem _windStreaks;
        [SerializeField, Min(0f)] private float _windStreakDrift = 4f;

        [SerializeField, Min(0f)] private float _sparkRadius = 1f;
        [SerializeField, Min(0f)] private float _sparkSpeed = 5f;
        [SerializeField, Min(1)] private int _maxSparksPerFrame = 8;
        [SerializeField, Min(1)] private int _maxDustPerFrame = 10;
        [SerializeField, Min(0f)] private float _dustSpeed = 1.2f;
        [SerializeField, Min(1)] private int _confettiCount = 80;

        private int _dustThisFrame;

        public void BeginFrame() => _dustThisFrame = 0;

        // Spawned on a ring and aimed inward with a swirl, so they read as being swallowed.
        public void Sparks(int consumed, Vector2 center, Color color)
        {
            int count = Mathf.Min(consumed, _maxSparksPerFrame);
            var emit = new ParticleSystem.EmitParams { startColor = color };
            for (int i = 0; i < count; i++)
            {
                float angle = Random.value * 2f * Mathf.PI;
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var tangent = new Vector2(-dir.y, dir.x);
                Vector2 position = center + dir * (_sparkRadius * Random.Range(0.7f, 1.2f));
                emit.position = new Vector3(position.x, position.y, -0.2f);
                emit.velocity = (Vector3)(-dir * _sparkSpeed + tangent * (_sparkSpeed * 0.6f));
                _sparks.Emit(emit, 1);
            }
        }

        public void Dust(Vector2 position, Vector2 velocity, Color color)
        {
            if (_dustThisFrame >= _maxDustPerFrame)
                return;
            _dustThisFrame++;
            Vector2 v = velocity * 0.3f + Random.insideUnitCircle * _dustSpeed;
            var emit = new ParticleSystem.EmitParams
            {
                position = new Vector3(position.x, position.y, -0.35f),
                velocity = new Vector3(v.x, v.y, -Random.value * _dustSpeed),
                startColor = color,
            };
            _dust.Emit(emit, 1);
        }

        // Air moves with the wind that pushes the balloon; the camera doesn't follow X, so streaks drift.
        public void SetWind(float windVelocity)
        {
            ParticleSystem.VelocityOverLifetimeModule velocity = _windStreaks.velocityOverLifetime;
            velocity.x = windVelocity * _windStreakDrift;
        }

        public void Confetti(Vector2 position)
        {
            _confetti.transform.position = new Vector3(position.x, position.y, -1f);
            _confetti.Emit(_confettiCount);
        }

        public void Clear()
        {
            _sparks.Clear();
            _dust.Clear();
            _confetti.Clear();
        }
    }
}
