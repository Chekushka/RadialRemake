using UnityEngine;

namespace Radial.Hole
{
    // The hole and its field, drawn by one procedural quad as wide as the reach (see BlackHole.shader).
    // Also tells the world shaders where the hole is: the back wall caves in and obstacles heat up around it.
    public sealed class HoleView : MonoBehaviour
    {
        private static readonly int HoleId = Shader.PropertyToID("_RadialHole");
        private static readonly int GlowId = Shader.PropertyToID("_RadialGlow");
        private static readonly int DiscRadiusId = Shader.PropertyToID("_DiscRadius");
        private static readonly int PhaseId = Shader.PropertyToID("_Phase");
        private static readonly int HeatId = Shader.PropertyToID("_Heat");
        private static readonly int LeanId = Shader.PropertyToID("_Lean");
        private static readonly int AccentColorId = Shader.PropertyToID("_AccentColor");

        [SerializeField] private Renderer _quad;

        [Header("Flow (decorative)")]
        [Tooltip("Speed of the matter streaming in, cycles/s.")]
        [SerializeField, Min(0f)] private float _flowSpeed = 0.7f;
        [Tooltip("Extra speed at full heat, cycles/s.")]
        [SerializeField, Min(0f)] private float _heatFlow = 2.2f;
        [SerializeField, Min(0f)] private float _heatPerFragment = 0.03f;
        [SerializeField, Min(0f)] private float _heatDecay = 2f;

        [Header("Consume pulse (decorative)")]
        [SerializeField, Min(0f)] private float _pulsePerFragment = 0.03f;
        [SerializeField, Min(0f)] private float _maxPulse = 0.25f;
        [SerializeField, Min(0f)] private float _pulseDecay = 10f;

        [Header("Light on the world (decorative)")]
        [SerializeField, ColorUsage(false)] private Color _glowColor = new(1f, 0.6f, 0.3f);
        [Tooltip("Light strength at rest and at full heat.")]
        [SerializeField] private Vector2 _glowStrength = new(1.1f, 2.4f);

        [Header("Depth")]
        [Tooltip("How far the bottom of the throat trails behind a moving hole, disc radii per unit/s.")]
        [SerializeField, Min(0f)] private float _leanPerSpeed = 0.03f;
        [SerializeField, Range(0f, 1f)] private float _maxLean = 0.35f;
        [SerializeField, Min(0.1f)] private float _leanSharpness = 9f;

        private Material _material;
        private float _reach;
        private float _radius;
        private float _phase;
        private float _heat;
        private float _pulse;
        private Vector3 _previousPosition;
        private Vector2 _lean;

        // Called again every frame in the Editor so radii can be tuned live.
        public void Apply(HoleSettings settings)
        {
            _reach = settings.CaptureRadius;
            _radius = settings.VisualRadius;
            _quad.transform.localScale = new Vector3(2f * _reach, 2f * _reach, 1f);
        }

        private void Awake() => _material = _quad.material;

        private void OnDestroy()
        {
            Destroy(_material);
            Shader.SetGlobalVector(HoleId, Vector4.zero); // the Editor keeps globals after Play Mode
        }

        // accent: combo colour. comboLevel: 0 at x1 .. 1 at the max multiplier.
        public void Tick(int consumedThisFrame, bool decorative, Color accent, float comboLevel, float deltaTime)
        {
            int consumed = decorative ? consumedThisFrame : 0;
            _heat = Mathf.Min(1f, _heat + consumed * _heatPerFragment) * Mathf.Exp(-_heatDecay * deltaTime);
            _pulse = Mathf.Min(_maxPulse, _pulse + consumed * _pulsePerFragment) * Mathf.Exp(-_pulseDecay * deltaTime);
            // Accumulated here instead of time * speed in the shader: a speed change must not jump the pattern.
            if (decorative)
                _phase += (_flowSpeed + _heatFlow * _heat) * deltaTime;
            TickLean(deltaTime);

            Vector3 position = transform.position;
            Shader.SetGlobalVector(HoleId, new Vector4(position.x, position.y, _reach));
            Color glow = Color.Lerp(_glowColor, accent, comboLevel);
            float strength = decorative ? Mathf.Lerp(_glowStrength.x, _glowStrength.y, _heat) : 0f;
            Shader.SetGlobalVector(GlowId, glow.linear * strength);

            _material.SetFloat(DiscRadiusId, _radius * (1f + _pulse));
            _material.SetFloat(PhaseId, _phase);
            _material.SetFloat(HeatId, _heat);
            _material.SetVector(LeanId, _lean);
            _material.SetColor(AccentColorId, glow);
        }

        private void TickLean(float deltaTime)
        {
            Vector2 moved = transform.position - _previousPosition;
            _previousPosition = transform.position;
            if (deltaTime <= 0f)
                return;
            Vector2 target = Vector2.ClampMagnitude(moved * (_leanPerSpeed / deltaTime), _maxLean);
            _lean = Vector2.Lerp(_lean, target, 1f - Mathf.Exp(-_leanSharpness * deltaTime));
        }
    }
}
