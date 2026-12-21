using System.Collections.Generic;
using UnityEngine;

namespace Radial.Levels
{
    // Level N: authored static levels first, then generated ones seeded by the level number,
    // so a retry after a loss replays the same combination.
    [CreateAssetMenu(menuName = "Radial/Level Progression")]
    public sealed class LevelProgression : ScriptableObject
    {
        [SerializeField] private LevelDefinition[] _staticLevels = System.Array.Empty<LevelDefinition>();
        [SerializeField] private BlockLibrary _library;
        [SerializeField] private DifficultyTemplate[] _templates = System.Array.Empty<DifficultyTemplate>();
        [SerializeField, Min(1)] private int _generatedBlockCount = 3;
        [SerializeField] private float _generatedStartY = 4f;

        // levelNumber is 1-based. Returns the Y of the first block's bottom.
        public float GetBlocks(int levelNumber, List<BlockDefinition> result)
        {
            if (levelNumber <= _staticLevels.Length)
            {
                LevelDefinition level = _staticLevels[levelNumber - 1];
                result.Clear();
                result.AddRange(level.Blocks);
                return level.StartY;
            }

            LevelGenerator.Generate(levelNumber, _library, _templates, _generatedBlockCount, result);
            return _generatedStartY;
        }
    }
}
