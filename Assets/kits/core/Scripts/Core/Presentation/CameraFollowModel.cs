using System;
using System.Numerics;

namespace GameKit.Core
{
    public sealed class CameraFollowModel
    {
        // (1 + y)e^-y = 1/2 の解。臨界減衰のバネは静止から動き出すので、ln 2 で割ると半減時間で半分まで縮まない。
        private const double _halfLifeToOmega = 1.6783469900166605;

        private readonly CameraFollowSpec _spec;
        private Vector3 _focus;
        private Vector3 _goal;
        private Vector3 _lookahead;
        private Vector3 _velocity;

        public CameraFollowModel(CameraFollowSpec spec)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        public CameraFollowSpec Spec => _spec;

        public bool IsPlaced { get; private set; }

        public Vector3 Focus => _focus;

        public CameraFollowSample Current => new CameraFollowSample(_focus, _goal, _lookahead, _velocity);

        public Vector3 Step(Vector3 target, Vector3 targetVelocity, float deltaSeconds, float motionScale)
        {
            RequireFinite(target, nameof(target));
            RequireFinite(targetVelocity, nameof(targetVelocity));
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            SpecGuard.Fraction(motionScale, nameof(motionScale));

            // 置く前の焦点は原点のままなので、そこから追わせると最初のフレームで遠くから飛んでくる。
            if (!IsPlaced)
            {
                Snap(target);
                return _focus;
            }

            if (deltaSeconds <= 0f)
            {
                return _focus;
            }

            _lookahead = MoveTowards(_lookahead, DesiredLookahead(targetVelocity, motionScale), _spec.LookaheadChangeSpeed * deltaSeconds);
            _goal = OutsideDeadZone(target + _lookahead);
            _focus = SpringTowards(_goal, deltaSeconds);
            _focus = WithinLag(_focus, _goal);
            return _focus;
        }

        public void Snap(Vector3 target)
        {
            RequireFinite(target, nameof(target));

            _focus = target;
            _goal = target;
            _lookahead = Vector3.Zero;
            _velocity = Vector3.Zero;
            IsPlaced = true;
        }

        public void Reset()
        {
            _focus = Vector3.Zero;
            _goal = Vector3.Zero;
            _lookahead = Vector3.Zero;
            _velocity = Vector3.Zero;
            IsPlaced = false;
        }

        private Vector3 DesiredLookahead(Vector3 targetVelocity, float motionScale)
        {
            var desired = ClampLength(targetVelocity * _spec.LookaheadSeconds, _spec.LookaheadMaxDistance);
            return desired * motionScale;
        }

        private Vector3 OutsideDeadZone(Vector3 desired)
        {
            return new Vector3(
                OutsideDeadZone(_focus.X, desired.X, _spec.DeadZoneX),
                OutsideDeadZone(_focus.Y, desired.Y, _spec.DeadZoneY),
                OutsideDeadZone(_focus.Z, desired.Z, _spec.DeadZoneZ));
        }

        private static float OutsideDeadZone(float focus, float desired, float halfWidth)
        {
            var offset = desired - focus;
            if (offset > halfWidth)
            {
                return desired - halfWidth;
            }

            if (offset < -halfWidth)
            {
                return desired + halfWidth;
            }

            return focus;
        }

        // SmoothDamp と同じ式だが、指数を近似の多項式でなく Math.Exp で求める。近似のままだと半減時間で残りがちょうど半分にならない。
        private Vector3 SpringTowards(Vector3 goal, float deltaSeconds)
        {
            if (_spec.HalfLifeSeconds <= 0f)
            {
                _velocity = Vector3.Zero;
                return goal;
            }

            var omega = (float)(_halfLifeToOmega / _spec.HalfLifeSeconds);
            var decay = (float)Math.Exp(-(double)omega * deltaSeconds);

            var change = _focus - goal;
            var temp = (_velocity + (change * omega)) * deltaSeconds;
            var velocity = (_velocity - (temp * omega)) * decay;
            var output = goal + ((change + temp) * decay);

            // 目標が動くと前のフレームの速さが残って行き過ぎることがあり、焦点が目標の向こうで揺れ戻るのを防ぐ。
            if (Vector3.Dot(goal - _focus, output - goal) > 0f)
            {
                _velocity = Vector3.Zero;
                return goal;
            }

            _velocity = velocity;
            return output;
        }

        private Vector3 WithinLag(Vector3 focus, Vector3 goal)
        {
            var lag = focus - goal;
            if (lag.Length() <= _spec.MaxLagDistance)
            {
                return focus;
            }

            // 引き寄せ前の遠い位置から求めた速さが残ると、上限の直後に半減時間どおりに追えず目標へ飛び込む。
            _velocity = Vector3.Zero;
            return goal + ClampLength(lag, _spec.MaxLagDistance);
        }

        private static Vector3 MoveTowards(Vector3 from, Vector3 to, float maxStep)
        {
            var delta = to - from;
            var distance = delta.Length();
            if (distance <= maxStep || distance <= 0f)
            {
                return to;
            }

            return from + (delta * (maxStep / distance));
        }

        private static Vector3 ClampLength(Vector3 value, float maxLength)
        {
            var length = value.Length();
            if (length <= maxLength)
            {
                return value;
            }

            return value * (maxLength / length);
        }

        private static void RequireFinite(Vector3 value, string paramName)
        {
            if (!IsFinite(value.X) || !IsFinite(value.Y) || !IsFinite(value.Z))
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must have finite components");
            }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
