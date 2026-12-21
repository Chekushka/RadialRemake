using Radial.Core;
using TMPro;
using UnityEngine;

namespace Radial.UI
{
    public sealed class GameHud : MonoBehaviour
    {
        [SerializeField] private RectTransform _progressFill;
        [SerializeField] private TMP_Text _message;
        [SerializeField] private TMP_Text _levelLabel;
        [SerializeField] private string _lostText = "Tap to retry";
        [SerializeField] private string _wonText = "Finish!\nTap for next level";

        public void Bind(GameSession session)
        {
            session.Lost += () => Show(_lostText);
            session.Won += () => Show(_wonText);
            session.Restarted += () => _message.gameObject.SetActive(false);
        }

        public void SetLevel(int levelNumber) => _levelLabel.text = $"Level {levelNumber}";

        // Fill is a stretched child; moving its right anchor avoids needing a sprite for Image.Filled.
        public void SetProgress(float progress) => _progressFill.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);

        private void Show(string text)
        {
            _message.text = text;
            _message.gameObject.SetActive(true);
        }
    }
}
