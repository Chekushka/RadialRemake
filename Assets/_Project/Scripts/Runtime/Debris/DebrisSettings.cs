using UnityEngine;

namespace Radial.Debris
{
    [CreateAssetMenu(menuName = "Radial/Debris Settings", fileName = "DebrisSettings")]
    public sealed class DebrisSettings : ScriptableObject
    {
        [Header("Attraction")]
        [Tooltip("Acceleration toward the hole for a mass-1 fragment at the consume radius, units/s².")]
        [SerializeField, Min(0f)] private float _attraction = 450f;
        [Tooltip("Seconds for the pull to reach full strength after a piece is torn off. Longer = the flight is easier to follow by eye.")]
        [SerializeField, Min(0.01f)] private float _pullBuildUp = 0.1f;
        [Tooltip("Pull fades to zero here. Keep it just above the capture radius: a longer reach makes debris chase the hole.")]
        [SerializeField, Min(0f)] private float _influenceRadius = 2.5f;
        [Tooltip("Pull reach right after a piece is torn off; shrinks to the influence radius over the leash duration. Bigger = fewer leftovers after fast moves.")]
        [SerializeField, Min(0f)] private float _leashRadius = 7.5f;
        [Tooltip("Seconds until the leash runs out. Longer = debris starts trailing after a circling hole.")]
        [SerializeField, Min(0.01f)] private float _leashDuration = 0.75f;

        [Header("Motion")]
        [Tooltip("Velocity damping next to the hole, 1/s. Lower = more inertia and overshoot.")]
        [SerializeField, Min(0f)] private float _damping = 3f;
        [Tooltip("Velocity damping out of the hole's reach, 1/s. Higher = pieces left behind stop sooner instead of flying at the balloon.")]
        [SerializeField, Min(0f)] private float _strayDamping = 20f;
        [Tooltip("Share of the hole's velocity that drag pulls pieces toward near the rim. 0 = world drag only (pieces orbit a circling hole), 1 = pieces stick to it.")]
        [SerializeField, Range(0f, 1f)] private float _holeGrip = 0.7f;
        [SerializeField, Min(0.1f)] private float _maxSpeed = 24f;
        [Tooltip("Random relative mass spread (±). Different masses make pieces separate instead of moving as one block.")]
        [SerializeField, Range(0f, 0.9f)] private float _massJitter = 0.28f;

        [Header("Detach")]
        [Tooltip("Random velocity added on detach, units/s.")]
        [SerializeField, Min(0f)] private float _detachKick = 1f;
        [Tooltip("Max tumble speed of a free fragment, degrees/s.")]
        [SerializeField, Min(0f)] private float _maxSpin = 360f;
        [Tooltip("Tumble damping, 1/s. Lets left-behind pieces come to rest instead of spinning forever.")]
        [SerializeField, Min(0f)] private float _spinDamping = 1f;
        [Tooltip("Out-of-plane tumble speed relative to the in-plane spin. Shows chip thickness; 0 = flat 2D spin like the original.")]
        [SerializeField, Range(0f, 1f)] private float _tumbleRatio = 0.1f;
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
        [Tooltip("Time a piece keeps flying and shrinking inside the disc once consumed, s.")]
        [SerializeField, Min(0.01f)] private float _consumeDuration = 0.3f;

        public float Attraction => _attraction;
        public float PullBuildUp => _pullBuildUp;
        public float InfluenceRadius => _influenceRadius;
        public float LeashRadius => _leashRadius;
        public float LeashDuration => _leashDuration;
        public float Damping => _damping;
        public float StrayDamping => _strayDamping;
        public float HoleGrip => _holeGrip;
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
