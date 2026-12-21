using UnityEngine;

namespace Radial.Obstacles
{
    // Swings around its authored position: offset * sin(2π t / period + phase).
    public sealed class Mover : ObstacleMotion
    {
        [SerializeField] private Vector2 _offset = new(1.5f, 0f);
        [SerializeField, Min(0.1f)] private float _period = 3f;
        [SerializeField, Range(0f, 360f)] private float _phaseDegrees;

        protected override void Apply(float time)
        {
            float s = Mathf.Sin(2f * Mathf.PI * time / _period + _phaseDegrees * Mathf.Deg2Rad);
            transform.localPosition = StartPosition + (Vector3)(_offset * s);
        }
    }
}
