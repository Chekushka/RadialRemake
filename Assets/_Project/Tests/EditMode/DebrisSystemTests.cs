using NUnit.Framework;
using Radial.Debris;
using Radial.Hole;
using UnityEngine;

namespace Radial.Tests
{
    public sealed class DebrisSystemTests
    {
        private const float Dt = 1f / 60f;
        private static readonly Vector2 FarAway = new(1000f, 1000f);

        private DebrisSettings _settings;
        private HoleSettings _hole;
        private GameObject _obstacle;

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<DebrisSettings>();
            _hole = ScriptableObject.CreateInstance<HoleSettings>();
            _obstacle = new GameObject("Obstacle");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_hole);
            Object.DestroyImmediate(_obstacle);
        }

        [Test]
        public void Falloff_FullInsideCapture_ZeroBeyondInfluence_LinearBetween()
        {
            Assert.That(DebrisSystem.Falloff(1f, 2f, 6f), Is.EqualTo(1f));
            Assert.That(DebrisSystem.Falloff(4f, 2f, 6f), Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(DebrisSystem.Falloff(7f, 2f, 6f), Is.EqualTo(0f));
        }

        [Test]
        public void Tick_DetachesOnlyAttachedFragmentsInsideCaptureRadius()
        {
            DebrisSystem debris = CreateSystem(2);
            int obstacle = debris.AddObstacle(_obstacle.transform);
            debris.AddFragment(obstacle, Vector2.zero, 0f, 0.1f, 0);
            debris.AddFragment(obstacle, new Vector2(_hole.CaptureRadius + 0.5f, 0f), 0f, 0.1f, 0);

            debris.Tick(new Vector2(-0.1f, 0f), _hole, Dt);

            Assert.That(debris.Fragments[0].State, Is.EqualTo(FragmentState.Free));
            Assert.That(debris.Fragments[1].State, Is.EqualTo(FragmentState.Attached));
        }

        [Test]
        public void OverlapsDangerous_FreeInsideCaptureIsSafe_StragglerOutsideIsDangerous_ConsumedAlwaysSafe()
        {
            DebrisSystem debris = CreateSystem(1);
            int obstacle = debris.AddObstacle(_obstacle.transform);
            debris.AddFragment(obstacle, Vector2.zero, 0f, 0.1f, 0);

            Assert.That(debris.OverlapsDangerous(new Vector2(0.45f, 0f), 0.4f, FarAway, _hole.CaptureRadius), Is.True, "attached");
            Assert.That(debris.OverlapsDangerous(new Vector2(0.55f, 0f), 0.4f, FarAway, _hole.CaptureRadius), Is.False, "out of reach");

            debris.Tick(new Vector2(0f, 1.0f), _hole, Dt); // inside capture radius, outside consume radius: detach
            Assert.That(debris.Fragments[0].State, Is.EqualTo(FragmentState.Free));
            Assert.That(debris.OverlapsDangerous(debris.Fragments[0].Position, 0.4f, new Vector2(0f, 1.0f), _hole.CaptureRadius),
                Is.False, "free inside capture radius is safe");
            Assert.That(debris.NearestDangerous(debris.Fragments[0].Position, 2.5f, new Vector2(0f, 1.0f), _hole.CaptureRadius, out _),
                Is.False, "nearest threat ignores safe free fragment");
            Assert.That(debris.OverlapsDangerous(debris.Fragments[0].Position, 0.4f, FarAway, _hole.CaptureRadius),
                Is.True, "free straggler left outside capture radius is dangerous");

            debris.Tick(debris.Fragments[0].Position, _hole, Dt); // inside consume radius

            Assert.That(debris.Fragments[0].State, Is.EqualTo(FragmentState.Consumed));
            Assert.That(debris.OverlapsDangerous(debris.Fragments[0].Position, 0.4f, FarAway, _hole.CaptureRadius), Is.False, "consumed always safe");
        }

        [Test]
        public void HotPath_TickCollideRender_AllocatesNothingPerFrame()
        {
            const int Side = 40; // 1600 chips, above one 1023-instance batch
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };
            var renderer = new FragmentRenderer(Side * Side);
            byte mesh = renderer.RegisterBatch(Resources.GetBuiltinResource<Mesh>("Cube.fbx"), material);
            DebrisSystem debris = CreateSystem(Side * Side);
            int obstacle = debris.AddObstacle(_obstacle.transform);
            for (int y = 0; y < Side; y++)
            for (int x = 0; x < Side; x++)
                debris.AddFragment(obstacle, new Vector2(x, y) * 0.22f, 0f, 0.11f, mesh);
            debris.ObstacleBroken += _ => { };

            void Frame(int i)
            {
                // Sweep the hole back and forth across the grid: detach, fly, consume all at once.
                var hole = new Vector2(4.4f + 4f * Mathf.Sin(i * 0.1f), 0.05f * i);
                debris.Tick(hole, _hole, Dt);
                debris.OverlapsDangerous(Vector2.zero, 0.4f, hole, _hole.CaptureRadius);
                renderer.Render(debris);
            }

            for (int i = 0; i < 10; i++)
                Frame(i); // warm-up: first event invocation, JIT
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 10; i < 200; i++)
                Frame(i);
            long allocated = System.GC.GetAllocatedBytesForCurrentThread() - before;

            Object.DestroyImmediate(material);
            Assert.That(allocated, Is.EqualTo(0), "bytes allocated over 190 frames");
        }

        [Test]
        public void ObstacleBroken_FiresOnceOnFirstDetach()
        {
            DebrisSystem debris = CreateSystem(2);
            int obstacle = debris.AddObstacle(_obstacle.transform);
            debris.AddFragment(obstacle, Vector2.zero, 0f, 0.1f, 0);
            debris.AddFragment(obstacle, new Vector2(0.2f, 0f), 0f, 0.1f, 0);
            int fired = 0;
            debris.ObstacleBroken += _ => fired++;

            debris.Tick(FarAway, _hole, Dt);
            Assert.That(debris.IsObstacleBroken(obstacle), Is.False);

            debris.Tick(Vector2.zero, _hole, Dt);
            debris.Tick(Vector2.zero, _hole, Dt);

            Assert.That(fired, Is.EqualTo(1));
            Assert.That(debris.IsObstacleBroken(obstacle), Is.True);
        }

        [Test]
        public void Detach_InheritsObstaclePointVelocity()
        {
            DebrisSystem debris = CreateSystem(1);
            int obstacle = debris.AddObstacle(_obstacle.transform);
            debris.AddFragment(obstacle, Vector2.zero, 0f, 0.1f, 0);
            debris.Tick(FarAway, _hole, Dt);

            _obstacle.transform.position = new Vector3(0.1f, 0f, 0f); // 6 units/s at 60 fps
            debris.Tick(new Vector2(0.1f, -1f), _hole, Dt);

            Fragment f = debris.Fragments[0];
            Assert.That(f.State, Is.EqualTo(FragmentState.Free));
            Assert.That(f.Velocity.x, Is.EqualTo(6f).Within(_settings.DetachKick + 0.5f));
        }

        [Test]
        public void Attached_FollowsRotatingObstacle()
        {
            DebrisSystem debris = CreateSystem(1);
            int obstacle = debris.AddObstacle(_obstacle.transform);
            debris.AddFragment(obstacle, new Vector2(1f, 0f), 0f, 0.1f, 0);

            _obstacle.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            debris.Tick(FarAway, _hole, Dt);

            Assert.That(Vector2.Distance(debris.Fragments[0].Position, new Vector2(0f, 1f)), Is.LessThan(1e-4f));
        }

        [Test]
        public void Integrate_KeepsMomentumRightAfterHoleReversal()
        {
            Fragment f = FreeFragment(Vector2.zero, new Vector2(10f, 0f));

            DebrisSystem.Integrate(ref f, new Vector2(-1f, 0f), _settings, _hole.CaptureRadius, Dt);

            Assert.That(f.Velocity.x, Is.GreaterThan(8f), "Direction must change gradually, not snap to the hole.");
        }

        [Test]
        public void Integrate_PullsRestingFragmentTowardHole()
        {
            Fragment f = FreeFragment(new Vector2(3f, 0f), Vector2.zero);

            for (int i = 0; i < 30; i++)
                DebrisSystem.Integrate(ref f, Vector2.zero, _settings, _hole.CaptureRadius, Dt);

            Assert.That(f.Position.magnitude, Is.LessThan(2.5f));
        }

        // Regression: a constant tangential (swirl) force balanced by damping produced stable orbits outside
        // the consume radius, so light fragments circled the hole forever.
        [TestCase(0.65f, 1.5f, -8f)]
        [TestCase(0.65f, 1f, -15f)]
        [TestCase(1f, 2f, 3f)]
        [TestCase(1.35f, 3f, 15f)]
        public void Integrate_OrbitingFragmentAlwaysReachesConsumeRadius(float mass, float startRadius, float tangentialSpeed)
        {
            Fragment f = FreeFragment(new Vector2(startRadius, 0f), new Vector2(0f, tangentialSpeed));
            f.Mass = mass;

            float closest = float.MaxValue;
            for (int i = 0; i < 5 * 60; i++)
            {
                DebrisSystem.Integrate(ref f, Vector2.zero, _settings, _hole.CaptureRadius, Dt);
                closest = Mathf.Min(closest, f.Position.magnitude);
            }

            Assert.That(closest, Is.LessThan(_hole.ConsumeRadius), "Fragment got stuck in a stable orbit.");
        }

        [Test]
        public void Integrate_ParkedStragglerStopsSpinning()
        {
            Fragment f = FreeFragment(new Vector2(_settings.InfluenceRadius + 1f, 0f), Vector2.zero);
            f.AngularVelocity = _settings.MaxSpin;

            for (int i = 0; i < 5 * 60; i++)
                DebrisSystem.Integrate(ref f, Vector2.zero, _settings, _hole.CaptureRadius, Dt);

            Assert.That(Mathf.Abs(f.AngularVelocity), Is.LessThan(5f));
        }

        [Test]
        public void Integrate_NoPullBeyondInfluenceRadius()
        {
            Fragment f = FreeFragment(new Vector2(_settings.InfluenceRadius + 1f, 0f), Vector2.zero);

            DebrisSystem.Integrate(ref f, Vector2.zero, _settings, _hole.CaptureRadius, Dt);

            Assert.That(f.Velocity, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void Consume_MakesFragmentSafeThenDeadAfterDuration()
        {
            DebrisSystem debris = CreateSystem(1);
            int obstacle = debris.AddObstacle(_obstacle.transform);
            debris.AddFragment(obstacle, Vector2.zero, 0f, 0.1f, 0);

            debris.Tick(Vector2.zero, _hole, Dt); // detach
            debris.Tick(Vector2.zero, _hole, Dt); // inside consume radius

            Assert.That(debris.Fragments[0].State, Is.EqualTo(FragmentState.Consumed));
            Assert.That(debris.Fragments[0].IsDangerous, Is.False);
            Assert.That(debris.ConsumedThisFrame, Is.EqualTo(1));

            int frames = Mathf.CeilToInt(_settings.ConsumeDuration / Dt) + 1;
            for (int i = 0; i < frames; i++)
                debris.Tick(Vector2.zero, _hole, Dt);

            Assert.That(debris.Fragments[0].State, Is.EqualTo(FragmentState.Dead));
        }

        private DebrisSystem CreateSystem(int capacity) => new(_settings, capacity);

        private static Fragment FreeFragment(Vector2 position, Vector2 velocity) => new()
        {
            Position = position,
            Velocity = velocity,
            Mass = 1f,
            Scale = 1f,
            State = FragmentState.Free,
        };
    }
}
