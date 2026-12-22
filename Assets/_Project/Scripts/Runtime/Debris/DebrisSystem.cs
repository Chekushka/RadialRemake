using System;
using System.Collections.Generic;
using Radial.Hole;
using UnityEngine;

namespace Radial.Debris
{
    // Owns every fragment of the level as plain data: detach -> simulate -> consume.
    // Obstacles are assumed to move in XY and rotate around Z only (no scale).
    public sealed class DebrisSystem
    {
        // Bigger steps (hitches) would let fast debris tunnel through the consume radius.
        private const float MaxStep = 1f / 30f;

        private readonly DebrisSettings _settings;
        private readonly Fragment[] _fragments;
        private readonly List<Obstacle> _obstacles = new();
        private readonly System.Random _random;
        private int _count;
        private Vector2 _previousHoleCenter;
        private bool _hasPreviousHoleCenter;

        public DebrisSystem(DebrisSettings settings, int capacity, int seed = 1)
        {
            _settings = settings;
            _fragments = new Fragment[capacity];
            _random = new System.Random(seed);
        }

        public ReadOnlySpan<Fragment> Fragments => _fragments.AsSpan(0, _count);
        public int ConsumedThisFrame { get; private set; }

        // Fires once per obstacle on its first detached fragment: time to swap the whole mesh for pieces.
        public event Action<int> ObstacleBroken;

        // Per torn-off piece: world position, initial velocity, obstacle index. Visual/audio effects only.
        public event Action<Vector2, Vector2, int> Detached;

        public bool IsObstacleBroken(int index) => _obstacles[index].IsBroken;

        public int AddObstacle(Transform transform)
        {
            _obstacles.Add(new Obstacle(transform));
            return _obstacles.Count - 1;
        }

        public void AddFragment(int obstacleIndex, Vector2 localPosition, float localRotation, float radius, byte meshId)
        {
            if (_count == _fragments.Length)
                throw new InvalidOperationException($"Debris capacity {_fragments.Length} exceeded.");

            Obstacle obstacle = _obstacles[obstacleIndex];
            obstacle.AttachedCount++;
            _fragments[_count++] = new Fragment
            {
                Position = obstacle.ToWorld(localPosition),
                Rotation = obstacle.Rotation + localRotation,
                Scale = 1f,
                // shortcut: mass ignores fragment size (all chips are the same size), add area term if sizes vary
                Mass = 1f + RandomRange(-_settings.MassJitter, _settings.MassJitter),
                Radius = radius,
                LocalPosition = localPosition,
                LocalRotation = localRotation,
                ObstacleIndex = (short)obstacleIndex,
                MeshId = meshId,
                State = FragmentState.Attached,
            };
        }

        public bool HasAttachedFragments(int obstacleIndex) =>
            obstacleIndex >= 0 && obstacleIndex < _obstacles.Count && _obstacles[obstacleIndex].AttachedCount > 0;

        public void Clear()
        {
            _count = 0;
            _obstacles.Clear();
            _hasPreviousHoleCenter = false;
        }

        public void Tick(Vector2 holeCenter, HoleSettings hole, float deltaTime)
        {
            ConsumedThisFrame = 0;
            float dt = Mathf.Min(deltaTime, MaxStep);
            if (dt <= 0f)
                return;

            for (int i = 0; i < _obstacles.Count; i++)
                _obstacles[i].Sample();

            Vector2 previousHoleCenter = _hasPreviousHoleCenter ? _previousHoleCenter : holeCenter;
            _previousHoleCenter = holeCenter;
            _hasPreviousHoleCenter = true;
            // Clamped: hit-stop slows debris time but not the hole, which would read as a huge velocity.
            Vector2 holeVelocity = Vector2.ClampMagnitude((holeCenter - previousHoleCenter) / deltaTime, _settings.MaxSpeed);

            float captureSq = hole.CaptureRadius * hole.CaptureRadius;
            float consumeSq = hole.ConsumeRadius * hole.ConsumeRadius;

            for (int i = 0; i < _count; i++)
            {
                ref Fragment f = ref _fragments[i];
                switch (f.State)
                {
                    case FragmentState.Attached:
                        Obstacle obstacle = _obstacles[f.ObstacleIndex];
                        f.Position = obstacle.ToWorld(f.LocalPosition);
                        f.Rotation = obstacle.Rotation + f.LocalRotation;
                        if ((holeCenter - f.Position).sqrMagnitude < captureSq)
                        {
                            obstacle.AttachedCount--;
                            Detach(ref f, obstacle.PointVelocity(f.LocalPosition, deltaTime));
                            if (!obstacle.IsBroken)
                            {
                                obstacle.IsBroken = true;
                                ObstacleBroken?.Invoke(f.ObstacleIndex);
                            }
                        }

                        break;

                    case FragmentState.Free:
                        Vector2 startOffset = f.Position - previousHoleCenter;
                        Integrate(ref f, holeCenter, holeVelocity, _settings, hole.ConsumeRadius, dt);
                        f.Scale = DetachScale(f.Age, _settings.DetachPop, _settings.DetachPopDuration);
                        // Swept in the hole's frame: a fast hole can jump over a piece between two frames.
                        Vector2 closest = ClosestToOrigin(startOffset, f.Position - holeCenter);
                        if (closest.sqrMagnitude < consumeSq)
                            Consume(ref f, closest, holeVelocity, hole.ConsumeRadius);
                        break;

                    case FragmentState.Consumed:
                        f.ConsumeProgress += dt / _settings.ConsumeDuration;
                        if (f.ConsumeProgress >= 1f)
                        {
                            f.State = FragmentState.Dead;
                            break;
                        }

                        // Inside the hole the piece keeps its own heading; the closing rim funnels it to the centre.
                        f.LocalPosition = Vector2.ClampMagnitude(
                            f.LocalPosition + f.Velocity * dt,
                            hole.ConsumeRadius * (1f - f.ConsumeProgress));
                        f.Position = holeCenter + f.LocalPosition;
                        f.Scale = 1f - f.ConsumeProgress;
                        f.Rotation += f.AngularVelocity * dt;
                        f.TumbleAngle += f.AngularVelocity * _settings.TumbleRatio * dt;
                        break;
                }
            }

            for (int i = 0; i < _obstacles.Count; i++)
                _obstacles[i].EndFrame();
        }

