using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Radial.Debris;
using Radial.Hole;
using Radial.Levels;
using Radial.Obstacles;
using UnityEngine;

namespace Radial.Tests
{
    public sealed class LevelTests
    {
        [Test]
        public void Build_StacksBlocksByHeight_ReturnsTopAsFinish()
        {
            var prefab = new GameObject("Block");
            var root = new GameObject("Level");
            var a = Block(prefab, 10f);
            var b = Block(prefab, 6f);
            float finish = LevelBuilder.Build(new[] { a, b }, 4f, root.transform);

            Assert.That(finish, Is.EqualTo(20f));
            Assert.That(root.transform.childCount, Is.EqualTo(2));
            Assert.That(root.transform.GetChild(1).position.y, Is.EqualTo(14f));

            Object.DestroyImmediate(root);
            Object.DestroyImmediate(prefab);
            Object.DestroyImmediate(a);
            Object.DestroyImmediate(b);
        }

        [Test]
        public void CircleOverlapsBox_RespectsBoxRotation()
        {
            var half = new Vector2(2f, 0.25f);
            // A point 1.5 above the centre misses the flat bar but hits it rotated by 90°.
            Assert.That(SolidObstacle.CircleOverlapsBox(new Vector2(0f, 1.5f), 0.4f, Vector2.zero, 0f, half), Is.False);
            Assert.That(SolidObstacle.CircleOverlapsBox(new Vector2(0f, 1.5f), 0.4f, Vector2.zero, 90f, half), Is.True);
            Assert.That(SolidObstacle.CircleOverlapsBox(new Vector2(2.3f, 0f), 0.4f, Vector2.zero, 0f, half), Is.True, "edge");
        }

        [Test]
        public void FallingObstacle_RollsDownAngledRamp_AndDropsWhenSupportIsEaten()
        {
            var rampObj = new GameObject("Ramp");
            rampObj.transform.position = new Vector3(0f, 0f, 0f);
            rampObj.transform.rotation = Quaternion.Euler(0f, 0f, -20f);
            rampObj.transform.localScale = new Vector3(6f, 0.4f, 1.2f);
            var ramp = rampObj.AddComponent<SolidObstacle>();

            var ballObj = new GameObject("Ball");
            ballObj.transform.position = new Vector3(-1f, 1.4f, 0f);
            var ball = ballObj.AddComponent<FallingObstacle>();
            InvokeAwake(ball);

            var bodies = new[] { ball };
            var solids = new[] { ramp };

            // Off-screen: stays idle.
            FallingObstacle.StepAll(bodies, solids, null, cameraTopY: -5f, cameraBottomY: -20f, deltaTime: 1f / 60f);
            Assert.That(ball.IsActive, Is.False);
            Assert.That(ballObj.transform.position.x, Is.EqualTo(-1f).Within(1e-4f));

            // Active: lands on the downward-sloping ramp and rolls to the right.
            for (int i = 0; i < 60; i++)
                FallingObstacle.StepAll(bodies, solids, null, cameraTopY: 10f, cameraBottomY: -20f, deltaTime: 1f / 60f);

            Assert.That(ball.IsActive, Is.True);
            Assert.That(ballObj.transform.position.x, Is.GreaterThan(-0.3f), "ball should roll down the sloped ramp");
            Assert.That(ball.AngularVelocity, Is.LessThan(-10f), "ball should spin clockwise rolling right");

            // Reset restores exact start pose and state.
            ball.ResetBody();
            Assert.That(ball.IsActive, Is.False);
            Assert.That(ballObj.transform.position.x, Is.EqualTo(-1f).Within(1e-4f));
            Assert.That(ballObj.transform.position.y, Is.EqualTo(1.4f).Within(1e-4f));

            // Resting on a destructible shelf: stays up while intact, falls when shelf pieces are eaten.
            var settings = ScriptableObject.CreateInstance<DebrisSettings>();
            var hole = ScriptableObject.CreateInstance<HoleSettings>();
            var shelfObj = new GameObject("Shelf");
            shelfObj.transform.position = Vector3.zero;
            var debris = new DebrisSystem(settings, 16);
            int shelfIdx = debris.AddObstacle(shelfObj.transform);
            for (int x = -3; x <= 3; x++)
                debris.AddFragment(shelfIdx, new Vector2(x * 0.22f, 0f), 0f, 0.11f, 0);

            ballObj.transform.position = new Vector3(0f, 1.0f, 0f);
            InvokeAwake(ball);
            for (int i = 0; i < 45; i++)
                FallingObstacle.StepAll(bodies, null, debris, cameraTopY: 10f, cameraBottomY: -20f, deltaTime: 1f / 60f);

            float restedY = ballObj.transform.position.y;
            Assert.That(restedY, Is.GreaterThan(0.85f), "ball should rest on intact shelf fragments");

            // Hole eats the shelf underneath.
            debris.Tick(Vector2.zero, hole, 1f / 60f);
            for (int i = 0; i < 30; i++)
                FallingObstacle.StepAll(bodies, null, debris, cameraTopY: 10f, cameraBottomY: -20f, deltaTime: 1f / 60f);

            Assert.That(ballObj.transform.position.y, Is.LessThan(restedY - 0.5f), "ball should fall once shelf support is eaten");

            Object.DestroyImmediate(rampObj);
            Object.DestroyImmediate(ballObj);
            Object.DestroyImmediate(shelfObj);
            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(hole);
        }

