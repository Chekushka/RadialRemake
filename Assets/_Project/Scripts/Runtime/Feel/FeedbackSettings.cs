using UnityEngine;

namespace Radial.Feel
{
    [CreateAssetMenu(menuName = "Radial/Feedback Settings", fileName = "FeedbackSettings")]
    public sealed class FeedbackSettings : ScriptableObject
    {
        [Header("Camera shake")]
        [Tooltip("Accessibility: 0 = no shake at all.")]
        [SerializeField, Range(0f, 1f)] private float _shakeStrength = 1f;
        [SerializeField] private Vector2 _maxShakeOffset = new(0.3f, 0.3f);
        [Tooltip("Degrees of camera roll at full trauma.")]
        [SerializeField, Min(0f)] private float _maxShakeRoll = 1.2f;
        [SerializeField, Min(0f)] private float _shakeFrequency = 22f;
        [Tooltip("Trauma lost per real second.")]
        [SerializeField, Min(0.01f)] private float _traumaDecay = 1.6f;

        [Header("Trauma per event")]
        [SerializeField, Min(0f)] private float _traumaPerConsumed = 0.006f;
        [Tooltip("Eating alone never shakes harder than this; big events stack above it.")]
        [SerializeField, Range(0f, 1f)] private float _consumeTraumaCap = 0.3f;
        [SerializeField, Range(0f, 1f)] private float _traumaOnBreak = 0.12f;
        [SerializeField, Range(0f, 1f)] private float _traumaOnLose = 0.9f;

        [Header("Hit-stop")]
        [Tooltip("Pieces eaten within roughly this window count as one burst, s.")]
        [SerializeField, Min(0.01f)] private float _burstWindow = 0.25f;
        [SerializeField, Min(1)] private int _burstThreshold = 30;
        [SerializeField, Min(0f)] private float _burstStop = 0.045f;
        [SerializeField, Min(0f)] private float _hitStopCooldown = 0.8f;
        [SerializeField, Min(0f)] private float _loseStop = 0.14f;
        [SerializeField, Range(0f, 1f)] private float _stopTimeScale = 0.05f;

        [Header("Combo")]
        [Tooltip("Combo resets after this long without eating, s.")]
        [SerializeField, Min(0.05f)] private float _comboGap = 0.6f;
        [SerializeField, Min(1)] private int _fragmentsPerStep = 20;
        [SerializeField, Min(1)] private int _maxMultiplier = 5;
        [Tooltip("Index = multiplier - 1; the last entry repeats.")]
        [SerializeField] private Color[] _multiplierColors =
        {
            Color.white,
            new(0.55f, 0.95f, 1f),
            new(0.6f, 1f, 0.55f),
            new(1f, 0.85f, 0.3f),
            new(1f, 0.45f, 0.75f),
        };

        [Header("Score popups")]
        [Tooltip("Eaten pieces are summed into one popup per window, s.")]
        [SerializeField, Min(0.01f)] private float _popupWindow = 0.15f;
        [SerializeField, Min(0.1f)] private float _popupLifetime = 0.9f;
        [SerializeField, Min(0f)] private float _popupRise = 1.6f;

        public float ShakeStrength => _shakeStrength;
        public Vector2 MaxShakeOffset => _maxShakeOffset;
        public float MaxShakeRoll => _maxShakeRoll;
        public float ShakeFrequency => _shakeFrequency;
        public float TraumaDecay => _traumaDecay;
        public float TraumaPerConsumed => _traumaPerConsumed;
        public float ConsumeTraumaCap => _consumeTraumaCap;
        public float TraumaOnBreak => _traumaOnBreak;
        public float TraumaOnLose => _traumaOnLose;
        public float BurstWindow => _burstWindow;
        public int BurstThreshold => _burstThreshold;
        public float BurstStop => _burstStop;
        public float HitStopCooldown => _hitStopCooldown;
        public float LoseStop => _loseStop;
        public float StopTimeScale => _stopTimeScale;
        public float ComboGap => _comboGap;
        public int FragmentsPerStep => _fragmentsPerStep;
        public int MaxMultiplier => _maxMultiplier;
        public float PopupWindow => _popupWindow;
        public float PopupLifetime => _popupLifetime;
        public float PopupRise => _popupRise;

        public Color MultiplierColor(int multiplier) =>
            _multiplierColors.Length == 0
                ? Color.white
                : _multiplierColors[Mathf.Clamp(multiplier - 1, 0, _multiplierColors.Length - 1)];
    }
}
