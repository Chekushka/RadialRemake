using UnityEngine;

namespace Radial.Obstacles
{
    public enum ObstacleShape
    {
        Rectangle,
        Circle,
        Ring,
        Diamond,
        Triangle,
        Star,
        Sun,
        Heart,
        Cross,
        Hexagon,
        Honeycomb,
    }

    // Which grid cells of a sliced obstacle exist. Shapes fill the obstacle's box (size per axis),
    // so a square box gives a round circle and a box of 1 : 1.15 a regular hexagon.
    public static class ShapeMask
    {
        private const float RingInner = 0.55f;
        private const float CrossHalfWidth = 0.22f;
        private const float HoneycombCell = 0.75f;   // lattice hex circumradius, units
        private const float HoneycombWall = 0.24f;   // wall thickness between holes, units

        // local: cell centre relative to the obstacle centre; halfSize: half of the obstacle box.
        public static bool Contains(ObstacleShape shape, Vector2 local, Vector2 halfSize)
        {
            Vector2 u = new(local.x / halfSize.x, local.y / halfSize.y);
            float x = Mathf.Abs(u.x);
            float y = Mathf.Abs(u.y);
            switch (shape)
            {
                case ObstacleShape.Circle:
                    return u.sqrMagnitude <= 1f;
                case ObstacleShape.Ring:
                    return u.sqrMagnitude <= 1f && u.sqrMagnitude >= RingInner * RingInner;
                case ObstacleShape.Diamond:
                    return x + y <= 1f;
                case ObstacleShape.Triangle: // apex up, base along the bottom edge
                    return x <= 0.5f * (1f - u.y);
                case ObstacleShape.Star:
                    return InsideStar(u, 5, 0.45f);
                case ObstacleShape.Sun:
                    return u.sqrMagnitude <= 0.55f * 0.55f || InsideStar(u, 8, 0.55f);
                case ObstacleShape.Heart:
                {
                    // Implicit heart (x² + y² − 1)³ − x²y³ ≤ 0, fitted into the box.
                    float hx = u.x * 1.15f;
                    float hy = u.y * 1.15f + 0.12f;
                    float a = hx * hx + hy * hy - 1f;
                    return a * a * a - hx * hx * hy * hy * hy <= 0f;
                }
                case ObstacleShape.Cross:
                    return Mathf.Abs(u.x - u.y) <= CrossHalfWidth * 1.4142f || Mathf.Abs(u.x + u.y) <= CrossHalfWidth * 1.4142f;
                case ObstacleShape.Hexagon: // pointy top
                    return x <= 1f && y <= 1f - 0.5f * x;
                case ObstacleShape.Honeycomb:
                    return !InsideHoneycombHole(local);
                default:
                    return true;
            }
        }

        // Regular star polygon pointing up: outer radius 1, inner radius `inner`.
        private static bool InsideStar(Vector2 u, int points, float inner)
        {
            float r = u.magnitude;
            if (r > 1f)
                return false;
            if (r < 1e-5f)
                return true;
            // Angle from the up axis, folded into one point's wedge [0, π/points].
            float wedge = Mathf.PI / points;
            float angle = Mathf.Repeat(Mathf.Atan2(u.x, u.y), 2f * wedge);
            if (angle > wedge)
                angle = 2f * wedge - angle;
            // Edge from the tip (r = 1, angle 0) to the notch (r = inner, angle = wedge), in polar → cartesian.
            Vector2 tip = new(0f, 1f);
            Vector2 notch = new(Mathf.Sin(wedge) * inner, Mathf.Cos(wedge) * inner);
            Vector2 p = new(Mathf.Sin(angle) * r, Mathf.Cos(angle) * r);
            // Inside when p is on the centre's side of the tip→notch edge.
            Vector2 edge = notch - tip;
            float side = edge.x * (p.y - tip.y) - edge.y * (p.x - tip.x);
            float centreSide = edge.x * (0f - tip.y) - edge.y * (0f - tip.x);
            return side * centreSide >= 0f;
        }

        // Pointy-top hex lattice: holes are hexes slightly smaller than the cells, leaving walls between them.
        private static bool InsideHoneycombHole(Vector2 p)
        {
            float width = Mathf.Sqrt(3f) * HoneycombCell;
            float rowHeight = 1.5f * HoneycombCell;
            float holeRadius = HoneycombCell - HoneycombWall;
            int row = Mathf.RoundToInt(p.y / rowHeight);
            for (int j = row - 1; j <= row + 1; j++)
            {
                float offset = (j & 1) == 0 ? 0f : 0.5f * width;
                int col = Mathf.RoundToInt((p.x - offset) / width);
                for (int i = col - 1; i <= col + 1; i++)
                {
                    Vector2 d = p - new Vector2(i * width + offset, j * rowHeight);
                    float q = Mathf.Abs(d.x);
                    float r = Mathf.Abs(d.y);
                    if (q <= 0.8660254f * holeRadius && q * 0.5773503f + r <= holeRadius)
                        return true;
                }
            }

            return false;
        }
    }
}
