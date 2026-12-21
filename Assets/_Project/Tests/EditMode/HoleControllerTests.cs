using NUnit.Framework;
using Radial.Hole;
using UnityEngine;

namespace Radial.Tests
{
    public sealed class HoleControllerTests
    {
        [Test]
        public void Follow_IsFrameRateIndependent()
        {
            Vector2 target = new(4f, -2f);
            Vector2 oneStep = HoleController.Follow(Vector2.zero, target, 30f, 0.1f);

            Vector2 manySteps = Vector2.zero;
            for (int i = 0; i < 10; i++)
                manySteps = HoleController.Follow(manySteps, target, 30f, 0.01f);

            Assert.That(Vector2.Distance(oneStep, manySteps), Is.LessThan(1e-4f));
        }

        [Test]
        public void Follow_ReachesTargetWithinFewFramesAtDefaultSharpness()
        {
            Vector2 target = new(1f, 0f);
            Vector2 current = Vector2.zero;
            for (int i = 0; i < 12; i++)
                current = HoleController.Follow(current, target, 30f, 1f / 60f);

            Assert.That(Vector2.Distance(current, target), Is.LessThan(0.01f));
        }

        [Test]
        public void ClampToBounds_KeepsDiscInsideView()
        {
            Vector2 clamped = HoleController.ClampToBounds(new Vector2(10f, -10f), new Vector2(3f, 5f), 0.5f);

            Assert.That(clamped, Is.EqualTo(new Vector2(2.5f, -4.5f)));
        }

        [Test]
        public void ClampToBounds_MarginLargerThanView_CentersOnAxis()
        {
            Vector2 clamped = HoleController.ClampToBounds(new Vector2(1f, 1f), new Vector2(0.2f, 5f), 0.5f);

            Assert.That(clamped, Is.EqualTo(new Vector2(0f, 1f)));
        }
    }
}