        // Attached pieces are dangerous; Free pieces inside the hole's capture radius (already being pulled in)
        // and Consumed pieces are safe for the balloon (spec §7). Stragglers left outside the capture radius stay dangerous.
        public static bool IsDangerousAt(in Fragment fragment, Vector2 holeCenter, float safeRadiusSq)
        {
            if (fragment.State == FragmentState.Attached)
                return true;
            if (fragment.State != FragmentState.Free)
                return false;
            return (fragment.Position - holeCenter).sqrMagnitude >= safeRadiusSq;
        }

        // shortcut: brute force over all fragments (~1400), add a uniform grid if profiling says so
        public bool OverlapsDangerous(Vector2 center, float radius, Vector2 holeCenter, float safeRadius)
        {
            float safeSq = safeRadius * safeRadius;
            for (int i = 0; i < _count; i++)
            {
                ref readonly Fragment f = ref _fragments[i];
                if (!IsDangerousAt(in f, holeCenter, safeSq))
                    continue;
                float reach = radius + f.Radius;
                if ((f.Position - center).sqrMagnitude < reach * reach)
                    return true;
            }

            return false;
        }

        // Offset from center to the closest dangerous piece within maxDistance; false if none.
        public bool NearestDangerous(Vector2 center, float maxDistance, Vector2 holeCenter, float safeRadius, out Vector2 offset)
        {
            offset = Vector2.zero;
            float bestSq = maxDistance * maxDistance;
            float safeSq = safeRadius * safeRadius;
            bool found = false;
            for (int i = 0; i < _count; i++)
            {
                ref readonly Fragment f = ref _fragments[i];
                if (!IsDangerousAt(in f, holeCenter, safeSq))
                    continue;
                Vector2 d = f.Position - center;
                float sq = d.sqrMagnitude;
                if (sq < bestSq)
                {
                    bestSq = sq;
                    offset = d;
                    found = true;
                }
            }

            return found;
        }

        // Deepest circle contact against any Attached fragment belonging to another obstacle (used by FallingObstacle).
        public bool FindDeepestAttachedContact(Vector2 center, float radius, int ignoreObstacleIndex, out Vector2 normal, out float penetration)
        {
            normal = Vector2.zero;
            penetration = 0f;
            bool hit = false;
            for (int i = 0; i < _count; i++)
            {
                ref readonly Fragment f = ref _fragments[i];
                if (f.State != FragmentState.Attached || f.ObstacleIndex == ignoreObstacleIndex)
                    continue;
                Vector2 delta = center - f.Position;
                float reach = radius + f.Radius;
                float distSq = delta.sqrMagnitude;
                if (distSq >= reach * reach)
                    continue;
                float dist = Mathf.Sqrt(distSq);
                float pen = reach - dist;
                if (pen <= penetration)
                    continue;
                penetration = pen;
                normal = dist > 1e-5f ? delta / dist : Vector2.up;
                hit = true;
            }

            return hit;
        }

        // 1 at rest; a quick sine bump right after detach.
        public static float DetachScale(float age, float pop, float duration) =>
            age >= duration ? 1f : 1f + pop * Mathf.Sin(Mathf.PI * Mathf.Max(0f, age) / duration);

