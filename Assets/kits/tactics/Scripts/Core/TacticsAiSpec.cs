using System;
using GameKit.Core;

namespace Tactics.Core
{
    // 敵の効用 AI の重み。どの重みも大きさだけを持ち、足すか引くか (受ける危険は引く) は AI の側で決める。
    // 負の重みを許すと「撃破を避ける」のような向きの逆転がデータから起き、重みの意味が読み手ごとにずれるため。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class TacticsAiSpec
    {
        public const float DefaultDamageWeight = 1f;
        public const float DefaultKillWeight = 10f;
        public const float DefaultDangerWeight = 0.5f;
        public const float DefaultApproachWeight = 0.5f;
        public const bool DefaultWaitUntilInRange = false;

        public TacticsAiSpec(
            string id,
            float damageWeight = DefaultDamageWeight,
            float killWeight = DefaultKillWeight,
            float dangerWeight = DefaultDangerWeight,
            float approachWeight = DefaultApproachWeight,
            bool waitUntilInRange = DefaultWaitUntilInRange)
        {
            Id = SpecGuard.ReferenceId(id);
            if (Id.Length == 0)
            {
                throw new ArgumentException("id must not be empty", nameof(id));
            }

            DamageWeight = SpecGuard.NonNegativeFinite(damageWeight, nameof(damageWeight));
            KillWeight = SpecGuard.NonNegativeFinite(killWeight, nameof(killWeight));
            DangerWeight = SpecGuard.NonNegativeFinite(dangerWeight, nameof(dangerWeight));
            ApproachWeight = SpecGuard.NonNegativeFinite(approachWeight, nameof(approachWeight));
            WaitUntilInRange = waitUntilInRange;
        }

        public string Id { get; }

        public float DamageWeight { get; }

        public float KillWeight { get; }

        public float DangerWeight { get; }

        public float ApproachWeight { get; }

        public bool WaitUntilInRange { get; }
    }
}
