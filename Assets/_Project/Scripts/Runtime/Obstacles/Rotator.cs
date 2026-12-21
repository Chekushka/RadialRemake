using UnityEngine;

namespace Radial.Obstacles
{
    public sealed class Rotator : ObstacleMotion
    {
        [SerializeField] private float _degreesPerSecond = 60f;

        protected override void Apply(float time) =>
            transform.localRotation = StartRotation * Quaternion.Euler(0f, 0f, _degreesPerSecond * time);
    }
}
