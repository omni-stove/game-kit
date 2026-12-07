using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.World;

namespace GameKit.Core
{
    public sealed class ShotEmitter
    {
        // 毎刻みの秒を引き続けると float の誤差で 0 をわずかに越えず 1 刻み遅れるので、この幅は 0 とみなす。
        private const float _timeEpsilon = 1e-5f;

        public ShotEmitter(ShotPatternSpec spec, int ownerId)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            OwnerId = ownerId;
        }

        public ShotPatternSpec Spec { get; }

        public int OwnerId { get; }

        public float CooldownRemaining { get; private set; }

        public bool IsPending { get; private set; }

        public float DelayRemaining { get; private set; }

        // 出した弾の数ではなく回数を数えるのは、出したその刻みで当たって消えた弾があっても、呼び出し側が前後の差で撃ったと気づけるようにするため。
        public int ReleaseCount { get; private set; }

        public bool IsReady => CooldownRemaining <= 0f && !IsPending;

        // 引き金を引いた刻みの銃口と向きを覚えないのは、delay の間に撃ち手が動いても、出す刻みの銃口と向きから撃つため。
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

        // cooldown を戻さないのは、転ぶたびに撃ち直せて連射が速まらないようにするため。
        public void Cancel()
        {
            IsPending = false;
            DelayRemaining = 0f;
        }

        // spread が 360 度なら両端を同じ向きに重ねないよう一周を count 等分し、それより狭ければ両端を spread の端に置く。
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
