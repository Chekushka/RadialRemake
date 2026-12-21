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
            var level = ScriptableObject.CreateInstance<LevelDefinition>();
            SetField(level, "_startY", 4f);
            SetField(level, "_blocks", new[] { a, b });

            float finish = LevelBuilder.Build(level, root.transform);

            Assert.That(finish, Is.EqualTo(20f));
            Assert.That(root.transform.childCount, Is.EqualTo(2));
            Assert.That(root.transform.GetChild(1).position.y, Is.EqualTo(14f));

            Object.DestroyImmediate(root);
            Object.DestroyImmediate(prefab);
            Object.DestroyImmediate(level);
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

        private static BlockDefinition Block(GameObject prefab, float height)
        {
            var block = ScriptableObject.CreateInstance<BlockDefinition>();
            SetField(block, "_prefab", prefab);
            SetField(block, "_height", height);
            return block;
        }

        private static void SetField(object target, string name, object value) =>
            target.GetType().GetField(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .SetValue(target, value);
    }
}
