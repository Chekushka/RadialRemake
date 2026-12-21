using UnityEngine;

namespace Radial.Feel
{
    public static class Ease
    {
        private const float Back = 1.70158f;

        // 0 -> 1 with a ~10% overshoot: pops.
        public static float OutBack(float t)
        {
            t = Mathf.Clamp01(t) - 1f;
            return 1f + t * t * ((Back + 1f) * t + Back);
        }

        // Decaying bump: 0 at t = 0 and t >= 1, peaks early. Scale punches.
        public static float Punch(float t) => t <= 0f || t >= 1f ? 0f : Mathf.Sin(t * Mathf.PI) * (1f - t);
    }
}
