using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.World;

namespace Arena.Core
{
    // 1 つのスロットの撃ち方。引き金を引くと cooldown を数え始め、delay の後に count 発を spread の角度へ広げて出す。
    public sealed class ShotEmitter
    {
        // 毎フレームの秒を引き続けると float の誤差で 0 をわずかに越えず 1 フレーム遅れるので、この幅は 0 とみなす。
        private const float _timeEpsilon = 1e-5f;

        public ShotEmitter(ShotPatternSpec spec, int ownerId)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            OwnerId = ownerId;
        }

        public ShotPatternSpec Spec { get; }

        public int OwnerId { get; }

        public float CooldownRemaining { get; private set; }

        // 引き金を引いてから、まだ弾を出していない間。
        public bool IsPending { get; private set; }

        public float DelayRemaining { get; private set; }

        // 弾を出した回数。出したその刻みで当たって消えた弾も、呼び出し側が前後の差で気づける。
        public int ReleaseCount { get; private set; }

        public bool IsReady => CooldownRemaining <= 0f && !IsPending;

        // muzzle と aim は弾を出すフレームのものを使う。delay の間に機体が動いても、出す時の銃口と向きから撃つ。
        public void Tick(float deltaSeconds, bool trigger, Vector3 muzzle, Vector3 aim, ICollection<Projectile> spawned)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be a finite value of 0 or more");
            }

            if (spawned == null)
            {
                throw new ArgumentNullException(nameof(spawned));
            }

            CooldownRemaining = Settle(CooldownRemaining - deltaSeconds);
            if (IsPending)
            {
                DelayRemaining = Settle(DelayRemaining - deltaSeconds);
                if (DelayRemaining <= 0f)
                {
                    Release(muzzle, aim, spawned);
                }
            }

            if (!trigger || !IsReady)
            {
                return;
            }

            CooldownRemaining = Spec.Cooldown;
            if (Spec.Delay > 0f)
            {
                IsPending = true;
                DelayRemaining = Spec.Delay;
                return;
            }

            Release(muzzle, aim, spawned);
        }

        // 転んだときなどに、まだ出していない弾を出さずに捨てる。cooldown はそのまま数える。
        public void Cancel()
        {
            IsPending = false;
            DelayRemaining = 0f;
        }

        // count 発の向き。spread が 360 度なら一周を count 等分し、それより狭ければ両端を spread の端に置く。
        public static Vector3 DirectionOf(ShotPatternSpec spec, Vector3 aim, int index)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (index < 0 || index >= spec.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "index must be from 0 to count - 1");
            }

            var unit = Projectile.UnitOf(aim, nameof(aim));
            if (spec.Count == 1 || spec.Spread <= 0f)
            {
                return unit;
            }

            var degrees = spec.Spread >= 360f
                ? 360f * index / spec.Count
                : (-0.5f * spec.Spread) + (spec.Spread * index / (spec.Count - 1));
            var yaw = Quaternion.CreateFromAxisAngle(Vector3.UnitY, degrees * (float)(Math.PI / 180.0));
            return WorldGeometry.SafeNormalize(Vector3.Transform(unit, yaw), unit);
        }

        private void Release(Vector3 muzzle, Vector3 aim, ICollection<Projectile> spawned)
        {
            IsPending = false;
            DelayRemaining = 0f;
            ReleaseCount++;
            for (var i = 0; i < Spec.Count; i++)
            {
                spawned.Add(new Projectile(Spec, OwnerId, muzzle, DirectionOf(Spec, aim, i)));
            }
        }

        private static float Settle(float seconds)
        {
            return seconds <= _timeEpsilon ? 0f : seconds;
        }
    }
}
