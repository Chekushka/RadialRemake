using Radial.Debris;
using UnityEngine;

namespace Radial.Obstacles
{
    // Lightweight 2D circular rigid body for falling/rolling obstacles (e.g. destructible balls in brackets).
    // Runs without PhysX, collides with SolidObstacles, other FallingObstacles, and intact fragments of other
    // destructible obstacles — so eating a support bar makes balls tip and roll off the eaten edge.
    // Deterministic on retry; ticked by GameBootstrap before DebrisSystem.
    public sealed class FallingObstacle : MonoBehaviour
    {
        private const int Substeps = 2;
        private const int FragmentContactPasses = 2;
        private const float MaxStep = 1f / 30f;
        private const float MinBounceSpeed = 0.6f;

        [SerializeField, Min(0.05f)] private float _radius = 0.86f;
        [SerializeField, Min(0f)] private float _gravity = 14f;
        [SerializeField, Min(0.5f)] private float _maxFallSpeed = 12f;
        [SerializeField, Range(0f, 1f)] private float _restitution = 0.2f;
        [SerializeField, Range(0f, 1f)] private float _rollingGrip = 0.85f;
        [Tooltip("Activate when this far above the top screen edge (matches ObstacleMotion).")]
        [SerializeField, Min(0f)] private float _activationMargin = 2f;
        [SerializeField, Min(0f)] private float _despawnBelowCamera = 6f;

        private Vector3 _startLocalPosition;
        private Quaternion _startLocalRotation;
        private Vector2 _position;
        private Vector2 _velocity;
        private float _rotation;
        private float _angularVelocity;
        private bool _active;
        private int _obstacleIndex = -1;

        public float Radius => _radius;
        public Vector2 Position => _position;
        public Vector2 Velocity => _velocity;
        public float AngularVelocity => _angularVelocity;
        public bool IsActive => _active;
        public int ObstacleIndex => _obstacleIndex;

        private void Awake()
        {
            _startLocalPosition = transform.localPosition;
            _startLocalRotation = transform.localRotation;
            SyncFromTransform();
        }

        public void BindObstacle(int obstacleIndex) => _obstacleIndex = obstacleIndex;

        public void ResetBody()
        {
            transform.localPosition = _startLocalPosition;
            transform.localRotation = _startLocalRotation;
            SyncFromTransform();
            _velocity = Vector2.zero;
            _angularVelocity = 0f;
            _active = false;
        }

        public static void StepAll(
            FallingObstacle[] bodies,
            SolidObstacle[] solids,
            DebrisSystem debris,
            float cameraTopY,
            float cameraBottomY,
            float deltaTime)
        {
            if (bodies == null || bodies.Length == 0)
                return;

            float dt = Mathf.Min(deltaTime, MaxStep);
            if (dt <= 0f)
                return;

            for (int i = 0; i < bodies.Length; i++)
            {
                FallingObstacle body = bodies[i];
                if (!body._active && body.transform.position.y - body._activationMargin <= cameraTopY)
                {
                    body.SyncFromTransform();
                    body._active = true;
                }
            }

            float subDt = dt / Substeps;
            for (int step = 0; step < Substeps; step++)
            {
                for (int i = 0; i < bodies.Length; i++)
                {
                    FallingObstacle body = bodies[i];
                    if (!body.ShouldSimulate(debris, cameraBottomY))
                        continue;

                    body._velocity.y = Mathf.Max(body._velocity.y - body._gravity * subDt, -body._maxFallSpeed);
                    body._position += body._velocity * subDt;
                    body._rotation += body._angularVelocity * subDt;

                    if (solids != null)
                    {
                        for (int s = 0; s < solids.Length; s++)
                        {
                            if (solids[s].TryGetContact(body._position, body._radius, out Vector2 normal, out float pen))
                                body.ResolveSurfaceContact(normal, pen);
                        }
                    }

                    if (debris != null)
                    {
                        for (int p = 0; p < FragmentContactPasses; p++)
                        {
                            if (!debris.FindDeepestAttachedContact(body._position, body._radius, body._obstacleIndex, out Vector2 normal, out float pen))
                                break;
                            body.ResolveSurfaceContact(normal, pen);
                        }
                    }
                }

                // Circle-vs-circle collisions between active falling balls.
                for (int i = 0; i < bodies.Length; i++)
                {
                    FallingObstacle a = bodies[i];
                    if (!a.ShouldSimulate(debris, cameraBottomY))
                        continue;

                    for (int j = i + 1; j < bodies.Length; j++)
                    {
                        FallingObstacle b = bodies[j];
                        if (!b.ShouldSimulate(debris, cameraBottomY))
                            continue;
                        ResolvePair(a, b);
                    }
                }
            }

            for (int i = 0; i < bodies.Length; i++)
            {
                FallingObstacle body = bodies[i];
                if (!body._active)
                    continue;
                Vector3 pos = body.transform.position;
                body.transform.SetPositionAndRotation(
                    new Vector3(body._position.x, body._position.y, pos.z),
                    Quaternion.Euler(0f, 0f, body._rotation));
            }
        }

        private bool ShouldSimulate(DebrisSystem debris, float cameraBottomY)
        {
            if (!_active)
                return false;
            if (_position.y < cameraBottomY - _despawnBelowCamera)
                return false;
            if (debris != null && _obstacleIndex >= 0 && !debris.HasAttachedFragments(_obstacleIndex))
                return false;
            return true;
        }

        private void SyncFromTransform()
        {
            Vector3 p = transform.position;
            _position = new Vector2(p.x, p.y);
            _rotation = transform.eulerAngles.z;
        }

        private void ResolveSurfaceContact(Vector2 normal, float penetration)
        {
            _position += normal * penetration;
            float vn = Vector2.Dot(_velocity, normal);
            if (vn < 0f)
            {
                float bounce = -vn > MinBounceSpeed ? _restitution : 0f;
                _velocity -= (1f + bounce) * vn * normal;
            }

            // Rolling motion along the surface tangent: right-hand tangent = (normal.y, -normal.x).
            Vector2 tangent = new(normal.y, -normal.x);
            float vt = Vector2.Dot(_velocity, tangent);
            // Moving in +tangent (e.g. rolling right on a flat floor where normal = +Y) rotates clockwise (-Z).
            float targetSpin = -(vt / _radius) * Mathf.Rad2Deg;
            _angularVelocity = Mathf.Lerp(_angularVelocity, targetSpin, _rollingGrip);
        }

        private static void ResolvePair(FallingObstacle a, FallingObstacle b)
        {
            Vector2 delta = b._position - a._position;
            float reach = a._radius + b._radius;
            float distSq = delta.sqrMagnitude;
            if (distSq >= reach * reach)
                return;

            float dist = Mathf.Sqrt(distSq);
            Vector2 normal = dist > 1e-5f ? delta / dist : Vector2.right;
            float pen = reach - dist;
            a._position -= normal * (0.5f * pen);
            b._position += normal * (0.5f * pen);

            float relVn = Vector2.Dot(b._velocity - a._velocity, normal);
            if (relVn >= 0f)
                return;
            float restitution = 0.5f * (a._restitution + b._restitution);
            float impulse = -0.5f * (1f + restitution) * relVn;
            a._velocity -= normal * impulse;
            b._velocity += normal * impulse;
        }
    }
}
