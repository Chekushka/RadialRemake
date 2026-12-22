using System;
using Radial.Debris;
using UnityEngine;

namespace Radial.Obstacles
{
    // An obstacle shape cut into chips by WallSlicer. One asset per shape and size, shared by all its obstacles.
    public sealed class SlicedShape : ScriptableObject
    {
        [Serializable]
        public struct Chip
        {
            public Vector2 Center;
            [Tooltip("Collision circle, about as big as the chip.")]
            public float Radius;
            [Tooltip("Convex parts of this chip; Parts lists them in chip order.")]
            public int PartCount;
        }

        [SerializeField] private float _depth;
        [SerializeField] private Chip[] _chips = Array.Empty<Chip>();
        [SerializeField] private ChipOutline[] _parts = Array.Empty<ChipOutline>();

        public float Depth => _depth;
        public ReadOnlySpan<Chip> Chips => _chips;
        public ReadOnlySpan<ChipOutline> Parts => _parts;

#if UNITY_EDITOR
        public void ApplyBake(float depth, Chip[] chips, ChipOutline[] parts)
        {
            _depth = depth;
            _chips = chips;
            _parts = parts;
        }
#endif
    }
}
