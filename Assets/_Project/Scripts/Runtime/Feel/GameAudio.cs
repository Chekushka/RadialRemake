using UnityEngine;

namespace Radial.Feel
{
    // One-shot SFX on a small round-robin pool of sources + a looping wind bed.
    // Frequent events are rate-limited so a mass swallow reads as a rattle, not a wall of noise.
    public sealed class GameAudio : MonoBehaviour
    {
        [SerializeField] private AudioSource[] _voices;
        [SerializeField] private AudioSource _wind;

        [Header("Clips")]
        [SerializeField] private AudioClip _eat;
        [SerializeField] private AudioClip _detach;
        [SerializeField] private AudioClip _break;
        [SerializeField] private AudioClip _combo;
        [SerializeField] private AudioClip _pop;
        [SerializeField] private AudioClip _win;
        [SerializeField] private AudioClip _burner;

        [Header("Mix")]
        [SerializeField, Range(0f, 1f)] private float _eatVolume = 0.5f;
        [SerializeField, Range(0f, 1f)] private float _detachVolume = 0.35f;
        [SerializeField, Range(0f, 1f)] private float _breakVolume = 0.6f;
        [SerializeField, Range(0f, 1f)] private float _comboVolume = 0.6f;
        [SerializeField, Range(0f, 1f)] private float _popVolume = 0.9f;
        [SerializeField, Range(0f, 1f)] private float _winVolume = 0.8f;
        [SerializeField, Range(0f, 1f)] private float _burnerVolume = 0.25f;
        [SerializeField, Range(0f, 1f)] private float _windVolume = 0.35f;

        [Header("Rate limits, s")]
        [SerializeField, Min(0f)] private float _eatInterval = 0.05f;
        [SerializeField, Min(0f)] private float _detachInterval = 0.06f;
        [Tooltip("Eat pitch rises by this per combo step (x2 = +1 step).")]
        [SerializeField, Min(0f)] private float _pitchPerStep = 0.1f;

        private int _next;
        private float _lastEat = float.MinValue;
        private float _lastDetach = float.MinValue;

        private void Start()
        {
            _wind.loop = true;
            _wind.volume = _windVolume;
            _wind.Play();
        }

        public void Eat(int count, int multiplier)
        {
            if (count <= 0 || !Ready(ref _lastEat, _eatInterval))
                return;
            float pitch = 1f + _pitchPerStep * (multiplier - 1) + Random.Range(-0.04f, 0.04f);
            // Bigger mouthfuls are louder, with diminishing returns.
            Play(_eat, _eatVolume * Mathf.Clamp01(0.6f + 0.1f * count), pitch);
        }

        public void Detach()
        {
            if (Ready(ref _lastDetach, _detachInterval))
                Play(_detach, _detachVolume, Random.Range(0.85f, 1.2f));
        }

        public void Break() => Play(_break, _breakVolume, Random.Range(0.9f, 1.1f));
        public void Combo(int multiplier) => Play(_combo, _comboVolume, 1f + 0.06f * (multiplier - 2));
        public void Pop() => Play(_pop, _popVolume, 1f);
        public void Win() => Play(_win, _winVolume, 1f);
        public void Burner() => Play(_burner, _burnerVolume, Random.Range(0.9f, 1.1f));

        private static bool Ready(ref float last, float interval)
        {
            float now = Time.unscaledTime;
            if (now - last < interval)
                return false;
            last = now;
            return true;
        }

        private void Play(AudioClip clip, float volume, float pitch)
        {
            AudioSource voice = _voices[_next];
            _next = (_next + 1) % _voices.Length;
            voice.pitch = pitch;
            voice.PlayOneShot(clip, volume);
        }
    }
}
