using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    public sealed class ConfrontationStage
    {
        public const int DefaultGaugeMax = 5;

        public const int DefaultPenalty = 1;

        // retryFlag を書かない対決に名前を付ける。作り手が既にある JSON に書き足さなくても、やり直しを保存に載せられるようにするため。
        public const string DefaultRetryFlagSuffix = ".retries";

        public ConfrontationStage(string damageFlag, IReadOnlyList<ConfrontationPart> parts, int gaugeMax = DefaultGaugeMax, int penalty = DefaultPenalty, string retryFlag = null)
        {
            DamageFlag = SpecLists.Id(damageFlag, nameof(damageFlag));
            RetryFlag = string.IsNullOrEmpty(retryFlag) ? DamageFlag + DefaultRetryFlagSuffix : SpecLists.Id(retryFlag, nameof(retryFlag));
            if (string.Equals(RetryFlag, DamageFlag, StringComparison.Ordinal))
            {
                throw new ArgumentException("retryFlag must differ from damageFlag '" + DamageFlag + "'", nameof(retryFlag));
            }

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

        // 段階に入ってから減ったゲージの合計を持つフラグ。やり直しでも戻さないのは、ゲームオーバーになったことを結末の条件に残すため。
        // 段階の位置とは別に事件のフラグとして保存に載せる。
        public string DamageFlag { get; }

        // やり直した回数を持つフラグ。今のゲージは DamageFlag からやり直すまでに使い切った分を引いて求め、保存から戻しても同じゲージになるようにする。
        public string RetryFlag { get; }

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
