using System;

namespace GameKit.Core
{
    public static class StoryCameraResume
    {
        // セーブから途中の位置で戻すとき、カメラを置くショットを決めるのに使う。
        // jump をたどると飛び元が一つに決まらないので、命令の並び順だけでさかのぼる。
        // 無ければ null。index は命令の数 (終えた位置) まで渡せる。
        public static StoryCommand Find(StoryScript script, int index)
        {
            if (script == null)
            {
                throw new ArgumentNullException(nameof(script));
            }

            if (index < 0 || index > script.Commands.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "index must be between 0 and the number of commands");
            }

            for (var i = Math.Min(index, script.Commands.Count - 1); i >= 0; i--)
            {
                var command = script.Commands[i];
                if (command.Type == StoryCutsceneCommands.CutsceneId || command.Type == StoryCutsceneCommands.ShotId)
                {
                    return command;
                }
            }

            return null;
        }
    }
}
