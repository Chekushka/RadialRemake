using UnityEngine;

namespace Radial.Debris
{
    [CreateAssetMenu(menuName = "Radial/Debris Settings", fileName = "DebrisSettings")]
    public sealed class DebrisSettings : ScriptableObject
    {
        [Header("Attraction")]
        [Tooltip("Acceleration toward the hole for a mass-1 fragment at the consume radius, units/s².")]
        [SerializeField, Min(0f)] private float _attraction = 260f;
        [Tooltip("Pull fades to zero here. Keep it moderate (~1.5x capture radius) so pieces outside drop off instead of chasing the hole.")]
        [SerializeField, Min(0f)] private float _influenceRadius = 2.35f;
        [Tooltip("Falloff curve exponent (1 = linear, 2 = quadratic). Higher = gentler peel-off at the outer edge, sharper suction near the rim.")]
        [SerializeField, Range(1f, 3f)] private float _pullExponent = 2f;

        [Header("Motion")]
        [Tooltip("World-space velocity damping everywhere, 1/s. High = pieces peel off in rows and park where the hole leaves them; lower = wider arcs, longer coasting.")]
        [SerializeField, Min(0f)] private float _damping = 13f;
        [Tooltip("Extra damping applied only to tangential (orbiting) velocity near the rim, scaled by pull. Kills orbits without dragging pieces with the hole.")]
        [SerializeField, Min(0f)] private float _tangentialDamping = 14f;
        [SerializeField, Min(0.1f)] private float _maxSpeed = 45f;
        [Tooltip("Random relative mass spread (±). Different masses make pieces separate instead of moving as one block.")]
        [SerializeField, Range(0f, 0.9f)] private float _massJitter = 0.15f;

        [Header("Detach")]
        [Tooltip("Random velocity added on detach, units/s.")]
        [SerializeField, Min(0f)] private float _detachKick = 0.3f;
        [Tooltip("Max tumble speed of a free fragment, degrees/s.")]
        [SerializeField, Min(0f)] private float _maxSpin = 60f;
        [Tooltip("Tumble damping, 1/s. Lets left-behind pieces come to rest instead of spinning forever.")]
        [SerializeField, Min(0f)] private float _spinDamping = 3f;
        [Tooltip("Out-of-plane tumble speed relative to the in-plane spin. Shows chip thickness; 0 = flat 2D spin like the original.")]
        [SerializeField, Range(0f, 1f)] private float _tumbleRatio = 0.1f;
        [Tooltip("Visual scale bump when a piece tears off (0 = none). Collision radius is unchanged.")]
        [SerializeField, Range(0f, 1f)] private float _detachPop = 0.08f;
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
        [Tooltip("Time a piece keeps flying and shrinking inside the disc once consumed, s.")]
        [SerializeField, Min(0.01f)] private float _consumeDuration = 0.12f;

        public float Attraction => _attraction;
        public float InfluenceRadius => _influenceRadius;
        public float PullExponent => _pullExponent;
        public float Damping => _damping;
        public float TangentialDamping => _tangentialDamping;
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
    }
}
