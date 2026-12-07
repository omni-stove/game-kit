using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core.Tests
{
    // 対決と結末の段階を 1 章に並べた事件。人物と証拠品は TestCase のものを使う。
    internal static class ConfrontationCase
    {
        public const string Scripts = "{\"scripts\": ["
            + "{\"id\": \"shake.alibi\", \"commands\": ["
            + "  {\"type\": \"line\", \"lineKey\": \"line.shake.alibi\"},"
            + "  {\"type\": \"set\", \"changes\": [{\"flag\": \"pressedAlibi\"}]}"
            + "]},"
            + "{\"id\": \"shake.time\", \"commands\": [{\"type\": \"line\", \"lineKey\": \"line.shake.time\"}]},"
            + "{\"id\": \"shake.cellar\", \"commands\": [{\"type\": \"line\", \"lineKey\": \"line.shake.cellar\"}]},"
            + "{\"id\": \"miss\", \"commands\": [{\"type\": \"line\", \"lineKey\": \"line.miss\"}]},"
            + "{\"id\": \"clear.testimony\", \"commands\": [{\"type\": \"line\", \"lineKey\": \"line.clear\"}]},"
            + "{\"id\": \"ending.perfect\", \"commands\": ["
            + "  {\"type\": \"line\", \"lineKey\": \"line.perfect.1\"},"
            + "  {\"type\": \"line\", \"lineKey\": \"line.perfect.2\"}"
            + "]},"
            + "{\"id\": \"ending.plain\", \"commands\": ["
            + "  {\"type\": \"line\", \"lineKey\": \"line.plain.1\"},"
            + "  {\"type\": \"line\", \"lineKey\": \"line.plain.2\"}"
            + "]}"
            + "]}";

        // 証言では揺さぶって現れる 3 つ目の文にナイフを突き付けると進み、推理では 2 つの空欄を埋める。
        public const string Trial = "{\"id\": \"trial\", \"type\": \"confrontation\", \"damageFlag\": \"trial.damage\", \"gaugeMax\": 3, \"penalty\": 1, \"parts\": ["
            + "  {\"id\": \"alibi\", \"missScriptId\": \"miss\", \"clearScriptId\": \"clear.testimony\", \"testimony\": {"
            + "    \"statements\": ["
            + "      {\"id\": \"home\", \"lineKey\": \"statement.home\", \"speakerKey\": \"character.narrator\", \"shakeScriptId\": \"shake.alibi\"},"
            + "      {\"id\": \"time\", \"lineKey\": \"statement.time\", \"shakeScriptId\": \"shake.time\"},"
            + "      {\"id\": \"cellar\", \"lineKey\": \"statement.cellar\", \"shakeScriptId\": \"shake.cellar\", \"conditions\": [{\"flag\": \"pressedAlibi\"}]}"
            + "    ],"
            + "    \"answer\": {\"statementId\": \"cellar\", \"evidenceId\": \"knife\"}"
            + "  }},"
            + "  {\"id\": \"culprit\", \"penalty\": 2, \"deduction\": {\"blanks\": ["
            + "    {\"id\": \"who\", \"promptKey\": \"deduce.who\", \"candidates\": [{\"characterId\": \"detective\"}, {\"characterId\": \"narrator\", \"correct\": true}]},"
            + "    {\"id\": \"how\", \"candidates\": [{\"evidenceId\": \"knife\", \"correct\": true}, {\"evidenceId\": \"letter\"}, {\"textKey\": \"deduce.poison\"}]}"
            + "  ]}}"
            + "]}";

        // ゲージを 1 つも減らさなければ良い結末、そうでなければふつうの結末
        public const string Ending = "{\"id\": \"verdict\", \"type\": \"ending\", \"resultFlag\": \"ch1.ending\", \"branches\": ["
            + "  {\"id\": \"perfect\", \"scriptId\": \"ending.perfect\", \"conditions\": [{\"flag\": \"trial.damage\", \"comparison\": \"equal\", \"value\": 0}]},"
            + "  {\"id\": \"plain\", \"scriptId\": \"ending.plain\"}"
            + "]}";

        public const string Chapters = "{\"chapters\": [{\"id\": \"ch1\", \"nameKey\": \"chapter.1\", \"stages\": [" + Trial + ", " + Ending + "]}]}";

        public static StoryTypeSet<IStageType> Types => ConfrontationStageTypes.AddTo();

        public static Dictionary<string, string> Files(string chapters = Chapters)
        {
            var files = TestCase.Files(CaseFiles.ScriptsFile, Scripts);
            files[CaseFiles.ChaptersFile] = chapters;
            return files;
        }

        public static CaseContent Read(string chapters = Chapters)
        {
            return TestCase.Read(Files(chapters), Types);
        }

        // ナイフを持たせて対決から始める。
        public static CaseProgress Started(CaseContent content = null)
        {
            var progress = new CaseProgress(content ?? Read());
            progress.Evidence.Add("knife");
            progress.Start();
            return progress;
        }

        public static ConfrontationStageRun Run(CaseProgress progress)
        {
            return (ConfrontationStageRun)progress.Current;
        }
    }
}
