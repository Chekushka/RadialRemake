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
        [Tooltip("The outline fills the Size box; chips on the edge are cut along it.")]
        [SerializeField] private ObstacleShape _shape = ObstacleShape.Rectangle;

        [Header("Baked")]
        [SerializeField] private MeshRenderer _wholeRenderer;
        [SerializeField] private SlicedShape _sliced;

        public Vector3 Size => _size;
        public float TargetCellSize => _targetCellSize;
        public ObstacleShape Shape => _shape;
        public int FragmentCount => _sliced != null ? _sliced.Chips.Length : 0;

        // Whole mesh and pieces share shader and colour, so the swap on first bite doesn't pop.
        public int Register(DebrisSystem debris, FragmentRenderer fragmentRenderer, Material wholeMaterial)
        {
            SetBroken(false);
            _wholeRenderer.sharedMaterial = wholeMaterial;
            int obstacle = debris.AddObstacle(transform);
            int part = 0;
            foreach (SlicedShape.Chip chip in _sliced.Chips)
            {
                int fragment = debris.AddFragment(obstacle, chip.Center, 0f, chip.Radius);
                for (int end = part + chip.PartCount; part < end; part++)
                    fragmentRenderer.AddPart(fragment, _sliced.Parts[part], _sliced.Depth, wholeMaterial.color);
            }

            return obstacle;
        }

        public void SetBroken(bool broken) => _wholeRenderer.enabled = !broken;

#if UNITY_EDITOR
        public void ApplyBake(MeshRenderer wholeRenderer, SlicedShape sliced)
        {
            _wholeRenderer = wholeRenderer;
            _sliced = sliced;
        }
#endif
    }
}
