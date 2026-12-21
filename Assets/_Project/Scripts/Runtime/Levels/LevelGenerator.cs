using System;
using System.Collections.Generic;

namespace Radial.Levels
{
    public static class LevelGenerator
    {
        // Same seed → same blocks. Picks a template, fills each slot with a random block of that
        // difficulty, and keeps picking templates until blockCount blocks are placed.
        public static void Generate(int seed, BlockLibrary library, IReadOnlyList<DifficultyTemplate> templates,
            int blockCount, List<BlockDefinition> result)
        {
            if (templates.Count == 0)
                throw new ArgumentException("No difficulty templates.", nameof(templates));

            var random = new Random(seed);
            var candidates = new List<BlockDefinition>();
            result.Clear();
            while (result.Count < blockCount)
            {
                DifficultyTemplate template = templates[random.Next(templates.Count)];
                foreach (Difficulty slot in template.Slots)
                {
                    if (result.Count == blockCount)
                        break;

                    candidates.Clear();
                    foreach (BlockDefinition block in library.Blocks)
                        if (block.Difficulty == slot)
                            candidates.Add(block);
                    if (candidates.Count == 0)
                        throw new InvalidOperationException($"Block library has no {slot} block.");
                    result.Add(candidates[random.Next(candidates.Count)]);
                }
            }
        }
    }
}
