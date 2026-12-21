using UnityEngine;

namespace Radial.Levels
{
    // Every block available to the generator; static levels pick from the same assets.
    [CreateAssetMenu(menuName = "Radial/Block Library")]
    public sealed class BlockLibrary : ScriptableObject
    {
        [SerializeField] private BlockDefinition[] _blocks = System.Array.Empty<BlockDefinition>();

        public BlockDefinition[] Blocks => _blocks;
    }
}
