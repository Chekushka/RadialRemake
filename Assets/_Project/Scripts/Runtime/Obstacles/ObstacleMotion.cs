using UnityEngine;

namespace Radial.Obstacles
{
    // Deterministic motion: pose is a pure function of time since the obstacle came near the screen,
    // so every retry plays out identically. Ticked by GameBootstrap, no own Update.
    public abstract class ObstacleMotion : MonoBehaviour
    {
        [Tooltip("Start moving this far before the obstacle crosses the top screen edge.")]
        [SerializeField, Min(0f)] private float _activationMargin = 2f;

        private float _time;
        private bool _active;

        protected Vector3 StartPosition { get; private set; }
        protected Quaternion StartRotation { get; private set; }

        private void Awake()
        {
            StartPosition = transform.localPosition;
            StartRotation = transform.localRotation;
        }

        public void ResetMotion()
        {
            _time = 0f;
            _active = false;
            Apply(0f);
        }

        public void Tick(float cameraTopY, float deltaTime)
        {
            if (!_active)
            {
                if (transform.position.y - _activationMargin > cameraTopY)
                    return;
                _active = true;
            }

            _time += deltaTime;
            Apply(_time);
        }

        protected abstract void Apply(float time);
    }
}
