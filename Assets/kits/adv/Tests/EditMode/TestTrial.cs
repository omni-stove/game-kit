using System;
using System.Collections.Generic;
using Adv.Core;
using Adv.Runtime;

namespace Adv.Tests
{
    // 調査と対決の画面を通すための小さな事件。地下室の木箱で手紙、棚でナイフを見つけると調査を終え、
    // 証言の「時刻」の文にナイフを突き付け、推理で証人とナイフを選ぶと結末へ進む。
    internal static class TestTrial
    {
        public const string Characters = "{\"characters\": ["
            + "{\"id\": \"detective\", \"nameKey\": \"character.detective\", \"expressionIds\": [\"calm\"]},"
            + "{\"id\": \"witness\", \"nameKey\": \"character.witness\", \"expressionIds\": [\"nervous\"]}"
            + "]}";

        public const string Places = "{\"places\": ["
            + "{\"id\": \"cellar\", \"nameKey\": \"place.cellar\", \"descriptionKey\": \"place.cellar.description\"},"
            + "{\"id\": \"hall\", \"nameKey\": \"place.hall\"}"
            + "]}";

        public const string Evidence = "{\"evidence\": ["
            + "{\"id\": \"knife\", \"nameKey\": \"evidence.knife\", \"descriptionKey\": \"evidence.knife.description\"},"
            + "{\"id\": \"letter\", \"nameKey\": \"evidence.letter\", \"descriptionKey\": \"evidence.letter.description\"}"
            + "]}";

        public const string Scripts = "{\"scripts\": ["
            + "{\"id\": \"shelf\", \"commands\": [{\"type\": \"line\", \"lineKey\": \"line.shelf\"}, {\"type\": \"give\", \"itemId\": \"knife\"}]},"
            + "{\"id\": \"crate\", \"commands\": [{\"type\": \"line\", \"lineKey\": \"line.crate\"}, {\"type\": \"give\", \"itemId\": \"letter\"}]},"
            + "{\"id\": \"crate.again\", \"commands\": [{\"type\": \"line\", \"lineKey\": \"line.crate.again\"}]},"
            + "{\"id\": \"alibi\", \"commands\": [{\"type\": \"line\", \"speakerKey\": \"character.witness\", \"lineKey\": \"line.alibi\"}]},"
            + "{\"id\": \"shake.home\", \"commands\": ["
            + "  {\"type\": \"line\", \"lineKey\": \"line.shake.home\"},"
            + "  {\"type\": \"set\", \"changes\": [{\"flag\": \"pressedHome\"}]}"
            + "]},"
            + "{\"id\": \"shake.time\", \"commands\": [{\"type\": \"line\", \"lineKey\": \"line.shake.time\"}]},"
            + "{\"id\": \"shake.cellar\", \"commands\": [{\"type\": \"line\", \"lineKey\": \"line.shake.cellar\"}]},"
            + "{\"id\": \"miss\", \"commands\": [{\"type\": \"line\", \"lineKey\": \"line.miss\"}]},"
            + "{\"id\": \"clear\", \"commands\": [{\"type\": \"line\", \"lineKey\": \"line.clear\"}]},"
            + "{\"id\": \"ending.perfect\", \"commands\": [{\"type\": \"line\", \"lineKey\": \"line.perfect\"}]},"
            + "{\"id\": \"ending.plain\", \"commands\": [{\"type\": \"line\", \"lineKey\": \"line.plain\"}]},"
            + "{\"id\": \"after\", \"commands\": [{\"type\": \"line\", \"lineKey\": \"line.after\"}]}"
            + "]}";

        // 木箱は棚と重ならない右下に置き、間を指しても何も無いようにする。
        public const string Search = "{\"id\": \"search\", \"type\": \"investigation\", \"places\": ["
            + "  {\"placeId\": \"cellar\","
            + "   \"spots\": ["
            + "    {\"id\": \"shelf\", \"x\": 0, \"y\": 0, \"width\": 0.4, \"height\": 0.4, \"scriptId\": \"shelf\"},"
            + "    {\"id\": \"crate\", \"x\": 0.5, \"y\": 0.5, \"width\": 0.4, \"height\": 0.4, \"scriptId\": \"crate\", \"againScriptId\": \"crate.again\"}],"
            + "   \"people\": [{\"characterId\": \"witness\", \"topics\": [{\"id\": \"alibi\", \"nameKey\": \"topic.alibi\", \"scriptId\": \"alibi\"}]}]},"
            + "  {\"placeId\": \"hall\"}],"
            + " \"requiredEvidence\": [\"knife\", \"letter\"]}";

