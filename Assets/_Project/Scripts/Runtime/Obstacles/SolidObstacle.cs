using UnityEngine;

namespace Radial.Obstacles
{
    // Non-destructible dark wall: the hole can't eat it, the balloon dies on touch.
    // The box is this transform's scale (put it on a scaled cube); Z rotation only.
    public sealed class SolidObstacle : MonoBehaviour
    {
        public bool Overlaps(Vector2 center, float radius) =>
            CircleOverlapsBox(center, radius, transform.position, transform.eulerAngles.z, 0.5f * (Vector2)transform.lossyScale);

        public static bool CircleOverlapsBox(Vector2 center, float radius, Vector2 boxCenter, float boxDegrees, Vector2 halfSize)
        {
            Vector2 local = Quaternion.Euler(0f, 0f, -boxDegrees) * (center - boxCenter);
            Vector2 closest = new(Mathf.Clamp(local.x, -halfSize.x, halfSize.x), Mathf.Clamp(local.y, -halfSize.y, halfSize.y));
            return (local - closest).sqrMagnitude < radius * radius;
        }
    }
}
