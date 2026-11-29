using System;

namespace GameKit.Core
{
    public sealed class CameraShot
    {
        public const float DefaultFov = 60f;

        public const float DefaultShakeTrauma = 0f;

        // 180 度ちょうどは投影が作れないので、その手前までを受け付ける。
        private const float _maxFov = 180f;

        public CameraShot(
            string id,
            string fromAnchorId,
            float seconds,
            string lookAtAnchorId = null,
            float fov = DefaultFov,
            CameraShotMotion motion = null,
            CameraBlend blend = null,
            float shakeTrauma = DefaultShakeTrauma)
        {
            Id = SpecLists.Id(id, nameof(id));
            FromAnchorId = SpecLists.Id(fromAnchorId, nameof(fromAnchorId));
            Seconds = SpecGuard.PositiveFinite(seconds, nameof(seconds));
            LookAtAnchorId = SpecGuard.ReferenceId(lookAtAnchorId);
            if (!(fov > 0f && fov < _maxFov))
            {
                throw new ArgumentOutOfRangeException(nameof(fov), fov, nameof(fov) + " must be greater than 0 and less than 180");
            }

            Fov = fov;
            Motion = motion ?? CameraShotMotion.Hold;
            Blend = blend ?? CameraBlend.Cut;
            ShakeTrauma = SpecGuard.Fraction(shakeTrauma, nameof(shakeTrauma));

            // 目印の向きのまわりを回ると中心が決まらないので、回るショットには見る先を書かせる。
            if (Motion.Kind == CameraShotMotionKind.Orbit && LookAtAnchorId.Length == 0)
            {
                throw new ArgumentException(nameof(lookAtAnchorId) + " must be set for an Orbit motion", nameof(lookAtAnchorId));
            }

            // ブレンドはこのショットの頭で行うので、ショットより長いと移り終わる前に次へ進んでしまう。
            if (Blend.Seconds > Seconds)
            {
                throw new ArgumentOutOfRangeException(nameof(blend), Blend.Seconds, nameof(blend) + " seconds must not be longer than the shot");
            }
        }

        public string Id { get; }

        public string FromAnchorId { get; }

        // 空なら撮る位置の目印の向きのまま撮る。
        public string LookAtAnchorId { get; }

        public bool LooksAtAnchor => LookAtAnchorId.Length > 0;

        // 縦の画角 (度)。
        public float Fov { get; }

        public float Seconds { get; }

        public CameraShotMotion Motion { get; }

        public CameraBlend Blend { get; }

        // CameraShakeModel に渡す trauma (0 から 1)。
        public float ShakeTrauma { get; }
    }
}
