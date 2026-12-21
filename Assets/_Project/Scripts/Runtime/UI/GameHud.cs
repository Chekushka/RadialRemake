using Radial.Core;
using Radial.Feel;
using TMPro;
using UnityEngine;

namespace Radial.UI
{
    public sealed class GameHud : MonoBehaviour
    {
        private const float PunchDuration = 0.25f;

        [SerializeField] private RectTransform _progressFill;
        [SerializeField] private TMP_Text _message;
        [SerializeField] private TMP_Text _levelLabel;
        [SerializeField] private TMP_Text _score;
        [SerializeField] private TMP_Text _combo;
        [SerializeField] private string _lostText = "Tap to retry";
        [SerializeField] private string _wonText = "Finish!\nTap for next level";
        [Tooltip("How fast the shown score catches up with the real one, 1/s.")]
        [SerializeField, Min(0.1f)] private float _countUpSharpness = 12f;
        [SerializeField, Min(0f)] private float _scorePunch = 0.25f;
        [SerializeField, Min(0f)] private float _comboPunch = 0.6f;

        private float _shownScore;
        private int _shownValue = -1;
        private int _shownMultiplier;
        private float _scorePunchAge = float.MaxValue;
        private float _comboPunchAge = float.MaxValue;
        private float _messageAge;

        public void Bind(GameSession session)
        {
            session.Lost += () => Show(_lostText);
            session.Won += () => Show(_wonText);
            session.Restarted += () =>
            {
                _message.gameObject.SetActive(false);
                _shownScore = 0f;
                _shownValue = -1;
                _shownMultiplier = 0;
            };
        }

        public void SetLevel(int levelNumber) => _levelLabel.text = $"Level {levelNumber}";

        // Fill is a stretched child; moving its right anchor avoids needing a sprite for Image.Filled.
        public void SetProgress(float progress) => _progressFill.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);

        public void Tick(int score, int multiplier, Color comboColor, float realDeltaTime)
        {
            // Count-up: the shown number rolls toward the real one and punches on every change.
            _shownScore = Mathf.Lerp(_shownScore, score, 1f - Mathf.Exp(-_countUpSharpness * realDeltaTime));
            int value = score - _shownScore < 1f ? score : Mathf.FloorToInt(_shownScore);
            if (value != _shownValue)
            {
                if (value > _shownValue && _shownValue >= 0)
                    _scorePunchAge = 0f;
                _shownValue = value;
                _score.SetText("{0}", value);
            }

            _scorePunchAge += realDeltaTime;
            _score.transform.localScale = Vector3.one * (1f + _scorePunch * Ease.Punch(_scorePunchAge / PunchDuration));

            if (multiplier != _shownMultiplier)
            {
                if (multiplier > _shownMultiplier)
                    _comboPunchAge = 0f;
                _shownMultiplier = multiplier;
                _combo.gameObject.SetActive(multiplier > 1);
                _combo.SetText("x{0} COMBO", multiplier);
                _combo.color = comboColor;
            }

            _comboPunchAge += realDeltaTime;
            _combo.transform.localScale = Vector3.one * (1f + _comboPunch * Ease.Punch(_comboPunchAge / (PunchDuration * 1.5f)));

            if (_message.gameObject.activeSelf)
            {
                _messageAge += realDeltaTime;
                _message.transform.localScale = Vector3.one * Ease.OutBack(_messageAge / 0.35f);
            }
        }

        private void Show(string text)
        {
            _message.text = text;
            _messageAge = 0f;
            _message.transform.localScale = Vector3.zero;
            _message.gameObject.SetActive(true);
        }
    }
}
