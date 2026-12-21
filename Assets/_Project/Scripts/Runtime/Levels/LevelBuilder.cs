using System.Collections.Generic;
using UnityEngine;

namespace Radial.Levels
{
    public static class LevelBuilder
    {
        // Stacks blocks upward from startY under parent; returns the finish height (top of the last block).
        public static float Build(IReadOnlyList<BlockDefinition> blocks, float startY, Transform parent)
        {
            float y = startY;
            foreach (BlockDefinition block in blocks)
            {
                Object.Instantiate(block.Prefab, new Vector3(0f, y, 0f), Quaternion.identity, parent);
                y += block.Height;
            }

            return y;
        }
    }
}
