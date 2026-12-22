using TMPro;
using UnityEngine;

namespace Radial.Feel
{
    // Floating "+N" texts. Eaten pieces are summed per short window so a mass swallow shows a few
    // big numbers instead of hundreds of "+1". Positions are camera-relative: the world scrolls
    // faster than the text rises, so world-space popups would look like they fall.
    public sealed class ScorePopups : MonoBehaviour
    {
        private const float PopDuration = 0.15f;
        private const float FadeStart = 0.6f;

        [SerializeField] private TextMeshPro _template;
        [SerializeField, Min(1)] private int _poolSize = 16;
        [SerializeField, Min(0f)] private float _spreadX = 0.6f;
        [Tooltip("Text scale for a +1 and for a batch of BigBatch points.")]
        [SerializeField] private Vector2 _scaleRange = new(0.7f, 1.45f);
        [Tooltip("Opacity before the fade-out. Below 1 keeps the numbers behind the debris in attention.")]
        [SerializeField, Range(0f, 1f)] private float _opacity = 0.8f;
        [SerializeField, Min(1)] private int _bigBatch = 60;
        [SerializeField] private float _depth = -1f;

        private FeedbackSettings _settings;
        private Popup[] _popups;
        private int _next;
        private int _pendingPoints;
        private int _pendingMultiplier;
        private Vector2 _pendingOffset;
        private float _pendingAge;

        public void Init(FeedbackSettings settings)
        {
            _settings = settings;
            _popups = new Popup[_poolSize];
            for (int i = 0; i < _poolSize; i++)
            {
                TextMeshPro text = Instantiate(_template, transform);
                text.gameObject.SetActive(false);
                _popups[i] = new Popup { Text = text };
            }

            _template.gameObject.SetActive(false);
        }

        // cameraOffset = world position minus camera position.
        public void Add(int points, int multiplier, Vector2 cameraOffset)
        {
            if (points <= 0)
                return;
            if (_pendingPoints == 0)
            {
                _pendingAge = 0f;
                _pendingOffset = cameraOffset;
            }

            _pendingPoints += points;
            _pendingMultiplier = Mathf.Max(_pendingMultiplier, multiplier);
        }

        public void Tick(Vector2 cameraPosition, float realDeltaTime)
        {
            if (_pendingPoints > 0)
            {
                _pendingAge += realDeltaTime;
                if (_pendingAge >= _settings.PopupWindow)
                    Spawn();
            }

            for (int i = 0; i < _popups.Length; i++)
            {
                ref Popup p = ref _popups[i];
                if (!p.Active)
                    continue;
                p.Age += realDeltaTime;
                float t = p.Age / _settings.PopupLifetime;
                if (t >= 1f)
                {
                    p.Active = false;
                    p.Text.gameObject.SetActive(false);
                    continue;
                }

                float rise = 1f - (1f - t) * (1f - t) * (1f - t); // ease-out cubic
                Vector2 position = cameraPosition + p.Offset + Vector2.up * (rise * _settings.PopupRise);
                p.Text.transform.position = new Vector3(position.x, position.y, _depth);
                float pop = p.Age < PopDuration ? Ease.OutBack(p.Age / PopDuration) : 1f;
                p.Text.transform.localScale = Vector3.one * (p.Scale * pop);
                p.Text.alpha = _opacity * (t < FadeStart ? 1f : 1f - (t - FadeStart) / (1f - FadeStart));
            }
        }

        public void Clear()
        {
            _pendingPoints = 0;
            _pendingMultiplier = 0;
            for (int i = 0; i < _popups.Length; i++)
            {
                _popups[i].Active = false;
                _popups[i].Text.gameObject.SetActive(false);
            }
        }

        private void Spawn()
        {
            ref Popup p = ref _popups[_next];
            _next = (_next + 1) % _popups.Length;

            p.Active = true;
            p.Age = 0f;
            p.Offset = _pendingOffset + new Vector2(Random.Range(-_spreadX, _spreadX), 0.3f);
            p.Scale = Mathf.Lerp(_scaleRange.x, _scaleRange.y, Mathf.Sqrt(Mathf.Clamp01((float)_pendingPoints / _bigBatch)));
            p.Text.SetText("+{0}", _pendingPoints);
            p.Text.color = _settings.MultiplierColor(_pendingMultiplier);
            p.Text.transform.localScale = Vector3.zero;
            p.Text.gameObject.SetActive(true);

            _pendingPoints = 0;
            _pendingMultiplier = 0;
        }

        private struct Popup
        {
            public TextMeshPro Text;
            public Vector2 Offset;
            public float Age;
            public float Scale;
            public bool Active;
        }
    }
}
