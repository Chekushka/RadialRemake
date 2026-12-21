using UnityEngine;

namespace Radial.Levels
{
    public enum Difficulty
    {
        Easy,
        Medium,
        Hard,
    }

    // One level chunk. Prefab pivot = bottom centre of the block; blocks stack by Height.
    [CreateAssetMenu(menuName = "Radial/Block Definition")]
    public sealed class BlockDefinition : ScriptableObject
    {
        [SerializeField] private GameObject _prefab;
        [SerializeField, Min(1f)] private float _height = 18f;
        [SerializeField] private Difficulty _difficulty;

        public GameObject Prefab => _prefab;
        public float Height => _height;
        public Difficulty Difficulty => _difficulty;
    }
}
