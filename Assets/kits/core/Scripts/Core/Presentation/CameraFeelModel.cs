using System;
using System.Numerics;

namespace GameKit.Core
{
    public readonly struct CameraFeelInput
    {
        public CameraFeelInput(float speed, float lateralSpeed, float turnRate, bool grounded, float stepPhase)
        {
            Speed = SpecGuard.NonNegativeFinite(speed, nameof(speed));
            LateralSpeed = RequireFinite(lateralSpeed, nameof(lateralSpeed));
            TurnRate = RequireFinite(turnRate, nameof(turnRate));
            Grounded = grounded;
            StepPhase = RequireFinite(stepPhase, nameof(stepPhase));
        }

        public float Speed { get; }

        public float LateralSpeed { get; }

        public float TurnRate { get; }

        public bool Grounded { get; }

        public float StepPhase { get; }

        private static float RequireFinite(float value, string paramName)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must be finite");
            }

            return value;
        }
    }

    public sealed class CameraFeelModel
    {
        // 半減で寄せると目標に届かないまま小さな端数が残り続けるので、この差より近づいたら目標にそろえて止める。
        public const float SettleThreshold = 1e-4f;

        private float _fovBoost;
        private float _roll;
        private float _bobWeight;
        private Vector3 _punch;
        private Vector3 _punchVelocity;

        public CameraFeelModel()
            : this(CameraFeelSpec.Default)
        {
        }

        public CameraFeelModel(CameraFeelSpec spec)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        public CameraFeelSpec Spec { get; }

        public bool IsSettled => _fovBoost == 0f && _roll == 0f && _bobWeight == 0f && _punch == Vector3.Zero && _punchVelocity == Vector3.Zero;

        public void Punch(Vector3 direction, float strength)
        {
            if (!IsFinite(direction))
            {
                throw new ArgumentOutOfRangeException(nameof(direction), direction, nameof(direction) + " must be finite");
            }

            SpecGuard.NonNegativeFinite(strength, nameof(strength));
            var length = direction.Length();
            if (!(length > 0f) || strength <= 0f || Spec.MaxPunch <= 0f)
            {
                return;
            }

            var kick = direction / length * Math.Min(strength, Spec.MaxPunch);
            _punch = ClampLength(_punch + kick, Spec.MaxPunch);
        }

        public CameraFeelSample Tick(float deltaSeconds, CameraFeelInput input, float motionScale)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            SpecGuard.Fraction(motionScale, nameof(motionScale));

            // motionScale は出力にだけ掛け、内部の状態は掛けずに進める。設定を途中で変えても、その時点の動きから途切れずに続けられる。
            _fovBoost = Approach(_fovBoost, FovTarget(input.Speed), Spec.FovHalfLife, deltaSeconds);
            _roll = Approach(_roll, RollTarget(input.LateralSpeed, input.TurnRate), Spec.RollHalfLife, deltaSeconds);
            _bobWeight = Approach(_bobWeight, BobTarget(input.Speed, input.Grounded), Spec.BobHalfLife, deltaSeconds);
            StepPunch(deltaSeconds);

            if (motionScale <= 0f)
            {
                return CameraFeelSample.Zero;
            }

            return new CameraFeelSample(
                _fovBoost * motionScale,
                _roll * motionScale,
                Bob(input.StepPhase) * (_bobWeight * motionScale),
                _punch * motionScale);
        }

        public void Reset()
        {
            _fovBoost = 0f;
            _roll = 0f;
            _bobWeight = 0f;
            _punch = Vector3.Zero;
            _punchVelocity = Vector3.Zero;
        }

        private float FovTarget(float speed)
        {
            var t = (speed - Spec.FovMinSpeed) / (Spec.FovMaxSpeed - Spec.FovMinSpeed);
            return Clamp(t, 0f, 1f) * Spec.MaxFovBoost;
        }

        private float RollTarget(float lateralSpeed, float turnRate)
        {
            var lean = (lateralSpeed / Spec.RollLateralSpeed) + (turnRate / Spec.RollTurnRate);
            return Clamp(lean, -1f, 1f) * Spec.MaxRoll;
        }

        // 立ち止まっても外から来る位相はその場に残るので、揺れの大きさを速さで絞って止まったときに 0 へ戻す。
        private float BobTarget(float speed, bool grounded)
        {
            return grounded ? Math.Min(1f, speed / Spec.BobFullSpeed) : 0f;
        }

        // 位相 0 は FootstepCadence が足音を鳴らす瞬間で、足が着いて体が一番沈むところにそろえる。
        private Vector3 Bob(float stepPhase)
        {
            var angle = 2.0 * Math.PI * (stepPhase - Math.Floor(stepPhase));
            return new Vector3(
                (float)Math.Sin(angle) * Spec.BobLateral,
                (float)-Math.Cos(angle) * Spec.BobVertical,
                0f);
        }

        // 1 フレームが長くても行き過ぎて発散しないよう、数値積分ではなく減衰振動の解の式で進める。
        private void StepPunch(float deltaSeconds)
        {
            if (deltaSeconds <= 0f || (_punch == Vector3.Zero && _punchVelocity == Vector3.Zero))
            {
                return;
            }

            var omega = 2.0 * Math.PI * Spec.PunchFrequency;
            var zeta = (double)Spec.PunchDamping;
            var t = (double)deltaSeconds;
            double xx;
            double xv;
            double vx;
            double vv;
            if (zeta < 1.0)
            {
                var damped = omega * Math.Sqrt(1.0 - (zeta * zeta));
                var decay = Math.Exp(-zeta * omega * t);
                var cos = Math.Cos(damped * t);
                var sin = Math.Sin(damped * t);
                xx = decay * (cos + (zeta * omega / damped * sin));
                xv = decay * sin / damped;
                vx = -decay * omega * omega / damped * sin;
                vv = decay * (cos - (zeta * omega / damped * sin));
            }
            else
            {
                var decay = Math.Exp(-omega * t);
                xx = decay * (1.0 + (omega * t));
                xv = decay * t;
                vx = -decay * omega * omega * t;
                vv = decay * (1.0 - (omega * t));
            }

            var punch = (_punch * (float)xx) + (_punchVelocity * (float)xv);
            var velocity = (_punch * (float)vx) + (_punchVelocity * (float)vv);
            if (punch.Length() < SettleThreshold && velocity.Length() < SettleThreshold * omega)
            {
                _punch = Vector3.Zero;
                _punchVelocity = Vector3.Zero;
                return;
            }

            _punch = punch;
            _punchVelocity = velocity;
        }

        private static float Approach(float current, float target, float halfLife, float deltaSeconds)
        {
            if (halfLife <= 0f)
            {
                return target;
            }

            var next = target + ((current - target) * (float)Math.Pow(2.0, -deltaSeconds / halfLife));
            return Math.Abs(next - target) < SettleThreshold ? target : next;
        }

        private static Vector3 ClampLength(Vector3 value, float max)
        {
            var length = value.Length();
            return length > max ? value * (max / length) : value;
        }

        private static float Clamp(float value, float min, float max)
        {
            return Math.Max(min, Math.Min(max, value));
        }

        private static bool IsFinite(Vector3 value)
        {
            return !(float.IsNaN(value.X) || float.IsInfinity(value.X)
                || float.IsNaN(value.Y) || float.IsInfinity(value.Y)
                || float.IsNaN(value.Z) || float.IsInfinity(value.Z));
        }
    }
}
