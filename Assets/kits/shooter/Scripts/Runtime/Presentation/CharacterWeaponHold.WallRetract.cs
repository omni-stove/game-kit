using System;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    public sealed partial class CharacterWeaponHold
    {
        private readonly WeaponRetract _retract = new WeaponRetract();
        private WeaponWallProbe _wallProbe;
        private (float, float, float, float) _retractSpecKey;
        private bool _retractSpecBuilt;

        public float RetractMeters => _retract.RetractMeters;

        public float LowerDegrees => _retract.LowerDegrees;

        // 伏せ・パルクール・泳ぎは体ごと地面や縁や水面に沿い、すぐ前の物を壁と取り違える。
        public static bool RetractsFromWalls(CharacterPoseParameters pose, bool prone)
        {
            return !pose.Swimming && pose.Parkour == CharacterPose.ParkourNone && !prone;
        }

        public static void Retract(Transform model, Vector3 grip, Vector3 muzzle, float retractMeters, float lowerDegrees)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            var barrel = muzzle - grip;
            var back = barrel.sqrMagnitude > 0f ? barrel.normalized : model.forward;
            var pivot = grip - (back * retractMeters);

            // 銃身が銃の前を向かないモデルもあるので、銃の右でなく銃身に直交する軸で下げる。
            var axis = Vector3.Cross(model.up, back);
            if (axis.sqrMagnitude < 1e-8f)
            {
                axis = model.right;
            }

            var turn = Quaternion.AngleAxis(lowerDegrees, axis.normalized);
            model.SetPositionAndRotation(pivot + (turn * (model.position - grip)), turn * model.rotation);
        }

        private void RetractFromWall(CharacterWeaponHoldSettings settings, CharacterPoseParameters pose, float deltaSeconds)
        {
            if (!settings.WallRetract)
            {
                _retract.Reset();
                return;
            }

            _retract.Spec = RetractSpec(settings);
            var grip = _model.TransformPoint(_pose.Grip);
            var muzzle = _model.TransformPoint(_muzzle);
            var prone = _mock != null && _mock.Reader != null && _mock.Reader.Current.IsProne;

            // 引かない姿勢でも、壁が無いとみなして寄せ戻す。その場で 0 にすると銃が跳ぶ。
            var wall = RetractsFromWalls(pose, prone)
                ? (_wallProbe ??= new WeaponWallProbe()).Measure(
                    grip, muzzle, NonNegative(settings.WallProbeBeyondMuzzle), NonNegative(settings.WallProbeRadius), settings.WallMask, transform, _model)
                : float.PositiveInfinity;
            _retract.Tick(deltaSeconds, Vector3.Distance(grip, muzzle), wall);
            if (!_retract.IsAtRest)
            {
                Retract(_model, grip, muzzle, _retract.RetractMeters, _retract.LowerDegrees);
            }
        }

        private WeaponRetractSpec RetractSpec(CharacterWeaponHoldSettings settings)
        {
            var key = (settings.WallMaxRetractMeters, settings.WallMaxLowerDegrees, settings.WallMarginMeters, settings.WallBlendSeconds);
            if (_retractSpecBuilt && key.Equals(_retractSpecKey))
            {
                return _retract.Spec;
            }

            _retractSpecKey = key;
            _retractSpecBuilt = true;
            try
            {
                return settings.ToWeaponRetractSpec();
            }
            catch (ArgumentException e)
            {
                Debug.LogWarning($"{LogTag} '{name}' の壁際で銃を引く設定が使えないので、既定値で引きます: {e.Message}", this);
                return WeaponRetractSpec.Default;
            }
        }

        // インスペクターで入れた値が負や無限だと、探す部品が投げて持ち方ごと止まる。
        private static float NonNegative(float value)
        {
            return value > 0f && !float.IsInfinity(value) ? value : 0f;
        }
    }
}
