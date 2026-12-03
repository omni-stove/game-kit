using UnityEngine;

namespace GameKit.Runtime
{
    public readonly struct HandGrip
    {
        public HandGrip(Vector3 position, Vector3 fingers, Vector3 thumb)
        {
            Position = position;
            Fingers = fingers;
            Thumb = thumb;
        }

        public Vector3 Position { get; }

        public Vector3 Fingers { get; }

        public Vector3 Thumb { get; }
    }
}
