using UnityEngine;

namespace Radial.Debris
{
    [CreateAssetMenu(menuName = "Radial/Debris Settings", fileName = "DebrisSettings")]
    public sealed class DebrisSettings : ScriptableObject
    {
        [Header("Attraction")]
        [Tooltip("Acceleration toward the hole for a mass-1 fragment inside the capture radius, units/s².")]
        [SerializeField, Min(0f)] private float _attraction = 70f;
        [Tooltip("Pull fades linearly from the capture radius to zero here; fragments further away drift and stay behind.")]
        [SerializeField, Min(0f)] private float _influenceRadius = 6f;

        [Header("Motion")]
        [Tooltip("Velocity damping, 1/s. Higher = debris follows the hole more tightly, less overshoot.")]
        [SerializeField, Min(0f)] private float _damping = 2.5f;
        [SerializeField, Min(0.1f)] private float _maxSpeed = 25f;
        [Tooltip("Random relative mass spread (±). Different masses make pieces separate instead of moving as one block.")]
        [SerializeField, Range(0f, 0.9f)] private float _massJitter = 0.35f;

        [Header("Detach")]
        [Tooltip("Random velocity added on detach, units/s.")]
        [SerializeField, Min(0f)] private float _detachKick = 1f;
        [Tooltip("Max tumble speed of a free fragment, degrees/s.")]
        [SerializeField, Min(0f)] private float _maxSpin = 360f;
        [Tooltip("Tumble damping, 1/s. Lets left-behind pieces come to rest instead of spinning forever.")]
        [SerializeField, Min(0f)] private float _spinDamping = 1f;
        [Tooltip("Out-of-plane tumble speed relative to the in-plane spin. Shows chip thickness; 0 = flat 2D spin like the original.")]
        [SerializeField, Range(0f, 1f)] private float _tumbleRatio = 0.5f;
        [Tooltip("Visual scale bump when a piece tears off (0 = none). Collision radius is unchanged.")]
        [SerializeField, Range(0f, 1f)] private float _detachPop = 0.35f;
        [SerializeField, Min(0.01f)] private float _detachPopDuration = 0.2f;

        [Header("Look")]
        [Tooltip("Obstacles cycle through these colours in level order; a wall and its pieces share one.")]
        [SerializeField] private Color[] _obstacleColors =
        {
            new(1f, 0.55f, 0.5f),
            new(1f, 0.82f, 0.4f),
            new(0.5f, 0.85f, 0.95f),
            new(0.75f, 0.6f, 0.95f),
            new(0.55f, 0.9f, 0.6f),
        };

        [Header("Consume")]
        [Tooltip("Time to shrink into the hole centre once consumed, s.")]
        [SerializeField, Min(0.01f)] private float _consumeDuration = 0.12f;
        [Tooltip("Degrees a consumed piece swirls around the centre on its way in (visual only; it is already safe).")]
        [SerializeField] private float _consumeSwirl = 240f;
        [Tooltip("How deep a consumed piece sinks behind the hole disc, units along +Z.")]
        [SerializeField, Min(0f)] private float _consumeSink = 1.5f;

        public float Attraction => _attraction;
        public float InfluenceRadius => _influenceRadius;
        public float Damping => _damping;
        public float MaxSpeed => _maxSpeed;
        public float MassJitter => _massJitter;
        public float DetachKick => _detachKick;
        public float MaxSpin => _maxSpin;
        public float SpinDamping => _spinDamping;
        public float TumbleRatio => _tumbleRatio;
        public float ConsumeDuration => _consumeDuration;
        public Color[] ObstacleColors => _obstacleColors;
        public Color ObstacleColor(int index) => _obstacleColors.Length == 0 ? Color.white : _obstacleColors[index % _obstacleColors.Length];
        public float DetachPop => _detachPop;
        public float DetachPopDuration => _detachPopDuration;
        public float ConsumeSwirl => _consumeSwirl;
        public float ConsumeSink => _consumeSink;
    }
}
