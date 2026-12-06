using System;
using GameKit.Core;

namespace Adv.Core
{
    // 対決の 1 区切り。証言か推理のどちらか 1 つを持つ。
    public sealed class ConfrontationPart
    {
        public ConfrontationPart(
            string id,
            TestimonySpec testimony = null,
            DeductionSpec deduction = null,
            int penalty = 0,
            string clearScriptId = null,
            string missScriptId = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            if ((testimony == null) == (deduction == null))
            {
                throw new ArgumentException("part '" + Id + "' must have either a testimony or a deduction, not both or neither", nameof(testimony));
            }

            Testimony = testimony;
            Deduction = deduction;
            Penalty = SpecGuard.NonNegative(penalty, nameof(penalty));
            ClearScriptId = SpecGuard.ReferenceId(clearScriptId);
            MissScriptId = SpecGuard.ReferenceId(missScriptId);
        }

        public string Id { get; }

        public ConfrontationPartKind Kind => Testimony != null ? ConfrontationPartKind.Testimony : ConfrontationPartKind.Deduction;

        // 推理の部分なら null
        public TestimonySpec Testimony { get; }

        // 証言の部分なら null
        public DeductionSpec Deduction { get; }

        // 0 なら段階の減る量を使う。
        public int Penalty { get; }

        // 正解の後に流すスクリプト。空なら何も流さずに次へ進む。
        public string ClearScriptId { get; }

        // 間違えてゲージが残ったときに流すスクリプト。空なら何も流さない。
        public string MissScriptId { get; }
    }
}
