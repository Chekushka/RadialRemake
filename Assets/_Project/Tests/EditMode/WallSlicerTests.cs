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
