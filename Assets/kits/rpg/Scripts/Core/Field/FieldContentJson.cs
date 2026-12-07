using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // フィールドとそのスクリプトの JSON を読み、内容と突き合わせる。誤りは既定値に戻さず、ファイルの名前と項目の場所を付けた
    // TuningJsonException で断る。見つからないファイルは書いていないものとし、地形もスクリプトも無しで読む。
    public static class FieldContentJson
    {
        public static FieldContent Read(
            Content content, Func<FieldFile, ContentSource> load, StoryCommandSet commands = null, StoryFlagRules flagRules = null)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (load == null)
            {
                throw new ArgumentNullException(nameof(load));
            }

            var commandSet = commands ?? FieldCommands.Set;
            var rules = flagRules ?? StoryFlagRules.Default;
            var names = new Dictionary<FieldFile, string>();
            T ReadOne<T>(FieldFile file, Func<string, string, T> parse, T fallback)
            {
                var source = load(file);
                names[file] = source.Name;
                return source.Found ? parse(source.Text, source.Name) : fallback;
            }

            var field = ReadOne(FieldFile.Field, FieldJson.Parse, FieldSpec.Empty);
            var scripts = ReadOne(FieldFile.Scripts, (text, name) => StoryScriptJson.Parse(text, name, commandSet, rules), StoryScriptSpec.Default);

            try
            {
                return new FieldContent(content, field, scripts, commandSet, rules);
            }
            catch (FieldReferenceException e)
            {
                throw Rejected(e, names[e.File]);
            }
        }

        // スクリプトが開く店と宿が menu.json にあるかを確かめる。無ければスクリプトのファイルの名前を付けた TuningJsonException で断る。
        public static void CheckFacilities(FieldContent field, MenuSpec menu, string scriptsSourceName)
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            try
            {
                field.CheckFacilities(menu);
            }
            catch (FieldReferenceException e)
            {
                throw Rejected(e, scriptsSourceName);
            }
        }

        private static TuningJsonException Rejected(FieldReferenceException e, string sourceName)
        {
            var kind = e.File == FieldFile.Scripts ? "story script JSON" : "rpg field JSON";
            var source = ServerDataJson.SourceOf(sourceName, kind);
            return new TuningJsonException(source, e.Item, kind + " '" + source + "' item '" + e.Item + "' is invalid: " + e.Problem, e);
        }
    }
}
