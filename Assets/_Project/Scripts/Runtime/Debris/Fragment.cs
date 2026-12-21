using UnityEngine;

namespace Radial.Debris
{
    public enum FragmentState : byte
    {
        Attached,
        Free,
        Consumed,
        Dead,
    }

    public struct Fragment
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public float Rotation;         // degrees around Z
        public float AngularVelocity;  // degrees per second
        public Vector2 TumbleAxis;     // in-plane axis of the out-of-plane tumble that shows chip thickness
        public float TumbleAngle;      // degrees
        public float Scale;
        public float Mass;
        public float Radius;

        // Attached: pose relative to the owning obstacle. Consumed: offset from the hole at consume time.
        public Vector2 LocalPosition;
        public float LocalRotation;
        public float ConsumeProgress;  // 0..1
        public float Age;              // seconds since detach (drives the detach pop)
        public float Depth;            // render-only Z: consumed pieces sink into the hole

        public short ObstacleIndex;
        public byte MeshId;
        public FragmentState State;

        public readonly bool IsDangerous => State is FragmentState.Attached or FragmentState.Free;
    }
}
