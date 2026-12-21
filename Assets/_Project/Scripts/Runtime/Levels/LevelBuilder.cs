using UnityEngine;

namespace Radial.Levels
{
    public static class LevelBuilder
    {
        // Stacks the level's blocks upward from StartY under parent; returns the finish height (top of the last block).
        public static float Build(LevelDefinition level, Transform parent)
        {
            float y = level.StartY;
            foreach (BlockDefinition block in level.Blocks)
            {
                Object.Instantiate(block.Prefab, new Vector3(0f, y, 0f), Quaternion.identity, parent);
                y += block.Height;
            }

            return y;
        }
    }
}
