using UnityEngine;

namespace Radial.Balloon
{
    // Rises straight up at constant speed; the camera follows it in Y.
    public sealed class BalloonController : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float _riseSpeed = 2.5f;
        [Tooltip("Smaller than the visual on purpose: grazing a chip should not feel like a loss.")]
        [SerializeField, Min(0.05f)] private float _collisionRadius = 0.4f;
        [SerializeField] private GameObject _visual;
        [SerializeField] private ParticleSystem _popEffect;

        public Vector2 Position => transform.position;
        public float CollisionRadius => _collisionRadius;

        public void ResetTo(Vector2 position)
        {
            transform.position = new Vector3(position.x, position.y, 0f);
            _visual.SetActive(true);
            _popEffect.Clear();
        }

        public void Tick(float deltaTime) => transform.position += new Vector3(0f, _riseSpeed * deltaTime, 0f);

        public void Pop()
        {
            _visual.SetActive(false);
            _popEffect.Play();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, _collisionRadius);
        }
    }
}
