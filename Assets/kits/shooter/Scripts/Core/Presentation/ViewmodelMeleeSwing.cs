using System;
using System.Numerics;

namespace Shooter.Core
{
    // 振りの秒数と当たりの瞬間は MeleeSpec から受け取り、当たる瞬間に銃が最も前へ突き出るよう、振りかぶり・打ち込み・戻りの 3 段に分ける。
    // 振りかぶりは軌道 (MeleePath) の始めの角度へ、打ち込みは終わりの角度へ向ける。軌道の ±45 度を払う角度 (MeleeSweepDegrees) の半分に当てる。
    // 軌道が無ければ右から左へ払う既定の横振り (MeleePath の既定の始めと終わり) で見せる。
    public sealed class ViewmodelMeleeSwing
    {
        private const float _pathReferenceDegrees = 90f;

        private ViewmodelSwaySettings _settings;
        private float _elapsed;
        private float _swingSeconds;
        private float _impactSeconds;
        private bool _active;
        private float _windup;
        private float _strike;
        private MeleePathStyle _style = MeleePath.DefaultStyle;
        private float _fromDegrees = MeleePath.DefaultFromDegrees;
        private float _toDegrees = MeleePath.DefaultToDegrees;

        public ViewmodelMeleeSwing(ViewmodelSwaySettings settings = null)
        {
            _settings = settings ?? ViewmodelSwaySettings.Default;
        }

        public ViewmodelSwaySettings Settings
        {
            get => _settings;
            set => _settings = value ?? throw new ArgumentNullException(nameof(value));
        }

        public bool IsActive => _active;

        public float Elapsed => _elapsed;

        public float WindupWeight => _windup;

        public float StrikeWeight => _strike;

        public Vector3 Position => new Vector3(0f, 0f, (_strike * _settings.MeleeThrustMeters) - (_windup * _settings.MeleeWindupBackMeters));

        public MeleePathStyle Style => _style;

        public float YawRightDegrees => _style == MeleePathStyle.Horizontal ? PathDegrees() : 0f;

        public float PitchUpDegrees => _style == MeleePathStyle.Vertical ? PathDegrees() : 0f;

        // 横振りだけ、払う向きへ傾ける。左へ払えば左へ、右へ払い返せば右へ。
        public float RollLeftDegrees => _style == MeleePathStyle.Horizontal
            ? _strike * _settings.MeleeRollDegrees * (_fromDegrees > _toDegrees ? 1f : -1f)
            : 0f;

        public void Start(float swingSeconds, float impactSeconds)
        {
            Start(swingSeconds, impactSeconds, null);
        }

        public void Start(float swingSeconds, float impactSeconds, MeleePath path)
        {
            if (!(swingSeconds > 0f) || float.IsInfinity(swingSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(swingSeconds), swingSeconds, "swingSeconds must be a positive finite number");
            }

            if (!(impactSeconds >= 0f) || impactSeconds > swingSeconds)
            {
                throw new ArgumentOutOfRangeException(nameof(impactSeconds), impactSeconds, "impactSeconds must be within [0, swingSeconds]");
            }

            _swingSeconds = swingSeconds;
            _impactSeconds = impactSeconds;
            _style = path?.Style ?? MeleePath.DefaultStyle;
            _fromDegrees = path?.FromDegrees ?? MeleePath.DefaultFromDegrees;
            _toDegrees = path?.ToDegrees ?? MeleePath.DefaultToDegrees;
            _elapsed = 0f;
            _active = true;
            Evaluate();
        }

        public void Tick(float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be a non-negative finite number");
            }

            if (!_active)
            {
                return;
            }

            _elapsed += deltaSeconds;
            Evaluate();
        }

        public void Reset()
        {
            _active = false;
            _elapsed = 0f;
            _windup = 0f;
            _strike = 0f;
        }

        private void Evaluate()
        {
            if (_elapsed >= _swingSeconds)
            {
                Reset();
                return;
            }

            var windupEnd = _impactSeconds * _settings.MeleeWindupFraction;
            if (_elapsed < windupEnd)
            {
                _windup = Smooth(_elapsed / windupEnd);
                _strike = 0f;
            }
            else if (_elapsed < _impactSeconds)
            {
                var strike = Smooth((_elapsed - windupEnd) / (_impactSeconds - windupEnd));
                _windup = 1f - strike;
                _strike = strike;
            }
            else
            {
                _windup = 0f;
                _strike = 1f - Smooth((_elapsed - _impactSeconds) / (_swingSeconds - _impactSeconds));
            }
        }

        private float PathDegrees()
        {
            return ((_windup * _fromDegrees) + (_strike * _toDegrees)) * _settings.MeleeSweepDegrees / _pathReferenceDegrees;
        }

        private static float Smooth(float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return t * t * (3f - (2f * t));
        }
    }
}