        private static void InvokeAwake(object target) =>
            target.GetType().GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(target, null);

        [Test]
        public void Rotator_WaitsUntilNearScreen_AndResetRestoresPose()
        {
            var go = new GameObject("Spinner");
            go.transform.position = new Vector3(0f, 20f, 0f);
            var rotator = go.AddComponent<Rotator>();
            // EditMode doesn't run Awake, which captures the start pose.
            typeof(ObstacleMotion).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(rotator, null);

            rotator.Tick(cameraTopY: 10f, deltaTime: 1f);
            Assert.That(go.transform.eulerAngles.z, Is.EqualTo(0f), "off screen: idle");

            rotator.Tick(cameraTopY: 19f, deltaTime: 1f);
            Assert.That(go.transform.eulerAngles.z, Is.EqualTo(60f).Within(1e-3f));

            rotator.ResetMotion();
            Assert.That(go.transform.eulerAngles.z, Is.EqualTo(0f).Within(1e-3f));
            Object.DestroyImmediate(go);
        }

        [Test]
        public void Generate_SameSeedSameBlocks_SlotsFollowTemplateDifficulty()
        {
            var easy = new[] { Block(null, 1f, Difficulty.Easy), Block(null, 1f, Difficulty.Easy) };
            var hard = new[] { Block(null, 1f, Difficulty.Hard), Block(null, 1f, Difficulty.Hard) };
            var library = ScriptableObject.CreateInstance<BlockLibrary>();
            SetField(library, "_blocks", new[] { easy[0], hard[0], easy[1], hard[1] });
            var template = ScriptableObject.CreateInstance<DifficultyTemplate>();
            SetField(template, "_slots", new[] { Difficulty.Easy, Difficulty.Hard });
            var templates = new[] { template };

            var first = new List<BlockDefinition>();
            var second = new List<BlockDefinition>();
            LevelGenerator.Generate(7, library, templates, 5, first);
            LevelGenerator.Generate(7, library, templates, 5, second);

            Assert.That(second, Is.EqualTo(first), "same seed");
            Assert.That(first.Count, Is.EqualTo(5), "template repeats until the level is long enough");
            for (int i = 0; i < first.Count; i++)
                Assert.That(first[i].Difficulty, Is.EqualTo(i % 2 == 0 ? Difficulty.Easy : Difficulty.Hard));

            bool anyDifferent = false;
            for (int seed = 8; seed < 20 && !anyDifferent; seed++)
            {
                LevelGenerator.Generate(seed, library, templates, 5, second);
                anyDifferent = !second.SequenceEqual(first);
            }

            Assert.That(anyDifferent, Is.True, "other seeds give other combinations");
        }

        [Test]
        public void Progression_StaticLevelsFirst_ThenGenerated()
        {
            var easy = Block(null, 1f, Difficulty.Easy);
            var authored = Block(null, 1f, Difficulty.Hard);
            var level = ScriptableObject.CreateInstance<LevelDefinition>();
            SetField(level, "_startY", 2f);
            SetField(level, "_blocks", new[] { authored });
            var library = ScriptableObject.CreateInstance<BlockLibrary>();
            SetField(library, "_blocks", new[] { easy });
            var template = ScriptableObject.CreateInstance<DifficultyTemplate>();
            SetField(template, "_slots", new[] { Difficulty.Easy });
            var progression = ScriptableObject.CreateInstance<LevelProgression>();
            SetField(progression, "_staticLevels", new[] { level });
            SetField(progression, "_library", library);
            SetField(progression, "_templates", new[] { template });

            var blocks = new List<BlockDefinition>();
            Assert.That(progression.GetBlocks(1, blocks), Is.EqualTo(2f));
            Assert.That(blocks, Is.EqualTo(new[] { authored }));

            progression.GetBlocks(2, blocks);
            Assert.That(blocks, Is.EqualTo(new[] { easy, easy, easy }));
        }

        private static BlockDefinition Block(GameObject prefab, float height, Difficulty difficulty = Difficulty.Easy)
        {
            var block = ScriptableObject.CreateInstance<BlockDefinition>();
            SetField(block, "_prefab", prefab);
            SetField(block, "_height", height);
            SetField(block, "_difficulty", difficulty);
            return block;
        }

        private static void SetField(object target, string name, object value) =>
            target.GetType().GetField(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .SetValue(target, value);
    }
}
