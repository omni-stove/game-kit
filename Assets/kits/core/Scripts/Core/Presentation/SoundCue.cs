using System;
using System.Numerics;

namespace GameKit.Core
{
    // 種類を enum でなく Id で持つのは、どんな音を字幕にするかはゲームごとに違い、kit が種類を決められないため。
    // 鳴った位置が無い音 (聞いている本人が出した音) は、向きを None、距離を NaN にする。
    public readonly struct SoundCue
    {
        // これより短い水平の距離は、向きが決まらないとみなす (聞いている位置で鳴った・真上や真下で鳴った)。
        private const float _minLengthSquared = 1e-8f;

        public SoundCue(string kindId, SoundCueDirection direction, float distance)
        {
            KindId = SpecLists.Id(kindId, nameof(kindId));
            Direction = SpecGuard.Defined(direction, nameof(direction));
            if (!float.IsNaN(distance) && !SpecGuard.IsNonNegativeFinite(distance))
            {
                throw new ArgumentOutOfRangeException(nameof(distance), distance, nameof(distance) + " must be NaN or a non-negative finite number");
            }

            Distance = distance;
        }

        public string KindId { get; }

        public SoundCueDirection Direction { get; }

        public float Distance { get; }

        public bool HasDistance => !float.IsNaN(Distance);

        // 遠いとみなす距離はゲームが調整する値なので、ここに定数を持たず SoundCueSubtitleSpec から渡させる。
        public bool IsFarAt(float farDistance)
        {
            return HasDistance && Distance >= farDistance;
        }

        public static SoundCue Unlocated(string kindId)
        {
            return new SoundCue(kindId, SoundCueDirection.None, float.NaN);
        }

        public static bool TryLocate(
            string kindId,
            Vector3 listener,
            float listenerYaw,
            Vector3? source,
            float audibleDistance,
            out SoundCue cue)
        {
            if (!source.HasValue)
            {
                cue = Unlocated(kindId);
                return true;
            }

            // 聞こえない音でも種類の Id の誤りは隠さないよう、距離を見る前に検査する。
            var id = SpecLists.Id(kindId, nameof(kindId));
            var distance = Vector3.Distance(listener, source.Value);
            if (float.IsNaN(distance) || float.IsInfinity(distance) || !(distance <= audibleDistance))
            {
                cue = default;
                return false;
            }

            var direction = TryScreenAngle(listener, listenerYaw, source.Value, out var degrees)
                ? DirectionOf(degrees)
                : SoundCueDirection.None;
            cue = new SoundCue(id, direction, distance);
            return true;
        }

        public static SoundCueDirection DirectionOf(float screenDegrees)
        {
            if (float.IsNaN(screenDegrees) || float.IsInfinity(screenDegrees))
            {
                return SoundCueDirection.None;
            }

            var wrapped = screenDegrees % 360f;
            if (wrapped < 0f)
            {
                wrapped += 360f;
            }

            var sector = (int)Math.Floor((wrapped + 22.5f) / 45f) % 8;
            return (SoundCueDirection)((int)SoundCueDirection.Front + sector);
        }

        // 高さの差を無視して水平面の向きだけを使うのは、上下を字幕の 8 方位では表せないため。
        private static bool TryScreenAngle(Vector3 listener, float listenerYaw, Vector3 source, out float degrees)
        {
            degrees = 0f;
            if (float.IsNaN(listenerYaw) || float.IsInfinity(listenerYaw))
            {
                return false;
            }

            var dx = source.X - listener.X;
            var dz = source.Z - listener.Z;
            var lengthSquared = (dx * dx) + (dz * dz);
            if (float.IsNaN(lengthSquared) || float.IsInfinity(lengthSquared) || lengthSquared < _minLengthSquared)
            {
                return false;
            }

            var sourceYaw = (float)(Math.Atan2(dx, dz) * 180.0 / Math.PI);
            degrees = sourceYaw - listenerYaw;
            return true;
        }
    }
}
