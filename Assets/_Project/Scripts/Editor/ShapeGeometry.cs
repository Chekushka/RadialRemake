using System;
using System.Collections.Generic;
using Radial.Obstacles;
using UnityEngine;

namespace Radial.Editor
{
    // Exact shapes as convex counter-clockwise polygons. Neighbours share whole edges, so an edge without
    // a twin belongs to the outline. Authored in a -1..1 box, then stretched to the obstacle's size.
    public static class ShapeGeometry
    {
        private const float RingInner = 0.55f;
        private const float StarInner = 0.45f;
        private const float SunDisc = 0.56f;
        private const float SunRayBase = 0.65f;
        private const float HeartLobe = 0.586f;     // radius of a half disc relative to the heart's half width
        private const float CrossHalfWidth = 0.24f;
        private const float HoneycombCell = 0.75f;  // hexagon circumradius, units
        private const float HoneycombHole = 0.68f;  // hole size relative to its hexagon
        private const float ArcStep = 0.12f;        // length of one straight piece of a curve, units

        public static List<Vector2[]> Build(ObstacleShape shape, Vector2 size)
        {
            float radius = 0.5f * Mathf.Max(size.x, size.y);
            List<Vector2[]> parts = shape switch
            {
                ObstacleShape.Circle => new() { Regular(ArcSegments(radius), 1f) },
                ObstacleShape.Ring => Ring(ArcSegments(radius)),
                ObstacleShape.Diamond => new() { Regular(4, 1f) },
                ObstacleShape.Triangle => new() { new Vector2[] { new(-1f, -1f), new(1f, -1f), new(0f, 1f) } },
                ObstacleShape.Star => Star(5, StarInner),
                ObstacleShape.Sun => Sun(8, ArcSegments(radius * SunDisc)),
                ObstacleShape.Heart => Heart(ArcSegments(radius * HeartLobe)),
                ObstacleShape.Cross => Cross(),
                ObstacleShape.Hexagon => new() { new Vector2[] { new(0f, -1f), new(1f, -0.5f), new(1f, 0.5f), new(0f, 1f), new(-1f, 0.5f), new(-1f, -0.5f) } },
                ObstacleShape.Honeycomb => Honeycomb(size),
                _ => new() { new Vector2[] { new(-1f, -1f), new(1f, -1f), new(1f, 1f), new(-1f, 1f) } },
            };

            foreach (Vector2[] part in parts)
                for (int i = 0; i < part.Length; i++)
                    part[i] = Vector2.Scale(part[i], 0.5f * size);
            return parts;
        }

        private static int ArcSegments(float radius) =>
            4 * Mathf.Clamp(Mathf.CeilToInt(0.5f * Mathf.PI * radius / ArcStep), 6, 18);

        private static Vector2 Direction(float degrees) =>
            new(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));

        // First corner points up.
        private static Vector2[] Regular(int corners, float radius)
        {
            var polygon = new Vector2[corners];
            for (int i = 0; i < corners; i++)
                polygon[i] = Direction(90f + i * 360f / corners) * radius;
            return polygon;
        }

        private static List<Vector2[]> Ring(int segments)
        {
            Vector2[] circle = Regular(segments, 1f);
            var parts = new List<Vector2[]>();
            for (int i = 0; i < segments; i++)
            {
                Vector2 a = circle[i];
                Vector2 b = circle[(i + 1) % segments];
                parts.Add(new[] { a * RingInner, a, b, b * RingInner });
            }

            return parts;
        }

        private static List<Vector2[]> Star(int points, float inner)
        {
            float half = 180f / points;
            var core = new Vector2[points];
            for (int i = 0; i < points; i++)
                core[i] = Direction(90f + (2 * i + 1) * half) * inner;

            var parts = new List<Vector2[]> { core };
            for (int i = 0; i < points; i++)
                parts.Add(new[] { core[(i + points - 1) % points], Direction(90f + 2 * i * half), core[i] });
            return parts;
        }

        private static List<Vector2[]> Sun(int rays, int segments)
        {
            const float RayHalfAngle = 16f;
            var parts = new List<Vector2[]> { Regular(segments, SunDisc) };
            for (int i = 0; i < rays; i++)
            {
                float angle = 90f + i * 360f / rays;
                parts.Add(new[] { Direction(angle - RayHalfAngle) * SunRayBase, Direction(angle), Direction(angle + RayHalfAngle) * SunRayBase });
            }

            return parts;
        }

