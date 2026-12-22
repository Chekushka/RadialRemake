using UnityEngine;

namespace Radial.Hole
{
    [CreateAssetMenu(menuName = "Radial/Hole Settings", fileName = "HoleSettings")]
    public sealed class HoleSettings : ScriptableObject
    {
        [Header("Radii (world units)")]
        [SerializeField, Min(0.01f)] private float _visualRadius = 0.65f;
        [Tooltip("Free fragments closer than this are consumed (safe for the balloon). Match the visual radius, or pieces vanish outside the disc.")]
        [SerializeField, Min(0.01f)] private float _consumeRadius = 0.65f;
        [Tooltip("Attached fragments closer than this detach and start falling in.")]
        [SerializeField, Min(0.01f)] private float _captureRadius = 1.95f;

        [Header("Control")]
        [Tooltip("Hole travel per unit of finger travel (both in world units on the gameplay plane).")]
        [SerializeField, Min(0f)] private float _dragSensitivity = 1f;
        [Tooltip("Exponential follow rate toward the finger target, 1/s. Higher = snappier, lower = heavier.")]
        [SerializeField, Min(0f)] private float _followSharpness = 30f;

        public float VisualRadius => _visualRadius;
        public float ConsumeRadius => _consumeRadius;
        public float CaptureRadius => _captureRadius;
        public float DragSensitivity => _dragSensitivity;
        public float FollowSharpness => _followSharpness;
    }
}
