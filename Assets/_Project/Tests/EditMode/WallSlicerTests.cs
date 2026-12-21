using NUnit.Framework;
using Radial.Editor;
using UnityEngine;

namespace Radial.Tests
{
    public sealed class WallSlicerTests
    {
        [Test]
        public void ComputeLayout_FillsWallExactlyWithEqualCells()
        {
            Vector2 size = new(6.5f, 2.6f);

            WallSlicer.Layout layout = WallSlicer.ComputeLayout(size, 0.22f);

            Assert.That(layout.Columns, Is.EqualTo(30));
            Assert.That(layout.Rows, Is.EqualTo(12));
            Assert.That(layout.CellSize.x * layout.Columns, Is.EqualTo(size.x).Within(1e-5f));
            Assert.That(layout.CellSize.y * layout.Rows, Is.EqualTo(size.y).Within(1e-5f));
        }

        [Test]
        public void ComputeLayout_TinyWall_StillOneCell()
        {
            WallSlicer.Layout layout = WallSlicer.ComputeLayout(new Vector2(0.05f, 0.05f), 0.22f);

            Assert.That(layout.Columns, Is.EqualTo(1));
            Assert.That(layout.Rows, Is.EqualTo(1));
        }

        [Test]
        public void ShapeCells_EveryShapeKeepsSomeCells_OnlyRectangleKeepsAll(
            [Values] Radial.Obstacles.ObstacleShape shape)
        {
            Vector2 size = new(3.08f, 3.08f);
            WallSlicer.Layout layout = WallSlicer.ComputeLayout(size, 0.22f);

            bool[] kept = WallSlicer.ShapeCells(size, layout, shape);
            int count = System.Array.FindAll(kept, k => k).Length;

            Assert.That(count, Is.GreaterThan(kept.Length / 8), "shape too thin to read");
            if (shape == Radial.Obstacles.ObstacleShape.Rectangle)
                Assert.That(count, Is.EqualTo(kept.Length));
            else
                Assert.That(count, Is.LessThan(kept.Length), "mask had no effect");
        }

        [Test]
        public void ShapeMask_CircleKeepsCentreDropsCorner_RingDropsCentre()
        {
            Vector2 half = new(1f, 1f);
            Assert.That(Radial.Obstacles.ShapeMask.Contains(Radial.Obstacles.ObstacleShape.Circle, Vector2.zero, half), Is.True);
            Assert.That(Radial.Obstacles.ShapeMask.Contains(Radial.Obstacles.ObstacleShape.Circle, new Vector2(0.9f, 0.9f), half), Is.False);
            Assert.That(Radial.Obstacles.ShapeMask.Contains(Radial.Obstacles.ObstacleShape.Ring, Vector2.zero, half), Is.False);
            Assert.That(Radial.Obstacles.ShapeMask.Contains(Radial.Obstacles.ObstacleShape.Star, new Vector2(0f, 0.95f), half), Is.True, "star tip");
        }

        [Test]
        public void CellsMesh_SkipsInnerFaces()
        {
            Vector2 size = new(2f, 1f);
            WallSlicer.Layout layout = WallSlicer.ComputeLayout(size, 1f); // 2 x 1 cells

            Mesh mesh = WallSlicer.CreateCellsMesh(size, layout, new[] { true, true }, 0.5f, "Test");

            // 2 front + 2 back + 6 outer sides; the shared middle wall is dropped.
            Assert.That(mesh.vertexCount, Is.EqualTo(10 * 4));
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void CellCenters_AreCenteredOnObstacleOrigin()
        {
            Vector2 size = new(1f, 0.5f);
            WallSlicer.Layout layout = WallSlicer.ComputeLayout(size, 0.25f);

            Vector2[] centers = WallSlicer.CellCenters(size, layout);

            Assert.That(centers.Length, Is.EqualTo(8));
            Assert.That(centers[0], Is.EqualTo(new Vector2(-0.375f, -0.125f)));
            Assert.That(centers[^1], Is.EqualTo(new Vector2(0.375f, 0.125f)));
        }
    }
}
