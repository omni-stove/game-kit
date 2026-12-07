using System;
using System.Collections.Generic;
using Adv.Core;
using Adv.Runtime;
using GameKit.Core;

namespace Adv.Tests
{
    // ノベルの表示を通すための小さな事件。台詞・証拠品の授受・選択肢・場所の違う 2 つの段階を持つ。
    internal static class TestNovel
    {
        public const string Characters = "{\"characters\": ["
            + "{\"id\": \"detective\", \"nameKey\": \"character.detective\", \"expressionIds\": [\"calm\", \"surprised\"]},"
            + "{\"id\": \"witness\", \"nameKey\": \"character.witness\", \"expressionIds\": [\"nervous\"]},"
            + "{\"id\": \"narrator\", \"nameKey\": \"character.narrator\"}"
            + "]}";

        public const string Places = "{\"places\": ["
            + "{\"id\": \"cellar\", \"nameKey\": \"place.cellar\"},"
            + "{\"id\": \"hall\", \"nameKey\": \"place.hall\"}"
            + "]}";

        public const string Evidence = "{\"evidence\": [{\"id\": \"knife\", \"nameKey\": \"evidence.knife\"}]}";

        public const string Scripts = "{\"scripts\": ["
            + "{\"id\": \"opening\", \"commands\": ["
            + "  {\"type\": \"line\", \"speakerKey\": \"character.detective\", \"speakerId\": \"detective\", \"lineKey\": \"line.1\", \"expressionId\": \"calm\"},"
            + "  {\"type\": \"give\", \"itemId\": \"knife\"},"
            + "  {\"type\": \"line\", \"speakerKey\": \"character.witness\", \"speakerId\": \"witness\", \"lineKey\": \"line.2\"},"
            + "  {\"type\": \"choice\", \"options\": [{\"lineKey\": \"option.press\", \"to\": \"press\"}, {\"lineKey\": \"option.leave\", \"to\": \"leave\"}]},"
            + "  {\"label\": \"press\", \"type\": \"line\", \"speakerKey\": \"character.detective\", \"speakerId\": \"detective\", \"lineKey\": \"line.press\", \"expressionId\": \"surprised\"},"
            + "  {\"type\": \"end\"},"
            + "  {\"label\": \"leave\", \"type\": \"line\", \"speakerKey\": \"character.narrator\", \"speakerId\": \"narrator\", \"lineKey\": \"line.leave\"}"
            + "]},"
            + "{\"id\": \"closing\", \"commands\": [{\"type\": \"line\", \"lineKey\": \"line.closing\"}]}"
            + "]}";

        public const string Chapters = "{\"chapters\": ["
            + "{\"id\": \"ch1\", \"nameKey\": \"chapter.1\", \"stages\": ["
            + "  {\"id\": \"opening\", \"type\": \"novel\", \"scriptId\": \"opening\", \"placeId\": \"cellar\"},"
            + "  {\"id\": \"closing\", \"type\": \"novel\", \"scriptId\": \"closing\", \"placeId\": \"hall\"}"
            + "]}"
            + "]}";

        public static CaseContent Read()
        {
            var files = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [CaseFiles.CharactersFile] = Characters,
                [CaseFiles.PlacesFile] = Places,
                [CaseFiles.EvidenceFile] = Evidence,
                [CaseFiles.ScriptsFile] = Scripts,
                [CaseFiles.ChaptersFile] = Chapters,
            };

            return CaseContentJson.Read(
                file => new ContentSource(files.TryGetValue(file, out var text) ? text : null, ResourcePaths.CaseSourceName(file)));
        }
    }
}
