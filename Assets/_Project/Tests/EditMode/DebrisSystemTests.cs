using NUnit.Framework;
using Radial.Debris;
using Radial.Hole;
using UnityEditor;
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
        public void Pull_FullInsideConsume_ZeroBeyondInfluence_ConvexTowardHole()
        {
            Assert.That(DebrisSystem.Pull(1f, 2f, 6f, 2f), Is.EqualTo(1f));
            Assert.That(DebrisSystem.Pull(4f, 2f, 6f, 2f), Is.EqualTo(0.25f).Within(1e-5f));
            Assert.That(DebrisSystem.Pull(3f, 2f, 6f, 2f), Is.GreaterThan(DebrisSystem.Pull(4f, 2f, 6f, 2f)));
            Assert.That(DebrisSystem.Pull(7f, 2f, 6f, 2f), Is.EqualTo(0f));
        }

        [Test]
        public void Tick_DetachesOnlyAttachedFragmentsInsideCaptureRadius()
        {
            DebrisSystem debris = CreateSystem(2);
            int obstacle = debris.AddObstacle(_obstacle.transform);
            debris.AddFragment(obstacle, Vector2.zero, 0f, 0.1f);
            debris.AddFragment(obstacle, new Vector2(_hole.CaptureRadius + 0.5f, 0f), 0f, 0.1f);

            debris.Tick(new Vector2(-0.1f, 0f), _hole, Dt);

            Assert.That(debris.Fragments[0].State, Is.EqualTo(FragmentState.Free));
            Assert.That(debris.Fragments[1].State, Is.EqualTo(FragmentState.Attached));
        }

        [Test]
        public void OverlapsDangerous_FreeInsideCaptureIsSafe_StragglerOutsideIsDangerous_ConsumedAlwaysSafe()
        {
            DebrisSystem debris = CreateSystem(1);
            int obstacle = debris.AddObstacle(_obstacle.transform);
            debris.AddFragment(obstacle, Vector2.zero, 0f, 0.1f);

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
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Chip.mat");
            var renderer = new FragmentRenderer(material);
            var square = new ChipOutline(new Vector2[] { new(-0.1f, -0.1f), new(0.1f, -0.1f), new(0.1f, 0.1f), new(-0.1f, 0.1f) }, Vector2.zero);
            DebrisSystem debris = CreateSystem(Side * Side);
            int obstacle = debris.AddObstacle(_obstacle.transform);
            for (int y = 0; y < Side; y++)
            for (int x = 0; x < Side; x++)
                renderer.AddPart(debris.AddFragment(obstacle, new Vector2(x, y) * 0.22f, 0f, 0.11f), square, 1.2f, Color.white);
            debris.ObstacleBroken += _ => { };

            void Frame(int i)
            {
                // Sweep the hole back and forth across the grid: detach, fly, consume all at once.
                var hole = new Vector2(4.4f + 4f * Mathf.Sin(i * 0.1f), 0.05f * i);
                debris.Tick(hole, _hole, Dt);
                debris.OverlapsDangerous(Vector2.zero, 0.4f, hole, _hole.CaptureRadius);
                renderer.Render(debris, hole, new Vector2(4.2f, 8.9f));
            }

            for (int i = 0; i < 10; i++)
                Frame(i); // warm-up: first event invocation, JIT
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 10; i < 200; i++)
                Frame(i);
            long allocated = System.GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.That(allocated, Is.EqualTo(0), "bytes allocated over 190 frames");
        }

        [Test]
        public void ObstacleBroken_FiresOnceOnFirstDetach()
        {
            DebrisSystem debris = CreateSystem(2);
            int obstacle = debris.AddObstacle(_obstacle.transform);
            debris.AddFragment(obstacle, Vector2.zero, 0f, 0.1f);
            debris.AddFragment(obstacle, new Vector2(0.2f, 0f), 0f, 0.1f);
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
            debris.AddFragment(obstacle, Vector2.zero, 0f, 0.1f);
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
            debris.AddFragment(obstacle, new Vector2(1f, 0f), 0f, 0.1f);

            _obstacle.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            debris.Tick(FarAway, _hole, Dt);

            Assert.That(Vector2.Distance(debris.Fragments[0].Position, new Vector2(0f, 1f)), Is.LessThan(1e-4f));
        }

        [Test]
        public void Integrate_KeepsMomentumRightAfterHoleReversal()
        {
            // The hole already left to the left while the piece still flies right: real inertia overshoots
            // for several frames before arcing back instead of snapping to the hole in one frame.
            UseShippedSettings();
            Fragment f = FreeFragment(Vector2.zero, new Vector2(15f, 0f));
            var hole = new Vector2(-_hole.CaptureRadius, 0f);

            for (int i = 0; i < 5; i++)
                DebrisSystem.Integrate(ref f, hole, _settings, _hole.ConsumeRadius, Dt);

            Assert.That(f.Velocity.x, Is.GreaterThan(0f), "Direction must change gradually, not snap to the hole.");
            Assert.That(f.Position.x, Is.GreaterThan(0.35f), "Piece should visibly overshoot before curving back.");
        }

        [Test]
        public void Integrate_PullsRestingFragmentTowardHole()
        {
            Fragment f = FreeFragment(new Vector2(_hole.CaptureRadius, 0f), Vector2.zero);

            for (int i = 0; i < 10; i++)
                DebrisSystem.Integrate(ref f, Vector2.zero, _settings, _hole.ConsumeRadius, Dt);

            Assert.That(f.Position.magnitude, Is.LessThan(_hole.CaptureRadius - 0.2f));
        }

        // Regression: a constant tangential (swirl) force balanced by damping produced stable orbits outside
        // the consume radius, so light fragments circled the hole forever.
        [TestCase(0.65f, 1.5f, -8f)]
        [TestCase(0.65f, 1f, -15f)]
        [TestCase(1f, 2f, 3f)]
        [TestCase(1.35f, 3f, 15f)]
        public void Integrate_FlyingFragmentIsEatenOrStopsButNeverOrbits(float mass, float startRadius, float tangentialSpeed)
        {
            Fragment f = FreeFragment(new Vector2(startRadius, 0f), new Vector2(0f, tangentialSpeed));
            f.Mass = mass;

            float closest = float.MaxValue;
            for (int i = 0; i < 5 * 60; i++)
            {
                DebrisSystem.Integrate(ref f, Vector2.zero, _settings, _hole.ConsumeRadius, Dt);
                closest = Mathf.Min(closest, f.Position.magnitude);
            }

            Assert.That(closest < _hole.ConsumeRadius || f.Velocity.magnitude < 0.01f, Is.True,
                $"Still orbiting at {f.Position.magnitude} u, {f.Velocity.magnitude} u/s.");
        }

        [Test]
        public void Integrate_ParkedStragglerStopsSpinning()
        {
            Fragment f = FreeFragment(new Vector2(_settings.InfluenceRadius + 1f, 0f), Vector2.zero);
            f.AngularVelocity = _settings.MaxSpin;

            for (int i = 0; i < 5 * 60; i++)
                DebrisSystem.Integrate(ref f, Vector2.zero, _settings, _hole.ConsumeRadius, Dt);

            Assert.That(Mathf.Abs(f.AngularVelocity), Is.LessThan(5f));
        }

        [Test]
        public void Integrate_NoPullBeyondInfluenceRadius()
        {
            Fragment f = FreeFragment(new Vector2(_settings.InfluenceRadius + 1f, 0f), Vector2.zero);

            DebrisSystem.Integrate(ref f, Vector2.zero, _settings, _hole.ConsumeRadius, Dt);

            Assert.That(f.Velocity, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void Consume_MakesFragmentSafeThenDeadAfterDuration()
        {
            DebrisSystem debris = CreateSystem(1);
            int obstacle = debris.AddObstacle(_obstacle.transform);
            debris.AddFragment(obstacle, Vector2.zero, 0f, 0.1f);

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

        // Regression: with a screen-wide pull, pieces circled after a circling hole forever and were never eaten.
        [TestCase(1f, 3f)]
        [TestCase(1.5f, 2f)]
        [TestCase(1.5f, 3f)]
        [TestCase(2f, 2f)]
        [TestCase(2.5f, 2f)]
        public void Tick_CirclingHoleDoesNotDragDebrisAlong(float circleRadius, float turnsPerSecond)
        {
            UseShippedSettings();
            DebrisSystem debris = CreateWall(34, 34);
            const float Duration = 3f;

            for (float t = 0f; t < Duration; t += Dt)
            {
                float angle = 2f * Mathf.PI * turnsPerSecond * t;
                debris.Tick(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * circleRadius, _hole, Dt);
            }

            Count(debris, out int detached, out _, out int chasing);
            Assert.That(detached, Is.GreaterThan(200));
            Assert.That(chasing, Is.LessThan(0.03f * detached), $"{chasing} of {detached} pieces still chase the hole.");
        }

        // 12 u/s = brisk finger drag (90th percentile of hole speed in the reference video). Faster flicks may leave a trail.
        [Test]
        public void Tick_OneBriskSwipeClearsItsPath()
        {
            UseShippedSettings();
            DebrisSystem debris = CreateWall(38, 10);

            for (float t = 0f; t < 1f; t += Dt)
                debris.Tick(new Vector2(Mathf.Min(-3.5f + 12f * t, 3.5f), 0f), _hole, Dt);

            Count(debris, out int detached, out int eaten, out _);
            Assert.That(eaten, Is.GreaterThan(0.85f * detached), $"Only {eaten} of {detached} pieces eaten.");
        }

        [Test]
        public void Tick_PieceFlightIsSlowEnoughToFollowByEye()
        {
            UseShippedSettings();
            DebrisSystem debris = CreateSystem(1);
            int obstacle = debris.AddObstacle(_obstacle.transform);
            debris.AddFragment(obstacle, Vector2.zero, 0f, 0.1f);
            var hole = new Vector2(0f, -_hole.CaptureRadius + 0.05f);

            int frames = 0;
            while (debris.Fragments[0].State != FragmentState.Consumed && frames < 120)
            {
                debris.Tick(hole, _hole, Dt);
                frames++;
            }

            Assert.That(frames * Dt, Is.InRange(0.11f, 0.5f), "Seconds from tearing off to the rim.");
        }

        [TestCase(40f)]
        [TestCase(60f)]
        public void Tick_FastSnatchDropsOuterStragglersInsteadOfChasingAcrossScreen(float speed)
        {
            UseShippedSettings();
            DebrisSystem debris = CreateWall(38, 10);
            Vector2 away = new Vector2(-0.6f, -0.8f);

            for (int frame = 0; frame < 120; frame++)
                debris.Tick(away * Mathf.Min(Mathf.Max(0, frame - 3) * speed * Dt, 6f), _hole, Dt);

            Count(debris, out int detached, out int eaten, out int chasing);
            Assert.That(detached, Is.GreaterThan(100));
            Assert.That(eaten, Is.GreaterThan(0.25f * detached), "Pieces right under the hole should still be eaten.");
            Assert.That(chasing, Is.EqualTo(0), "Dropped outer pieces must settle naturally instead of chasing across the screen.");
        }

        [Test]
        public void Integrate_PieceOutOfReachCoastsSmoothlyToRest()
        {
            UseShippedSettings();
            var start = new Vector2(_settings.InfluenceRadius + 0.1f, 0f);
            Fragment f = FreeFragment(start, new Vector2(12f, 0f));

            // Heavy air drag: still moving after 0.1 s (no instant freeze), settled after 2 s.
            for (int i = 0; i < 6; i++)
                DebrisSystem.Integrate(ref f, Vector2.zero, _settings, _hole.ConsumeRadius, Dt);
            Assert.That(f.Velocity.magnitude, Is.GreaterThan(2f));

            for (int i = 6; i < 120; i++)
                DebrisSystem.Integrate(ref f, Vector2.zero, _settings, _hole.ConsumeRadius, Dt);
            Assert.That(f.Velocity.magnitude, Is.LessThan(0.05f));
        }

        [Test]
        public void Tick_FastHoleConsumesPieceItJumpsOver()
        {
            DebrisSystem debris = CreateSystem(1);
            int obstacle = debris.AddObstacle(_obstacle.transform);
            debris.AddFragment(obstacle, Vector2.zero, 0f, 0.1f);
            debris.Tick(new Vector2(0.1f - _hole.CaptureRadius, 0f), _hole, Dt); // detach

            debris.Tick(new Vector2(_hole.CaptureRadius - 0.1f, 0f), _hole, Dt); // both ends of the step are outside the consume radius

            Assert.That(debris.Fragments[0].State, Is.EqualTo(FragmentState.Consumed));
        }

        [Test]
        public void Consumed_StaysInsideMovingHoleWithoutSnappingToItsCentre()
        {
            DebrisSystem debris = CreateSystem(1);
            int obstacle = debris.AddObstacle(_obstacle.transform);
            debris.AddFragment(obstacle, Vector2.zero, 0f, 0.1f);
            var hole = new Vector2(0.1f - _hole.CaptureRadius, 0f);
            for (int i = 0; i < 60 && debris.Fragments[0].State != FragmentState.Consumed; i++)
                debris.Tick(hole, _hole, Dt);
            Assert.That(debris.Fragments[0].State, Is.EqualTo(FragmentState.Consumed));

            hole += new Vector2(-0.3f, 0f);
            debris.Tick(hole, _hole, Dt);

            float offset = Vector2.Distance(debris.Fragments[0].Position, hole);
            Assert.That(offset, Is.LessThanOrEqualTo(_hole.ConsumeRadius));
            Assert.That(offset, Is.GreaterThan(0.1f));
        }

        private DebrisSystem CreateSystem(int capacity) => new(_settings, capacity);

        // Copies, because TearDown destroys the instances.
        private void UseShippedSettings()
        {
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_hole);
            _settings = Object.Instantiate(AssetDatabase.LoadAssetAtPath<DebrisSettings>("Assets/_Project/Configs/Settings/DebrisSettings.asset"));
            _hole = Object.Instantiate(AssetDatabase.LoadAssetAtPath<HoleSettings>("Assets/_Project/Configs/Settings/HoleSettings.asset"));
        }

        private DebrisSystem CreateWall(int columns, int rows)
        {
            const float Cell = 0.22f;
            DebrisSystem debris = CreateSystem(columns * rows);
            int obstacle = debris.AddObstacle(_obstacle.transform);
            for (int y = 0; y < rows; y++)
            for (int x = 0; x < columns; x++)
                debris.AddFragment(obstacle, new Vector2(x - 0.5f * (columns - 1), y - 0.5f * (rows - 1)) * Cell, 0f, 0.5f * Cell);
            return debris;
        }

        // Chasing = older than 0.5 s, still not eaten, and still flying fast.
        private void Count(DebrisSystem debris, out int detached, out int eaten, out int chasing)
        {
            detached = eaten = chasing = 0;
            foreach (Fragment f in debris.Fragments)
            {
                if (f.State == FragmentState.Attached)
                    continue;
                detached++;
                if (f.State != FragmentState.Free)
                    eaten++;
                else if (f.Age > 0.5f && f.Velocity.magnitude > 2f)
                    chasing++;
            }
        }

        private static Fragment FreeFragment(Vector2 position, Vector2 velocity) => new()
        {
            Position = position,
            Velocity = velocity,
            Mass = 1f,
            Scale = 1f,
            Age = 1f,
            State = FragmentState.Free,
        };
    }
}
