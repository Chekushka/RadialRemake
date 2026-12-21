using Radial.Debris;
using UnityEngine;

namespace Radial.Obstacles
{
    // Obstacle pre-sliced in the editor (see WallSlicer). Shows its seamless whole mesh until the hole
    // grabs the first piece, then the remaining pieces are drawn by FragmentRenderer.
    public sealed class FragmentedObstacle : MonoBehaviour
    {
        [Header("Slicing (edit, then press Slice)")]
        [SerializeField] private Vector3 _size = new(6.6f, 2.64f, 1.2f);
        [SerializeField, Min(0.02f)] private float _targetCellSize = 0.22f;
        [Tooltip("Cells outside the shape are dropped; the shape fills the Size box.")]
        [SerializeField] private ObstacleShape _shape = ObstacleShape.Rectangle;

        [Header("Baked")]
        [SerializeField] private MeshRenderer _wholeRenderer;
        [SerializeField] private Mesh _fragmentMesh;
        [SerializeField] private float _fragmentRadius;
        [SerializeField] private Vector2[] _fragmentPositions = System.Array.Empty<Vector2>();

        public Vector3 Size => _size;
        public float TargetCellSize => _targetCellSize;
        public ObstacleShape Shape => _shape;
        public int FragmentCount => _fragmentPositions.Length;

        // Whole mesh and pieces share the material, so the swap on first bite doesn't pop.
        public int Register(DebrisSystem debris, FragmentRenderer fragmentRenderer, Material material)
        {
            SetBroken(false);
            _wholeRenderer.sharedMaterial = material;
            byte meshId = fragmentRenderer.RegisterBatch(_fragmentMesh, material);
            int obstacle = debris.AddObstacle(transform);
            foreach (Vector2 position in _fragmentPositions)
                debris.AddFragment(obstacle, position, 0f, _fragmentRadius, meshId);
            return obstacle;
        }

        public void SetBroken(bool broken) => _wholeRenderer.enabled = !broken;

#if UNITY_EDITOR
        public void ApplyBake(MeshRenderer wholeRenderer, Mesh fragmentMesh, float fragmentRadius, Vector2[] positions)
        {
            _wholeRenderer = wholeRenderer;
            _fragmentMesh = fragmentMesh;
            _fragmentRadius = fragmentRadius;
            _fragmentPositions = positions;
        }
#endif
    }
}
