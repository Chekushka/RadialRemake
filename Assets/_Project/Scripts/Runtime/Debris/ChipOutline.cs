using System;
using System.Collections.Generic;
using UnityEngine;

namespace Radial.Debris
{
    // Convex counter-clockwise polygon of up to 8 corners, packed the way Obstacle.shader reads it.
    [Serializable]
    public struct ChipOutline
    {
        public const int MaxCorners = 8;

        public Vector4 Corners01;
        public Vector4 Corners23;
        public Vector4 Corners45;
        public Vector4 Corners67;

        // Corners are stored relative to the chip centre.
        public ChipOutline(IReadOnlyList<Vector2> polygon, Vector2 center)
        {
            if (polygon.Count is < 3 or > MaxCorners)
                throw new ArgumentException($"A chip outline needs 3 to {MaxCorners} corners, got {polygon.Count}.");

            Corners01 = Pair(polygon, center, 0);
            Corners23 = Pair(polygon, center, 2);
            Corners45 = Pair(polygon, center, 4);
            Corners67 = Pair(polygon, center, 6);
        }

        // Missing corners repeat the last one: the extra prism sides collapse to nothing.
        private static Vector4 Pair(IReadOnlyList<Vector2> polygon, Vector2 center, int first)
        {
            Vector2 a = polygon[Mathf.Min(first, polygon.Count - 1)] - center;
            Vector2 b = polygon[Mathf.Min(first + 1, polygon.Count - 1)] - center;
            return new Vector4(a.x, a.y, b.x, b.y);
        }
    }
}
