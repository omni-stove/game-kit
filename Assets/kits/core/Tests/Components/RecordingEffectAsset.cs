using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed class RecordingEffectAsset : EffectAsset
    {
        public sealed class Handle : IEffectHandle
        {
            public bool IsFinished { get; private set; }

            public int Stops { get; private set; }

            public bool LastImmediate { get; private set; }

            public void Stop(bool immediate)
            {
                Stops++;
                LastImmediate = immediate;
                IsFinished = true;
            }
        }

        public bool Playable { get; set; } = true;

        public bool ReturnsNull { get; set; }

        public int Plays { get; private set; }

        public Vector3 LastPosition { get; private set; }

        public Quaternion LastRotation { get; private set; }

        public Transform LastParent { get; private set; }

        public Handle LastHandle { get; private set; }

        public override bool IsPlayable => Playable;

        public override IEffectHandle Play(Vector3 worldPosition, Quaternion worldRotation, Transform parent)
        {
            Plays++;
            LastPosition = worldPosition;
            LastRotation = worldRotation;
            LastParent = parent;
            if (ReturnsNull)
            {
                return null;
            }

            LastHandle = new Handle();
            return LastHandle;
        }
    }
}
