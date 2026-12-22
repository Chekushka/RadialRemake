using UnityEngine;

namespace Radial.Hole
{
    // Spiral disc (procedural shader on a quad, spins faster and glows hotter while eating) + capture ring + inner guide ring + combo aura + motion trail.
    public sealed class HoleView : MonoBehaviour
    {
        private const float RingDepthOffset = -0.01f;
        private const float DiscQuadScale = 1.7f; // the quad also holds the corona around the disc

        [SerializeField] private Transform _disc;
        [SerializeField] private LineRenderer _captureRing;
        [SerializeField] private LineRenderer _guideRing;
        [Tooltip("Inner guide ring radius relative to the hole radius (demo: ~1.6–2x).")]
        [SerializeField, Min(1f)] private float _guideRingScale = 1.8f;
        [SerializeField, Min(8)] private int _ringSegments = 64;

        [Header("Consume pulse (decorative)")]
        [SerializeField, Min(0f)] private float _pulsePerFragment = 0.03f;
        [SerializeField, Min(0f)] private float _maxPulse = 0.25f;
        [SerializeField, Min(0f)] private float _pulseDecay = 10f;

        [Header("Spin + heat (decorative)")]
        [Tooltip("Spiral speed at rest, turns/s.")]
        [SerializeField, Min(0f)] private float _spinSpeed = 0.7f;
        [Tooltip("Extra spiral speed at full heat, turns/s.")]
        [SerializeField, Min(0f)] private float _heatSpin = 2.2f;
        [SerializeField, Min(0f)] private float _heatPerFragment = 0.03f;
        [SerializeField, Min(0f)] private float _heatDecay = 2f;

        [Header("Ring flash (decorative)")]
        [Tooltip("Capture ring widens and takes the combo colour while eating.")]
        [SerializeField, Min(0f)] private float _ringFlashWidth = 2.5f;

        [Header("Combo aura + trail (decorative)")]
        [Tooltip("Soft glow quad behind the disc; grows and brightens with the combo, throbs at max.")]
        [SerializeField] private Renderer _aura;
        [SerializeField] private Vector2 _auraSize = new(1.5f, 2.6f);
        [SerializeField, Range(0f, 1f)] private float _auraAlpha = 0.6f;
        [SerializeField] private TrailRenderer _trail;
        [SerializeField, Range(0f, 1f)] private float _trailAlpha = 0.45f;

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int PhaseId = Shader.PropertyToID("_Phase");
        private static readonly int HeatId = Shader.PropertyToID("_Heat");
        private static readonly int QuadScaleId = Shader.PropertyToID("_QuadScale");

        private Renderer _discRenderer;
        private MaterialPropertyBlock _discBlock;
        private float _phase;
        private float _heat;
        private MaterialPropertyBlock _auraBlock;
        private float _diameter;
        private float _pulse;
        private float _ringWidth;
        private Color _ringColor;
        private float _auraLevel;
        private float _time;

        public void Apply(HoleSettings settings)
        {
            _diameter = 2f * settings.VisualRadius;
            BuildRing(_captureRing, settings.CaptureRadius);
            BuildRing(_guideRing, settings.VisualRadius * _guideRingScale);
            ApplyScale();
        }

        private void Awake()
        {
            _ringWidth = _captureRing.widthMultiplier;
            _ringColor = _captureRing.startColor;
            _auraBlock = new MaterialPropertyBlock();
            _discBlock = new MaterialPropertyBlock();
            _discRenderer = _disc.GetComponent<Renderer>();
            _discBlock.SetFloat(QuadScaleId, DiscQuadScale);
        }

        // Teleports (retry) would otherwise draw a streak across the screen.
        public void ClearTrail() => _trail.Clear();

        // comboLevel: 0 at x1 .. 1 at the max multiplier.
        public void Tick(int consumedThisFrame, bool decorative, Color comboColor, float comboLevel, float deltaTime)
        {
            _time += deltaTime;
            TickAura(decorative ? comboLevel : 0f, comboColor, deltaTime);
            TickDisc(decorative ? consumedThisFrame : 0, decorative, deltaTime);
            _trail.emitting = decorative;
            Color trail = comboColor;
            trail.a = _trailAlpha;
            _trail.startColor = trail;
            trail.a = 0f;
            _trail.endColor = trail;

            _pulse = decorative ? Mathf.Min(_maxPulse, _pulse + consumedThisFrame * _pulsePerFragment) : 0f;
            _pulse *= Mathf.Exp(-_pulseDecay * deltaTime);
            ApplyScale();

            float flash = _maxPulse > 0f ? _pulse / _maxPulse : 0f;
            _captureRing.widthMultiplier = _ringWidth * (1f + _ringFlashWidth * flash);
            Color color = Color.Lerp(_ringColor, comboColor, flash);
            color.a = Mathf.Lerp(_ringColor.a, 1f, flash);
            _captureRing.startColor = _captureRing.endColor = color;
        }

        private void TickDisc(int consumed, bool decorative, float deltaTime)
        {
            _heat = Mathf.Min(1f, _heat + consumed * _heatPerFragment) * Mathf.Exp(-_heatDecay * deltaTime);
            // Accumulated here instead of time * speed in the shader: a speed change must not jump the spiral.
            if (decorative)
                _phase += (_spinSpeed + _heatSpin * _heat) * deltaTime;
            _discBlock.SetFloat(PhaseId, _phase);
            _discBlock.SetFloat(HeatId, _heat);
            _discRenderer.SetPropertyBlock(_discBlock);
        }

        private void TickAura(float comboLevel, Color color, float deltaTime)
        {
            _auraLevel = Mathf.Lerp(_auraLevel, comboLevel, 1f - Mathf.Exp(-6f * deltaTime));
            bool visible = _auraLevel > 0.01f;
            _aura.enabled = visible;
            if (!visible)
                return;

            float throb = comboLevel >= 1f ? 0.06f * Mathf.Sin(_time * 12f) : 0f;
            float size = _diameter * Mathf.Lerp(_auraSize.x, _auraSize.y, _auraLevel) * (1f + _pulse + throb);
            _aura.transform.localScale = new Vector3(size, size, 1f);
            color.a = _auraAlpha * _auraLevel;
            _auraBlock.SetColor(ColorId, color);
            _aura.SetPropertyBlock(_auraBlock);
        }

        private void ApplyScale()
        {
            float size = _diameter * DiscQuadScale * (1f + _pulse);
            _disc.localScale = new Vector3(size, size, 1f);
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
