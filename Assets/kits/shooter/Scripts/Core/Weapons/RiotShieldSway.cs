using System;
using System.Numerics;

namespace Shooter.Core
{
    /// <summary>
    /// 持った盾の歩行の揺れ (<see cref="RiotShieldSpec.Sway"/>)。表示ではなくゲームの状態で、盾の板 (当たり判定) ごと動かす。
    /// オフラインの HeldRiotShield とサーバーの ServerHitboxes が同じ所に板を置くよう、揺れの進め方と板の置き方をここ 1 か所に持つ。
    /// 位置と向きは持ち主から見た向き (右が +X・上が +Y・前が +Z)。
    /// </summary>
    public sealed class RiotShieldSway
    {
        /// <summary>これより速い (m/s) 位置の変化は瞬間移動 (置き直しや復活) と見て、揺らさない。</summary>
        public const float MaxSpeed = 30f;

        private const float _degreesToRadians = MathF.PI / 180f;

        private readonly WalkBob _bob = new WalkBob();
        private Vector3? _lastPosition;

        public RiotShieldSway(RiotShieldSwaySpec spec)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        public RiotShieldSwaySpec Spec { get; }

        /// <summary>位相 (ラジアン、0 から 2π)。0 から盾を持つ腕が前へ振れ始める。</summary>
        public float Phase => _bob.Phase;

        public float Weight => _bob.Weight;

        /// <summary>構えた置き方からの位置のずれ (m)。</summary>
        public Vector3 Offset => new Vector3(
            _bob.Side * Spec.HorizontalMeters * _bob.Weight,
            _bob.StepDip * Spec.VerticalMeters * _bob.Weight,
            0f);

        /// <summary>正面の上への向き (度)。足が着いて沈むときに負になり、前へ倒れる。</summary>
        public float PitchUpDegrees => _bob.StepDip * Spec.PitchDegrees * _bob.Weight;

        /// <summary>正面の右への振れ (度)。左右に振れた向きと同じ向きに振れる。</summary>
        public float YawRightDegrees => _bob.Side * Spec.YawDegrees * _bob.Weight;

        /// <summary>左への傾き (度)。振れた側へ傾く。</summary>
        public float RollLeftDegrees => -_bob.Side * Spec.RollDegrees * _bob.Weight;

        /// <summary>
        /// 盾の板の中心を軸にした揺れの回し。Unity の Quaternion.Euler(-PitchUpDegrees, YawRightDegrees, RollLeftDegrees) と同じ成分になる
        /// (Z・X・Y の順に回す)。
        /// </summary>
        public Quaternion Rotation => Quaternion.CreateFromYawPitchRoll(
            YawRightDegrees * _degreesToRadians, -PitchUpDegrees * _degreesToRadians, RollLeftDegrees * _degreesToRadians);

        /// <summary>
        /// 走って盾を下げている間に構えの位置へ戻す割合 (0 から 1)。左右の 1 往復 (2 歩) に 1 回、盾を持つ腕を前へ振りきったところで
        /// <see cref="RiotShieldSwaySpec.SprintLift"/> になり、振り戻すと 0 に戻る。走り出し・止まり際は揺れの幅に合わせて小さくなる。
        /// </summary>
        public float SprintLift => Spec.SprintLift * 0.5f * (1f + _bob.Side) * Math.Min(1f, _bob.Weight);

        /// <summary>持ち主の水平の速さ (m/s) で <paramref name="deltaSeconds"/> 秒進める。</summary>
        public void Step(float deltaSeconds, float horizontalSpeed)
        {
            _bob.Step(deltaSeconds, horizontalSpeed, Spec.CyclesPerMeter, Spec.ReferenceSpeed, Spec.MaxScale, Spec.Sharpness);
        }

        /// <summary>
        /// 持ち主の今の位置 (原点) から、前に渡した位置との水平の差で速さを出して進める。最初の呼び出しと、
        /// <see cref="MaxSpeed"/> より速い移動は止まっていたと見る。持ち主が何で動くか (入力・経路・押し出し) によらず同じに揺らすため。
        /// </summary>
        public void StepTo(float deltaSeconds, Vector3 holderPosition)
        {
            Step(deltaSeconds, SpeedTo(deltaSeconds, holderPosition));
        }

        /// <summary>前の位置を忘れる。次の <see cref="StepTo"/> は止まっていたと見る。</summary>
        public void ForgetPosition()
        {
            _lastPosition = null;
        }

        /// <summary>持ち主の原点 <paramref name="holderPosition"/> と水平の向き <paramref name="yaw"/> (ラジアン) から、構えた盾の板の中心。</summary>
        public static Vector3 PlateCenter(Vector3 holderPosition, float yaw, Vector3 swayOffset)
        {
            var local = new Vector3(0f, 0f, RiotShieldSpec.HeldForward) + swayOffset;
            return holderPosition + Vector3.Transform(local, YawRotation(yaw));
        }

        /// <summary>構えた盾の板の向き。持ち主の向きに揺れの回しを重ねる。</summary>
        public static Quaternion PlateRotation(float yaw, Quaternion swayRotation)
        {
            return Quaternion.Normalize(YawRotation(yaw) * swayRotation);
        }

        private static Quaternion YawRotation(float yaw)
        {
            return Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw);
        }

        private float SpeedTo(float deltaSeconds, Vector3 position)
        {
            var last = _lastPosition;
            _lastPosition = position;
            if (!last.HasValue || !(deltaSeconds > 0f))
            {
                return 0f;
            }

            var dx = position.X - last.Value.X;
            var dz = position.Z - last.Value.Z;
            var speed = MathF.Sqrt((dx * dx) + (dz * dz)) / deltaSeconds;
            return speed > MaxSpeed || float.IsNaN(speed) ? 0f : speed;
        }
    }
}