        // 「家にいた」を揺さぶると「地下室」の文が現れる。答えは「時刻」の文にナイフ。
        public const string Trial = "{\"id\": \"trial\", \"type\": \"confrontation\", \"damageFlag\": \"trial.damage\", \"gaugeMax\": 2, \"penalty\": 1, \"parts\": ["
            + "  {\"id\": \"alibi\", \"missScriptId\": \"miss\", \"clearScriptId\": \"clear\", \"testimony\": {"
            + "    \"statements\": ["
            + "      {\"id\": \"home\", \"lineKey\": \"statement.home\", \"speakerKey\": \"character.witness\", \"shakeScriptId\": \"shake.home\"},"
            + "      {\"id\": \"time\", \"lineKey\": \"statement.time\", \"shakeScriptId\": \"shake.time\"},"
            + "      {\"id\": \"cellar\", \"lineKey\": \"statement.cellar\", \"shakeScriptId\": \"shake.cellar\", \"conditions\": [{\"flag\": \"pressedHome\"}]}"
            + "    ],"
            + "    \"answer\": {\"statementId\": \"time\", \"evidenceId\": \"knife\"}"
            + "  }},"
            + "  {\"id\": \"culprit\", \"deduction\": {\"blanks\": ["
            + "    {\"id\": \"who\", \"promptKey\": \"deduce.who\", \"candidates\": [{\"characterId\": \"witness\", \"correct\": true}, {\"characterId\": \"detective\"}]},"
            + "    {\"id\": \"how\", \"candidates\": [{\"evidenceId\": \"knife\", \"correct\": true}, {\"textKey\": \"deduce.poison\"}]}"
            + "  ]}}"
            + "]}";

        public const string Verdict = "{\"id\": \"verdict\", \"type\": \"ending\", \"resultFlag\": \"ch1.ending\", \"branches\": ["
            + "  {\"id\": \"perfect\", \"scriptId\": \"ending.perfect\", \"conditions\": [{\"flag\": \"trial.damage\", \"comparison\": \"equal\", \"value\": 0}]},"
            + "  {\"id\": \"plain\", \"scriptId\": \"ending.plain\"}"
            + "]}";

        public const string Chapters = "{\"chapters\": [{\"id\": \"ch1\", \"nameKey\": \"chapter.1\", \"stages\": [" + Search + ", " + Trial + ", " + Verdict + "]}]}";

        // 手紙だけで終える調査の後にノベルの段階を置く。調べたスクリプトが終わった勢いで次の段階の台詞が出ることを確かめるため。
        public const string SearchThenNovel = "{\"chapters\": [{\"id\": \"ch1\", \"nameKey\": \"chapter.1\", \"stages\": ["
            + "{\"id\": \"search\", \"type\": \"investigation\", \"places\": [{\"placeId\": \"cellar\", \"spots\": ["
            + "  {\"id\": \"crate\", \"x\": 0, \"y\": 0, \"width\": 1, \"height\": 1, \"scriptId\": \"crate\"}]}],"
            + " \"requiredEvidence\": [\"letter\"]},"
            + "{\"id\": \"after\", \"type\": \"novel\", \"scriptId\": \"after\", \"placeId\": \"hall\"}"
            + "]}]}";

        public static CaseContent Read(string chapters = Chapters)
        {
            var files = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [CaseFiles.PathIn(CaseFiles.Folder, CaseFiles.CharactersFile)] = Characters,
                [CaseFiles.PathIn(CaseFiles.Folder, CaseFiles.PlacesFile)] = Places,
                [CaseFiles.PathIn(CaseFiles.Folder, CaseFiles.EvidenceFile)] = Evidence,
                [CaseFiles.PathIn(CaseFiles.Folder, CaseFiles.ScriptsFile)] = Scripts,
                [CaseFiles.PathIn(CaseFiles.Folder, CaseFiles.ChaptersFile)] = chapters,
            };

            return CaseContentJson.Read(path => files.TryGetValue(path, out var text) ? text : null, stageTypes: Bootstrap.StageTypes);
        }
    }
}
