using UnityEngine;
using UnityEngine.InputSystem;

namespace Radial.Hole
{
    // Relative drag: only finger travel while pressed counts, so touching down never teleports the hole.
    public sealed class HoleInput
    {
        private Vector2 _lastPosition;
        private bool _wasPressed;

        public Vector2 ReadScreenDelta()
        {
            Pointer pointer = Pointer.current;
            if (pointer == null || !pointer.press.isPressed)
            {
                _wasPressed = false;
                return Vector2.zero;
            }

            Vector2 position = pointer.position.ReadValue();
            Vector2 delta = _wasPressed ? position - _lastPosition : Vector2.zero;
            _lastPosition = position;
            _wasPressed = true;
            return delta;
        }
    }
}
