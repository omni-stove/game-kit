using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    // 章の結末をフラグの条件で選び、選んだ分かれ道のスクリプトを最後まで流したら段階を終える。
    public sealed class EndingStageType : IStageType
    {
        public const string EndingId = "ending";

        public const string ResultFlagItem = "resultFlag";
        public const string BranchesItem = "branches";

        public const string IdItem = SpecJsonReader.IdItem;
        public const string ScriptIdItem = "scriptId";
        public const string ConditionsItem = "conditions";

        private static readonly string[] _itemNames = { ResultFlagItem, BranchesItem };

        public static IReadOnlyList<string> BranchItemNames { get; } = new[] { IdItem, ScriptIdItem, ConditionsItem };

        public string Id => EndingId;

        public IReadOnlyList<string> ItemNames => _itemNames;

        public object Read(ServerDataJson.Fields fields)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            var resultFlag = SpecJsonReader.RequireText(fields, ResultFlagItem);
            var branches = SpecJsonReader.ReadUniqueList(fields, BranchesItem, BranchItemNames, ReadBranch, b => b.Id, "branch", MissingList.Required);
            return new EndingStage(resultFlag, branches);
        }

        public void Check(StageCheck check)
        {
            if (check == null)
            {
                throw new ArgumentNullException(nameof(check));
            }

            var ending = check.Data<EndingStage>();
            foreach (var branch in ending.Branches)
            {
                if (check.Catalog.Scripts.Find(branch.ScriptId) == null)
                {
                    throw check.Fail(BranchesItem, "branch '" + branch.Id + "' runs the unknown script '" + branch.ScriptId + "'");
                }

                StageConditionsJson.Check(check, BranchesItem, "branch '" + branch.Id + "'", branch.Conditions);
            }
        }

        public IStageRun Begin(StageSpec stage, CaseProgress progress, int position)
        {
            if (progress == null)
            {
                throw new ArgumentNullException(nameof(progress));
            }

            var check = new StageCheck(stage, progress.Content.Catalog);
            Check(check);
            var ending = check.Data<EndingStage>();

            // どの分かれ道を流していたかはフラグを戻してからでないと分からないので、ここではどれかに収まるかだけを見る。
            var longest = 0;
            foreach (var branch in ending.Branches)
            {
                longest = Math.Max(longest, check.Catalog.Scripts.Find(branch.ScriptId).Commands.Count);
            }

            if (position < 0 || position > longest)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(position), position, "stage '" + stage.Id + "' position must be between 0 and the number of commands of its longest branch script");
            }

            return new EndingStageRun(stage, ending, progress, position);
        }

        private static EndingBranch ReadBranch(ServerDataJson.Fields fields)
        {
            var id = SpecJsonReader.RequireText(fields, IdItem);
            var scriptId = SpecJsonReader.RequireText(fields, ScriptIdItem);
            var conditions = StageConditionsJson.Read(fields, ConditionsItem);
            return new EndingBranch(id, scriptId, conditions);
        }
    }
}
