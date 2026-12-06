using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    // StoryCommands.ReadConditions を使わないのは、IStageType.Read が事件の StoryFlagRules を受け取らず、
    // ゲームが足した比べ方のキーを読み込みで断ってしまうため。キーは段階の種類の Check で事件の StoryFlagRules と照らす。
    public static class StageConditionsJson
    {
        // 書かなければ null を返す。
        public static List<StoryFlagCondition> Read(ServerDataJson.Fields fields, string arrayName)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            return SpecJsonReader.ReadList(fields, arrayName, DialogueJson.ConditionItemNames, entry =>
            {
                var flag = SpecJsonReader.RequireText(entry, DialogueJson.FlagItem);
                var comparison = entry.ReadString(DialogueJson.ComparisonItem, StoryFlagCondition.DefaultComparison);
                var value = entry.ReadInt(DialogueJson.ValueItem, StoryFlagCondition.DefaultValue);
                return new StoryFlagCondition(flag, comparison, value);
            });
        }

        // 誤りは check.Fail で item の項目として断る。what は誤りの場所を示す前置き
        public static void Check(StageCheck check, string item, string what, IReadOnlyList<StoryFlagCondition> conditions)
        {
            if (check == null)
            {
                throw new ArgumentNullException(nameof(check));
            }

            if (conditions == null)
            {
                return;
            }

            foreach (var condition in conditions)
            {
                if (!check.Catalog.Rules.HasComparison(condition.Comparison))
                {
                    throw check.Fail(item, what + " compares with the unknown key '" + condition.Comparison + "'");
                }
            }
        }
    }
}
