using UnityEngine;

namespace Radial.Levels
{
    // Difficulty curve of a generated level, e.g. Easy → Medium → Easy; each slot becomes one block.
    [CreateAssetMenu(menuName = "Radial/Difficulty Template")]
    public sealed class DifficultyTemplate : ScriptableObject
    {
        [SerializeField] private Difficulty[] _slots = { Difficulty.Easy, Difficulty.Medium, Difficulty.Easy };

        public Difficulty[] Slots => _slots;
    }
}
