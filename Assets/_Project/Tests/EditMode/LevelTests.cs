using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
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
