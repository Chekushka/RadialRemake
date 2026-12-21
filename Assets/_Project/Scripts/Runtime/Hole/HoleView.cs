using UnityEngine;

namespace Radial.Hole
{
    // Placeholder visual: dark disc + capture ring. Spiral and polish come later.
    public sealed class HoleView : MonoBehaviour
    {
        private const float RingDepthOffset = -0.01f;

        [SerializeField] private Transform _disc;
        [SerializeField] private LineRenderer _captureRing;
        [SerializeField, Min(8)] private int _ringSegments = 64;

        public void Apply(HoleSettings settings)
        {
            float diameter = 2f * settings.VisualRadius;
            _disc.localScale = new Vector3(diameter, _disc.localScale.y, diameter);
            BuildRing(_captureRing, settings.CaptureRadius);
        }

        private void BuildRing(LineRenderer ring, float radius)
        {
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.positionCount = _ringSegments;
            for (int i = 0; i < _ringSegments; i++)
            {
                float angle = i * (2f * Mathf.PI / _ringSegments);
                ring.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, RingDepthOffset));
            }
        }
    }
}
