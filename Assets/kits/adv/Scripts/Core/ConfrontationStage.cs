using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    public sealed class ConfrontationStage
    {
        public const int DefaultGaugeMax = 5;

        public const int DefaultPenalty = 1;

        public ConfrontationStage(string damageFlag, IReadOnlyList<ConfrontationPart> parts, int gaugeMax = DefaultGaugeMax, int penalty = DefaultPenalty)
        {
            DamageFlag = SpecLists.Id(damageFlag, nameof(damageFlag));
            if (parts == null)
            {
                throw new ArgumentNullException(nameof(parts));
            }

            // 部分の無い対決は始めた途端に終わり、作り手の書き忘れに気づけない。
            if (parts.Count == 0)
            {
                throw new ArgumentException("parts must have at least one part", nameof(parts));
            }

            Parts = Array.AsReadOnly(SpecLists.UniqueById(parts, p => p.Id, nameof(parts)));
            GaugeMax = SpecGuard.AtLeast(gaugeMax, 1, nameof(gaugeMax));
            Penalty = SpecGuard.AtLeast(penalty, 1, nameof(penalty));
        }

        // ゲージの減った量を持つフラグ。段階の位置とは別に事件のフラグとして保存に載せ、結末の条件にも使えるようにする。
        public string DamageFlag { get; }

        // 書いた順に進める。
        public IReadOnlyList<ConfrontationPart> Parts { get; }

        public int GaugeMax { get; }

        // 部分が自分の減る量を持たないときに使う。
        public int Penalty { get; }

        public int PenaltyOf(ConfrontationPart part)
        {
            if (part == null)
            {
                throw new ArgumentNullException(nameof(part));
            }

            return part.Penalty > 0 ? part.Penalty : Penalty;
        }
    }
}
