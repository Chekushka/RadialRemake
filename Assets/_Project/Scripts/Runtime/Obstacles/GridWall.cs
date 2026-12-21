using Radial.Debris;
using UnityEngine;

namespace Radial.Obstacles
{
    // Runtime-generated wall of identical box chips for feel testing.
    // shortcut: no seamless whole-mesh / bevels; replaced by editor-sliced FragmentedObstacle in §3.
    public sealed class GridWall : MonoBehaviour
    {
        [SerializeField, Min(1)] private int _columns = 30;
        [SerializeField, Min(1)] private int _rows = 12;
        [SerializeField, Min(0.01f)] private float _cellSize = 0.22f;
        [SerializeField, Min(0.01f)] private float _depth = 0.6f;

        private Mesh _mesh;

        public int FragmentCount => _columns * _rows;

        public void Register(DebrisSystem debris, FragmentRenderer fragmentRenderer)
        {
            if (_mesh == null)
                _mesh = BoxMesh.Create(new Vector3(_cellSize, _cellSize, _depth), "GridWallChip");
            byte meshId = fragmentRenderer.RegisterMesh(_mesh);
            int obstacle = debris.AddObstacle(transform);
            Vector2 origin = -0.5f * _cellSize * new Vector2(_columns - 1, _rows - 1);

            for (int y = 0; y < _rows; y++)
            for (int x = 0; x < _columns; x++)
                debris.AddFragment(obstacle, origin + new Vector2(x, y) * _cellSize, 0f, 0.5f * _cellSize, meshId);
        }

        private void OnDestroy()
        {
            if (_mesh != null)
                Destroy(_mesh);
        }

        private void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(_columns * _cellSize, _rows * _cellSize, _depth));
        }
    }
}
