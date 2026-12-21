using UnityEngine;

namespace Radial.Levels
{
    [CreateAssetMenu(menuName = "Radial/Level Definition")]
    public sealed class LevelDefinition : ScriptableObject
    {
        [Tooltip("World Y of the first block's bottom. Balloon starts near y = -5.3.")]
        [SerializeField] private float _startY = 4f;
        [SerializeField] private BlockDefinition[] _blocks = System.Array.Empty<BlockDefinition>();

        public float StartY => _startY;
        public BlockDefinition[] Blocks => _blocks;
    }
}
