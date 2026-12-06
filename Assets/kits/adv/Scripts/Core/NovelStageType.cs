using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    // core のイベントスクリプトを流し、最後まで流れたら段階を終える。
    public sealed class NovelStageType : IStageType
    {
        public const string NovelId = "novel";

        public const string ScriptIdItem = "scriptId";

        private static readonly string[] _itemNames = { ScriptIdItem };

        public string Id => NovelId;

        public IReadOnlyList<string> ItemNames => _itemNames;

        public object Read(ServerDataJson.Fields fields)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            return new NovelStage(SpecJsonReader.RequireText(fields, ScriptIdItem));
        }

        public void Check(StageCheck check)
        {
            if (check == null)
            {
                throw new ArgumentNullException(nameof(check));
            }

            var novel = check.Data<NovelStage>();
            if (check.Catalog.Scripts.Find(novel.ScriptId) == null)
            {
                throw check.Fail(ScriptIdItem, "runs the unknown script '" + novel.ScriptId + "'");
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
            var script = check.Catalog.Scripts.Find(check.Data<NovelStage>().ScriptId);
            if (position < 0 || position > script.Commands.Count)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(position), position, "stage '" + stage.Id + "' position must be between 0 and the number of commands of script '" + script.Id + "'");
            }

            return new NovelStageRun(stage, script, progress, position);
        }
    }
}
