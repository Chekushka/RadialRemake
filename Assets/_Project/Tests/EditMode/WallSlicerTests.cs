using System.Collections.Generic;
using NUnit.Framework;
using Radial.Debris;
using Radial.Editor;
using Radial.Obstacles;
using UnityEngine;

namespace Radial.Tests
{
    public sealed class WallSlicerTests
    {
        private const float Cell = 0.22f;
        private static readonly Vector2 Size = new(3.08f, 3.08f);

        [Test]
        public void ComputeLayout_FillsWallExactlyWithEqualCells()
        {
            Vector2 size = new(6.5f, 2.6f);

            WallSlicer.Layout layout = WallSlicer.ComputeLayout(size, Cell);

            Assert.That(layout.Columns, Is.EqualTo(30));
            Assert.That(layout.Rows, Is.EqualTo(12));
            Assert.That(layout.CellSize.x * layout.Columns, Is.EqualTo(size.x).Within(1e-5f));
            Assert.That(layout.CellSize.y * layout.Rows, Is.EqualTo(size.y).Within(1e-5f));
        }

        [Test]
        public void ComputeLayout_TinyWall_StillOneCell()
        {
            WallSlicer.Layout layout = WallSlicer.ComputeLayout(new Vector2(0.05f, 0.05f), Cell);

            Assert.That(layout.Columns, Is.EqualTo(1));
            Assert.That(layout.Rows, Is.EqualTo(1));
        }

        [Test]
        public void Shapes_AreConvexCounterClockwiseAndStayInsideTheBox([Values] ObstacleShape shape)
        {
            foreach (Vector2[] polygon in ShapeGeometry.Build(shape, Size))
            {
                for (int i = 0; i < polygon.Length; i++)
                {
                    Vector2 a = polygon[i], b = polygon[(i + 1) % polygon.Length], c = polygon[(i + 2) % polygon.Length];
                    float turn = (b.x - a.x) * (c.y - b.y) - (b.y - a.y) * (c.x - b.x);
                    Assert.That(turn, Is.GreaterThan(-1e-5f), "clockwise or concave corner");
                    Assert.That(Mathf.Abs(a.x), Is.LessThan(0.5f * Size.x + 1e-4f));
                    Assert.That(Mathf.Abs(a.y), Is.LessThan(0.5f * Size.y + 1e-4f));
                }
            }
        }

        [Test]
        public void Cut_ChipsCoverTheShapeExactly_WithoutSliversOrTooManyCorners([Values] ObstacleShape shape)
        {
            List<Vector2[]> polygons = ShapeGeometry.Build(shape, Size);

            List<List<Vector2[]>> chips = WallSlicer.Cut(polygons, Size, WallSlicer.ComputeLayout(Size, Cell));

            float total = 0f;
            foreach (List<Vector2[]> chip in chips)
            {
                float area = WallSlicer.Area(chip);
                total += area;
                Assert.That(area, Is.InRange(0.1f * Cell * Cell, 2f * Cell * Cell), "chip area");
                foreach (Vector2[] part in chip)
                    Assert.That(part.Length, Is.InRange(3, ChipOutline.MaxCorners));
            }

            Assert.That(total, Is.EqualTo(WallSlicer.Area(polygons)).Within(1e-3f));
        }

        [Test]
        public void Cut_KeepsTheOutline_CircleChipsNeverLeaveTheCircle()
        {
            List<List<Vector2[]>> chips = WallSlicer.Cut(
                ShapeGeometry.Build(ObstacleShape.Circle, Size), Size, WallSlicer.ComputeLayout(Size, Cell));

            float farthest = 0f;
            foreach (List<Vector2[]> chip in chips)
                foreach (Vector2[] part in chip)
                    foreach (Vector2 corner in part)
                        farthest = Mathf.Max(farthest, corner.magnitude);

            Assert.That(farthest, Is.EqualTo(0.5f * Size.x).Within(1e-3f));
        }

        [Test]
        public void FillWholeMesh_HasSideWallsOnlyAlongTheOutline()
        {
            var mesh = new Mesh();
            WallSlicer.FillWholeMesh(mesh, ShapeGeometry.Build(ObstacleShape.Star, Size), 1f);

            // Caps: a pentagon and 5 tips. Sides: the star's 10 edges; the 5 edges between core and tips have none.
            Assert.That(mesh.vertexCount, Is.EqualTo(5 + 5 * 3 + 10 * 4));
            Object.DestroyImmediate(mesh);
        }
    }
}