        // A square standing on its corner plus a half disc on each upper side.
        private static List<Vector2[]> Heart(int segments)
        {
            float corner = Mathf.Sqrt(0.5f);
            Vector2 right = new(corner, 0f), top = new(0f, corner), left = new(-corner, 0f), bottom = new(0f, -corner);
            var parts = new List<Vector2[]>
            {
                new[] { bottom, right, top, left },
                HalfDisc(right, top, segments / 2),
                HalfDisc(top, left, segments / 2),
            };

            float halfWidth = 0.5f * corner + 0.5f;
            float middle = 0.5f * (halfWidth - corner);
            float halfHeight = 0.5f * (halfWidth + corner);
            foreach (Vector2[] part in parts)
                for (int i = 0; i < part.Length; i++)
                    part[i] = new Vector2(part[i].x / halfWidth, (part[i].y - middle) / halfHeight);
            return parts;
        }

        // Bulges to the right of from -> to.
        private static Vector2[] HalfDisc(Vector2 from, Vector2 to, int segments)
        {
            Vector2 center = 0.5f * (from + to);
            Vector2 radius = from - center;
            Vector2 side = new(-radius.y, radius.x);
            var polygon = new Vector2[segments + 1];
            for (int i = 0; i <= segments; i++)
            {
                Vector2 d = Direction(i * 180f / segments);
                polygon[i] = center + radius * d.x + side * d.y;
            }

            polygon[^1] = to; // exact, so the edge matches its twin
            return polygon;
        }

        private static List<Vector2[]> Cross()
        {
            const float W = CrossHalfWidth;
            float end = Mathf.Sqrt(2f) - W; // the ends' corners touch the box
            var parts = new List<Vector2[]> { Box(-W, W, W), Box(W, end, W), Box(-end, -W, W) };
            foreach (Vector2[] arm in new[] { Box(W, end, W), Box(-end, -W, W) })
                parts.Add(Array.ConvertAll(arm, p => new Vector2(-p.y, p.x)));

            float c = Mathf.Sqrt(0.5f);
            return parts.ConvertAll(part => Array.ConvertAll(part, p => new Vector2(c * (p.x - p.y), c * (p.x + p.y))));

            static Vector2[] Box(float x0, float x1, float halfHeight) =>
                new Vector2[] { new(x0, -halfHeight), new(x1, -halfHeight), new(x1, halfHeight), new(x0, halfHeight) };
        }

        // Rows of hexagon frames, every other row shifted by half a cell. The lattice is stretched a little to fill the box.
        private static List<Vector2[]> Honeycomb(Vector2 size)
        {
            float cellWidth = Mathf.Sqrt(3f) * HoneycombCell;
            int rows = Mathf.Max(1, 1 + Mathf.RoundToInt((size.y / HoneycombCell - 2f) / 1.5f));
            float shift = rows > 1 ? 0.5f : 0f;
            int columns = Mathf.Max(1, Mathf.RoundToInt(size.x / cellWidth - shift));
            float halfWidth = 0.5f * (columns + shift);       // in cell widths
            float halfHeight = 0.5f * (1.5f * (rows - 1) + 2f); // in circumradii
            Vector2[] hexagon = Regular(6, 1f);

            var parts = new List<Vector2[]>();
            for (int row = 0; row < rows; row++)
            for (int column = 0; column < columns; column++)
            {
                Vector2 center = new((column + 0.5f + (row % 2) * shift) * Mathf.Sqrt(3f), 1f + 1.5f * row);
                for (int i = 0; i < 6; i++)
                {
                    Vector2 a = hexagon[i];
                    Vector2 b = hexagon[(i + 1) % 6];
                    var part = new[] { a * HoneycombHole, a, b, b * HoneycombHole };
                    parts.Add(Array.ConvertAll(part, p => new Vector2(
                        (center.x + p.x) / (Mathf.Sqrt(3f) * halfWidth) - 1f,
                        (center.y + p.y) / halfHeight - 1f)));
                }
            }

            return parts;
        }
    }
}
