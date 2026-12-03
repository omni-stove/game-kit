using System;
using System.Numerics;

namespace GameKit.Core
{
    // 傾きを体の右と前の 2 成分 (度) で持つ。フレームの刻みで揺れ方が変わらないよう、行き過ぎないばねを解いた式で進める。
    public sealed class HumanRecoilSpring
    {
        private const float _restDegrees = 0.01f;

        private readonly HumanRecoilSpec _spec;
        private Vector2 _tilt;
        private Vector2 _velocity;

        public HumanRecoilSpring(HumanRecoilSpec spec)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        public Vector2 Tilt
        {
            get
            {
                var length = _tilt.Length();
                return length > _spec.MaxDegrees ? _tilt * (_spec.MaxDegrees / length) : _tilt;
            }
        }

        public void Reset()
        {
            _tilt = Vector2.Zero;
            _velocity = Vector2.Zero;
        }

        // 止まっている体なら、傾きの頂点がちょうど degrees になる。
        public void Push(Vector2 direction, float degrees)
        {
            SpecGuard.NonNegativeFinite(degrees, nameof(degrees));
            var length = direction.Length();
            if (!(length > 0f) || float.IsInfinity(length))
            {
                return;
            }

            _velocity += direction * (degrees * _spec.Sharpness * (float)Math.E / length);
        }

        public void Step(float deltaSeconds)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            var rate = _spec.Sharpness;
            var decay = (float)Math.Exp(-rate * deltaSeconds);
            var pull = _velocity + (_tilt * rate);
            _tilt = (_tilt + (pull * deltaSeconds)) * decay;
            _velocity = (_velocity - (pull * (rate * deltaSeconds))) * decay;
            if (_tilt.Length() < _restDegrees && _velocity.Length() < _restDegrees * rate)
            {
                Reset();
            }
        }
    }
}
