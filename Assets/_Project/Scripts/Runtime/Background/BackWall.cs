using UnityEngine;

namespace Radial.Background
{
    // Static wall behind the playfield: every obstacle, chip and the balloon drop their shadow on it, which is
    // what gives the scene depth. Colours follow level progress; BackWall.shader also bends it around the hole.
    public sealed class BackWall : MonoBehaviour
    {
        private const float Margin = 20f; // more than half a screen, in every direction

        private static readonly int TopColorId = Shader.PropertyToID("_TopColor");
        private static readonly int BottomColorId = Shader.PropertyToID("_BottomColor");

        [SerializeField] private Renderer _renderer;
        [Tooltip("Colour at the top edge of the screen, by level progress.")]
        [SerializeField] private Gradient _top;
        [Tooltip("Colour at the bottom edge of the screen, by level progress.")]
        [SerializeField] private Gradient _bottom;

        private Material _material;

        private void Awake() => _material = _renderer.material;

        private void OnDestroy() => Destroy(_material);

        // Spans everything the camera passes in this level.
        public void Build(float cameraStartY, float cameraEndY)
        {
            Vector3 position = transform.position;
            position.y = 0.5f * (cameraStartY + cameraEndY);
            transform.position = position;
            transform.localScale = new Vector3(2f * Margin, cameraEndY - cameraStartY + 2f * Margin, 1f);
        }

        public void Tick(float progress)
        {
            _material.SetColor(TopColorId, _top.Evaluate(progress));
            _material.SetColor(BottomColorId, _bottom.Evaluate(progress));
        }
    }
}
