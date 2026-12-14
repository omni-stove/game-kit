using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Shooter.Core
{
    public sealed class MeleeWeaponSpec
    {
        public const int DefaultSwingDamage = 35;
        public const float DefaultSwingReach = 2f;
        public const float DefaultSwingArcDegrees = 80f;
        public const float DefaultSwingSeconds = 0.4f;
        public const float DefaultSwingCooldownSeconds = 0.1f;
        public const float DefaultSwingImpactSeconds = 0.15f;
        public const float DefaultSwingLungeDistance = 0.3f;

        // これより短く押して離したら、溜めずにふつうに振る。クリックのたびに少しだけ溜まった振りにならないように。
        public const float DefaultChargeDelaySeconds = 0.2f;

        public const float DefaultChargeSeconds = 0.8f;

        // 振り終えてからこの秒数のうちに次を振れば、コンボの次の段を振る。過ぎたら最初の段に戻る。
        public const float DefaultComboResetSeconds = 0.5f;

        public static readonly MeleeSpec DefaultSwing = new MeleeSpec(
            DefaultSwingDamage,
            DefaultSwingReach,
            DefaultSwingArcDegrees,
            DefaultSwingSeconds,
            DefaultSwingCooldownSeconds,
            DefaultSwingImpactSeconds,
            DefaultSwingLungeDistance);

        public static readonly MeleeWeaponSpec Default = new MeleeWeaponSpec();

        public MeleeWeaponSpec(
            MeleeSpec swing = null,
            MeleeSpec heavySwing = null,
            float chargeDelaySeconds = DefaultChargeDelaySeconds,
            float chargeSeconds = DefaultChargeSeconds,
            MeleeThrowSpec @throw = null,
            IReadOnlyList<MeleeSpec> followUps = null,
            float comboResetSeconds = DefaultComboResetSeconds)
        {
            Swing = swing ?? DefaultSwing;
            HeavySwing = heavySwing;
            if (heavySwing != null && SweepsAgainst(Swing.Path, heavySwing.Path))
            {
                throw new ArgumentException("heavySwing path must sweep the same way as swing path", nameof(heavySwing));
            }

            ChargeDelaySeconds = SpecGuard.NonNegativeFinite(chargeDelaySeconds, nameof(chargeDelaySeconds));
            ChargeSeconds = SpecGuard.PositiveFinite(chargeSeconds, nameof(chargeSeconds));
            Throw = @throw;
            ComboResetSeconds = SpecGuard.NonNegativeFinite(comboResetSeconds, nameof(comboResetSeconds));
            var combo = new List<MeleeSpec> { Swing };
            if (followUps != null)
            {
                foreach (var step in followUps)
                {
                    combo.Add(step ?? throw new ArgumentNullException(nameof(followUps), "followUps must not contain null"));

                    // 待ち時間は振り終えてから数えるので (MeleeSpec.CooldownSeconds)、それより短い受付ではどの段にも進めない。
                    if (step.CooldownSeconds > ComboResetSeconds)
                    {
                        throw new ArgumentOutOfRangeException(
                            nameof(comboResetSeconds), comboResetSeconds, "comboResetSeconds must be at least every combo step's cooldownSeconds");
                    }
                }

                if (combo.Count > 1 && Swing.CooldownSeconds > ComboResetSeconds)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(comboResetSeconds), comboResetSeconds, "comboResetSeconds must be at least every combo step's cooldownSeconds");
                }
            }

            Combo = combo;
        }

        public MeleeSpec Swing { get; }

        public MeleeSpec HeavySwing { get; }

        public float ChargeDelaySeconds { get; }

        public float ChargeSeconds { get; }

        public MeleeThrowSpec Throw { get; }

        // ふつうに振る (溜めずに振る) たびに順に振る段。最初の段は Swing で、段が 1 つなら毎回 Swing を振る。溜めた振りは段に数えない。
        public IReadOnlyList<MeleeSpec> Combo { get; }

        public bool HasCombo => Combo.Count > 1;

        public float ComboResetSeconds { get; }

        public bool CanCharge => HeavySwing != null;

        public bool CanThrow => Throw != null;

        public float ChargeFraction(float heldSeconds)
        {
            if (!CanCharge || !(heldSeconds > ChargeDelaySeconds))
            {
                return 0f;
            }

            return Math.Min(1f, (heldSeconds - ChargeDelaySeconds) / ChargeSeconds);
        }

        // 溜めた分だけ、ふつうの振りから溜め切った振りへ全部の値を寄せる。途中で離しても溜めた分の強さが出るように。
        public MeleeSpec SwingFor(float chargeFraction)
        {
            if (!CanCharge || !(chargeFraction > 0f))
            {
                return Swing;
            }

            if (chargeFraction >= 1f)
            {
                return HeavySwing;
            }

            var light = Swing;
            var heavy = HeavySwing;
            var t = chargeFraction;
            var swingSeconds = light.SwingSeconds + ((heavy.SwingSeconds - light.SwingSeconds) * t);
            var impactSeconds = Math.Min(light.ImpactSeconds + ((heavy.ImpactSeconds - light.ImpactSeconds) * t), swingSeconds);
            float lightDamage = light.Damage;
            float heavyDamage = heavy.Damage;
            return new MeleeSpec(
                (int)Math.Round(lightDamage + ((heavyDamage - lightDamage) * t), MidpointRounding.AwayFromZero),
                light.Reach + ((heavy.Reach - light.Reach) * t),
                light.ArcDegrees + ((heavy.ArcDegrees - light.ArcDegrees) * t),
                swingSeconds,
                light.CooldownSeconds + ((heavy.CooldownSeconds - light.CooldownSeconds) * t),
                impactSeconds,
                light.LungeDistance + ((heavy.LungeDistance - light.LungeDistance) * t),
                path: FitPath(MeleePath.Lerp(light.Path, heavy.Path, t), swingSeconds - impactSeconds),
                motion: t < 0.5f ? light.Motion : heavy.Motion);
        }

        // 同じ型で向きが逆の軌道を寄せると、溜めの途中で始めと終わりが同じ角度になり、MeleePath が作れず振った瞬間に例外になる。
        private static bool SweepsAgainst(MeleePath light, MeleePath heavy)
        {
            if (light == null || heavy == null || light.Style != heavy.Style || light.Style == MeleePathStyle.Thrust)
            {
                return false;
            }

            return Math.Sign(light.ToDegrees - light.FromDegrees) != Math.Sign(heavy.ToDegrees - heavy.FromDegrees);
        }

        // 軌道の型が違って片方の軌道をそのまま使うと、寄せた振りの秒数に刃が通り終えるまでが収まらないことがある。
        private static MeleePath FitPath(MeleePath path, float availableSeconds)
        {
            if (path == null || path.ActiveSeconds <= availableSeconds)
            {
                return path;
            }

            return new MeleePath(path.Style, path.FromDegrees, path.ToDegrees, path.WidthDegrees, Math.Max(0f, availableSeconds), path.MaxTargets);
        }
    }
}
