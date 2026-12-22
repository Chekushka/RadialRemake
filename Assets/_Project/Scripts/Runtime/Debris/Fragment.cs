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

        // Attached: pose relative to the owning obstacle. Consumed: LocalPosition and Velocity are relative to the hole.
        public Vector2 LocalPosition;
        public float LocalRotation;
        public float ConsumeProgress;  // 0..1
        public float Age;              // seconds since detach (drives the pull build-up, the leash and the detach pop)

        public short ObstacleIndex;
        public byte MeshId;
        public FragmentState State;

        public readonly bool IsDangerous => State is FragmentState.Attached or FragmentState.Free;
    }
}
