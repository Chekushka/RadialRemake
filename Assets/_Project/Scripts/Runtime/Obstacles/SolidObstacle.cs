using UnityEngine;

namespace Radial.Obstacles
{
    // Non-destructible dark wall: the hole can't eat it, the balloon dies on touch.
    // The box is this transform's scale (put it on a scaled cube); Z rotation only.
    public sealed class SolidObstacle : MonoBehaviour
    {
        public bool Overlaps(Vector2 center, float radius) =>
            CircleOverlapsBox(center, radius, transform.position, transform.eulerAngles.z, 0.5f * (Vector2)transform.lossyScale);

        public bool TryGetContact(Vector2 center, float radius, out Vector2 normal, out float penetration) =>
            CircleVsBoxContact(center, radius, transform.position, transform.eulerAngles.z, 0.5f * (Vector2)transform.lossyScale, out normal, out penetration);

        public static bool CircleOverlapsBox(Vector2 center, float radius, Vector2 boxCenter, float boxDegrees, Vector2 halfSize)
        {
            Vector2 local = Quaternion.Euler(0f, 0f, -boxDegrees) * (center - boxCenter);
            Vector2 closest = new(Mathf.Clamp(local.x, -halfSize.x, halfSize.x), Mathf.Clamp(local.y, -halfSize.y, halfSize.y));
            return (local - closest).sqrMagnitude < radius * radius;
        }

        // Returns outward normal and penetration depth when a circle overlaps an oriented 2D box.
        public static bool CircleVsBoxContact(
            Vector2 center, float radius, Vector2 boxCenter, float boxDegrees, Vector2 halfSize,
            out Vector2 normal, out float penetration)
        {
            float radians = boxDegrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            Vector2 rel = center - boxCenter;
            Vector2 local = new(rel.x * cos + rel.y * sin, -rel.x * sin + rel.y * cos);
            Vector2 closest = new(Mathf.Clamp(local.x, -halfSize.x, halfSize.x), Mathf.Clamp(local.y, -halfSize.y, halfSize.y));
            Vector2 diff = local - closest;
            float distSq = diff.sqrMagnitude;
            if (distSq >= radius * radius)
            {
                normal = Vector2.zero;
                penetration = 0f;
                return false;
            }

            Vector2 localNormal;
            if (distSq > 1e-8f)
            {
                float dist = Mathf.Sqrt(distSq);
                localNormal = diff / dist;
                penetration = radius - dist;
            }
            else
            {
                // Circle centre is inside the box: push out through the nearest face.
                float dx = halfSize.x - Mathf.Abs(local.x);
                float dy = halfSize.y - Mathf.Abs(local.y);
                if (dx < dy)
                {
                    localNormal = new Vector2(local.x >= 0f ? 1f : -1f, 0f);
                    penetration = radius + dx;
                }
                else
                {
                    localNormal = new Vector2(0f, local.y >= 0f ? 1f : -1f);
                    penetration = radius + dy;
                }
            }

            normal = new Vector2(localNormal.x * cos - localNormal.y * sin, localNormal.x * sin + localNormal.y * cos);
            return true;
        }
    }
}
