using System.Collections.Generic;

namespace GameKit.Core
{
    public static class StoryScriptJson
    {
        public const string ResourcePath = "Tuning/story-scripts";

        public const string ScriptsItem = "scripts";

        public const string IdItem = "id";
        public const string CommandsItem = "commands";

        public const string TypeItem = "type";
        public const string LabelItem = "label";

        // 根から選択肢の条件のオブジェクトまで 9 段になり、ゲームの命令がもう 1 段入れ子にしても読めるよう余裕を持たせる。
        public const int MaxDepth = 12;

        private const string _kind = "story script JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { ScriptsItem };

        public static IReadOnlyList<string> ScriptItemNames { get; } = new[] { IdItem, CommandsItem };

        public static IReadOnlyList<string> CommandItemNames { get; } = new[] { TypeItem, LabelItem };

        // 命令の種類と比べ方・変え方のキーは、走らせるときと同じものを渡すと、知らない種類やキーを読み込みで項目名付きで断れる。
        public static StoryScriptSpec Parse(string text, string sourceName, StoryCommandSet commands = null, StoryFlagRules rules = null)
        {
            var set = commands ?? StoryCommandSet.Default;
            var known = rules ?? StoryFlagRules.Default;
            return SpecJsonReader.Read(text, sourceName, _kind, MaxDepth, ItemNames, fields =>
            {
                var scripts = SpecJsonReader.ReadList(fields, ScriptsItem, ScriptItemNames, entry => ReadScript(entry, set, known));
                return SpecJsonReader.Build(fields, ItemNames, () => new StoryScriptSpec(scripts));
            });
        }

        private static StoryScript ReadScript(ServerDataJson.Fields entry, StoryCommandSet commands, StoryFlagRules rules)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            entry.Require(CommandsItem);
            var nodes = entry.Array(CommandsItem);
            var anyItem = AllItemNames(commands);
            var list = new List<StoryCommand>(nodes.Count);
            for (var i = 0; i < nodes.Count; i++)
            {
                list.Add(ReadCommand(entry, nodes[i], i, anyItem, commands, rules));
            }

            var script = new StoryScript(id, list);

            // 飛び先と比べ方のキーはスクリプト全体を読み終えてからでないと確かめられない。
            commands.Check(script, rules, null);
            return script;
        }

        private static StoryCommand ReadCommand(
            ServerDataJson.Fields script, JsonNode node, int index, List<string> anyItem, StoryCommandSet commands, StoryFlagRules rules)
        {
            // 種類によって書ける項目が違うので、まずどの種類の項目も通して type だけを読み、その種類の項目で読み直す。
            var head = script.Element(node, CommandsItem, index, anyItem);
            var typePath = head.ItemPath(TypeItem);
            var typeId = head.ToName(typePath, head.Require(TypeItem), commands.Ids);
            var type = commands.Find(typeId);

            var known = new List<string>(CommandItemNames);
            known.AddRange(type.ItemNames);
            var fields = script.Element(node, CommandsItem, index, known);
            var label = fields.ReadString(LabelItem, null);
            var data = SpecJsonReader.Build(fields, known, () => type.Read(fields, rules));
            return SpecJsonReader.Build(fields, known, () => new StoryCommand(typeId, data, label));
        }

        private static List<string> AllItemNames(StoryCommandSet commands)
        {
            var names = new List<string>(CommandItemNames);
            foreach (var id in commands.Ids)
            {
                foreach (var name in commands.Find(id).ItemNames)
                {
                    if (!names.Contains(name))
                    {
                        names.Add(name);
                    }
                }
            }

            return names;
        }
    }
}
