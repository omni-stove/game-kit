using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 向きと距離は聞いている人 (カメラ) によって変わるので、鳴った位置のまま持ち、受け取った側が TryLocate で決める。
    public readonly struct SoundCueSource
    {
        public SoundCueSource(string kindId, Vector3? position, float audibleDistance)
        {
            KindId = SpecLists.Id(kindId, nameof(kindId));
            Position = position;
            AudibleDistance = audibleDistance;
        }

        public string KindId { get; }

        // null は聞いている本人が出した音 (自分の足音や装填の音)。
        public Vector3? Position { get; }

        public float AudibleDistance { get; }

        public bool TryLocate(Vector3 listener, float listenerYaw, out SoundCue cue)
        {
            System.Numerics.Vector3? source = null;
            if (Position.HasValue)
            {
                var position = Position.Value;
                source = new System.Numerics.Vector3(position.x, position.y, position.z);
            }

            return SoundCue.TryLocate(
                KindId,
                new System.Numerics.Vector3(listener.x, listener.y, listener.z),
                listenerYaw,
                source,
                AudibleDistance,
                out cue);
        }
    }
}