        public static void Integrate(ref Fragment f, Vector2 holeCenter, Vector2 holeVelocity, DebrisSettings s, float consumeRadius, float dt)
        {
            Vector2 toHole = holeCenter - f.Position;
            float distance = toHole.magnitude;
            float pull = Pull(distance, consumeRadius, Reach(f.Age, s));
            // Purely central pull: damping then always bleeds angular momentum, so no stable orbit can form.
            // It builds up after the tear, so the eye catches the piece coming loose before it is sucked in.
            float buildUp = Mathf.Clamp01(f.Age / s.PullBuildUp);
            if (distance > 1e-4f)
                f.Velocity += toHole * (s.Attraction * buildUp * pull / (f.Mass * distance) * dt);

            // Near the rim drag acts relative to the moving hole, so a circling hole cannot keep pieces in orbit;
            // out of reach it acts relative to the world, so pieces left behind stop.
            Vector2 dragFrame = holeVelocity * (s.HoleGrip * pull);
            float damping = Mathf.Lerp(s.StrayDamping, s.Damping, pull);
            f.Velocity = dragFrame + (f.Velocity - dragFrame) * Mathf.Exp(-damping * dt);
            float speedSq = f.Velocity.sqrMagnitude;
            if (speedSq > s.MaxSpeed * s.MaxSpeed)
                f.Velocity *= s.MaxSpeed / Mathf.Sqrt(speedSq);

            f.Age += dt;
            f.AngularVelocity *= Mathf.Exp(-s.SpinDamping * dt);
            f.Position += f.Velocity * dt;
            f.Rotation += f.AngularVelocity * dt;
            f.TumbleAngle += f.AngularVelocity * s.TumbleRatio * dt;
        }

        // 1 at the consume radius and inside, 0 at the influence radius; strongest close to the hole.
        public static float Pull(float distance, float consumeRadius, float influenceRadius) =>
            Mathf.Sqrt(Mathf.InverseLerp(influenceRadius, consumeRadius, distance));

        // A freshly torn piece is on a long leash, so a hole snatched away still eats what it tore off.
        // The leash runs out: a permanent long reach would make debris orbit a circling hole.
        public static float Reach(float age, DebrisSettings s)
        {
            float t = Mathf.Clamp01(age / s.LeashDuration);
            return Mathf.Lerp(s.LeashRadius, s.InfluenceRadius, t * t);
        }

        public static Vector2 ClosestToOrigin(Vector2 from, Vector2 to)
        {
            Vector2 step = to - from;
            float lengthSq = step.sqrMagnitude;
            return lengthSq < 1e-8f ? to : from + step * Mathf.Clamp01(-Vector2.Dot(from, step) / lengthSq);
        }

        private void Detach(ref Fragment f, Vector2 obstacleVelocity)
        {
            float kickAngle = RandomRange(0f, 2f * Mathf.PI);
            float kick = RandomRange(0f, _settings.DetachKick);
            f.Velocity = obstacleVelocity + new Vector2(Mathf.Cos(kickAngle), Mathf.Sin(kickAngle)) * kick;
            f.AngularVelocity = RandomRange(-_settings.MaxSpin, _settings.MaxSpin);
            float tumbleAngle = RandomRange(0f, 2f * Mathf.PI);
            f.TumbleAxis = new Vector2(Mathf.Cos(tumbleAngle), Mathf.Sin(tumbleAngle));
            f.Age = 0f;
            f.State = FragmentState.Free;
            Detached?.Invoke(f.Position, f.Velocity, f.ObstacleIndex);
        }

        private void Consume(ref Fragment f, Vector2 offset, Vector2 holeVelocity, float consumeRadius)
        {
            f.LocalPosition = offset;
            // From here on relative to the hole; capped so the piece crosses the disc within its shrink time.
            f.Velocity = Vector2.ClampMagnitude(f.Velocity - holeVelocity, 2f * consumeRadius / _settings.ConsumeDuration);
            f.ConsumeProgress = 0f;
            f.State = FragmentState.Consumed;
            ConsumedThisFrame++;
        }

        private float RandomRange(float min, float max) => min + (float)_random.NextDouble() * (max - min);

        // Caches the obstacle's 2D pose once per frame and keeps last frame's pose for point velocities.
        private sealed class Obstacle
        {
            private readonly Transform _transform;
            private Vector2 _previousPosition;
            private float _previousRotation;

            public Obstacle(Transform transform)
            {
                _transform = transform;
                Sample();
                EndFrame();
            }

            public Vector2 Position { get; private set; }
            public float Rotation { get; private set; }
            public bool IsBroken { get; set; }
            public int AttachedCount { get; set; }

            private float _cos = 1f;
            private float _sin;

            public void Sample()
            {
                Position = _transform.position;
                Rotation = _transform.eulerAngles.z;
                float radians = Rotation * Mathf.Deg2Rad;
                _cos = Mathf.Cos(radians);
                _sin = Mathf.Sin(radians);
            }

            public void EndFrame()
            {
                _previousPosition = Position;
                _previousRotation = Rotation;
            }

            public Vector2 ToWorld(Vector2 local) =>
                Position + new Vector2(local.x * _cos - local.y * _sin, local.x * _sin + local.y * _cos);

            public Vector2 PointVelocity(Vector2 local, float deltaTime)
            {
                if (deltaTime <= 0f)
                    return Vector2.zero;
                Vector2 previous = _previousPosition + Rotate(local, _previousRotation);
                return (ToWorld(local) - previous) / deltaTime;
            }
        }

        private static Vector2 Rotate(Vector2 v, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
        }
    }
}
