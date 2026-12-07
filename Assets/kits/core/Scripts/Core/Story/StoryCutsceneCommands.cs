using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // カットの一覧を引く口が要るので StoryCommands.Builtins には入れず、ゲームが StoryCommandSet.With で足す。
    public static class StoryCutsceneCommands
    {
        public const string CutsceneId = "cutscene";
        public const string ShotId = "shot";

        public const string CutsceneIdItem = "cutsceneId";
        public const string ShotIdItem = "shotId";
        public const string SkipToItem = "skipTo";

        public static IReadOnlyList<string> CutsceneItemNames { get; } = new[] { CutsceneIdItem, SkipToItem };

        public static IReadOnlyList<string> ShotItemNames { get; } = new[] { CutsceneIdItem, ShotIdItem, SkipToItem };

        // カメラを動かすのはゲームなので、どちらの命令も止まり、ゲームが動かし終えてから Resume を呼ぶ。
        public static IReadOnlyList<IStoryCommandType> Types(Func<string, CutsceneSpec> find)
        {
            if (find == null)
            {
                throw new ArgumentNullException(nameof(find));
            }

            return new IStoryCommandType[]
            {
                new StoryCommandType<StoryCutscene>(
                    CutsceneId,
                    CutsceneItemNames,
                    ReadCutscene,
                    (cutscene, runner) => StoryStep.Suspend,
                    (cutscene, check) => CheckCutscene(cutscene, check, find)),
                new StoryCommandType<StoryShot>(
                    ShotId,
                    ShotItemNames,
                    ReadShot,
                    (shot, runner) => StoryStep.Suspend,
                    (shot, check) => CheckShot(shot, check, find)),
            };
        }

        private static StoryCutscene ReadCutscene(ServerDataJson.Fields fields, StoryFlagRules rules)
        {
            var cutsceneId = SpecJsonReader.RequireText(fields, CutsceneIdItem);
            var skipTo = fields.ReadString(SkipToItem, null);
            return SpecJsonReader.Build(fields, CutsceneItemNames, () => new StoryCutscene(cutsceneId, skipTo));
        }

        private static StoryShot ReadShot(ServerDataJson.Fields fields, StoryFlagRules rules)
        {
            var cutsceneId = SpecJsonReader.RequireText(fields, CutsceneIdItem);
            var shotId = SpecJsonReader.RequireText(fields, ShotIdItem);
            var skipTo = fields.ReadString(SkipToItem, null);
            return SpecJsonReader.Build(fields, ShotItemNames, () => new StoryShot(cutsceneId, shotId, skipTo));
        }

        private static void CheckCutscene(StoryCutscene cutscene, StoryCommandCheck check, Func<string, CutsceneSpec> find)
        {
            Find(cutscene.CutsceneId, check, find);
            check.Label(cutscene.SkipTo);
        }

        private static void CheckShot(StoryShot shot, StoryCommandCheck check, Func<string, CutsceneSpec> find)
        {
            var spec = Find(shot.CutsceneId, check, find);
            if (spec.FindShot(shot.ShotId) == null)
            {
                throw check.Fail("moves to the shot '" + shot.ShotId + "' the cutscene '" + shot.CutsceneId + "' does not have");
            }

            check.Label(shot.SkipTo);
        }

        private static CutsceneSpec Find(string cutsceneId, StoryCommandCheck check, Func<string, CutsceneSpec> find)
        {
            return find(cutsceneId) ?? throw check.Fail("plays the unknown cutscene '" + cutsceneId + "'");
        }
    }
}
