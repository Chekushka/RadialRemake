using UnityEngine;

namespace Radial.Hole
{
    // Hole position is an offset in camera space, so it stays put on screen while the world scrolls.
    // Assumes the camera looks along +Z at the gameplay plane z = 0 without rotation.
    public sealed class HoleController : MonoBehaviour
    {
        private HoleSettings _settings;
        private Camera _camera;
        private Vector2 _offset;
        private Vector2 _targetOffset;

        public Vector2 Center { get; private set; }
        public Vector2 Velocity { get; private set; }

        public void Init(HoleSettings settings, Camera gameCamera)
        {
            _settings = settings;
            _camera = gameCamera;
        }

        public void ResetTo(Vector2 offset)
        {
            _offset = _targetOffset = ClampToBounds(offset, VisibleHalfExtents(_camera), _settings.VisualRadius);
            Center = CameraOrigin() + _offset;
            Velocity = Vector2.zero;
            ApplyTransform();
        }

        public void Tick(Vector2 screenDelta, float deltaTime)
        {
            if (deltaTime <= 0f)
                return;

            Vector2 halfExtents = VisibleHalfExtents(_camera);
            float unitsPerPixel = 2f * halfExtents.y / Screen.height;
            _targetOffset = ClampToBounds(
                _targetOffset + screenDelta * (unitsPerPixel * _settings.DragSensitivity),
                halfExtents,
                _settings.VisualRadius);
            _offset = Follow(_offset, _targetOffset, _settings.FollowSharpness, deltaTime);

            Vector2 center = CameraOrigin() + _offset;
            Velocity = (center - Center) / deltaTime;
            Center = center;
            ApplyTransform();
        }

        // Frame-rate independent exponential approach.
        public static Vector2 Follow(Vector2 current, Vector2 target, float sharpness, float deltaTime) =>
            Vector2.Lerp(current, target, 1f - Mathf.Exp(-sharpness * deltaTime));

        public static Vector2 ClampToBounds(Vector2 offset, Vector2 halfExtents, float margin)
        {
            float maxX = Mathf.Max(0f, halfExtents.x - margin);
            float maxY = Mathf.Max(0f, halfExtents.y - margin);
            return new Vector2(Mathf.Clamp(offset.x, -maxX, maxX), Mathf.Clamp(offset.y, -maxY, maxY));
        }

        public static Vector2 VisibleHalfExtents(Camera gameCamera)
        {
            float halfHeight = gameCamera.orthographic
                ? gameCamera.orthographicSize
                : Mathf.Abs(gameCamera.transform.position.z) * Mathf.Tan(0.5f * gameCamera.fieldOfView * Mathf.Deg2Rad);
            return new Vector2(halfHeight * gameCamera.aspect, halfHeight);
        }

        private Vector2 CameraOrigin() => _camera.transform.position;

        private void ApplyTransform() => transform.position = new Vector3(Center.x, Center.y, 0f);
    }
}
