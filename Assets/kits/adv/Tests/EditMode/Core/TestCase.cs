using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core.Tests
{
    // Unity の EditMode テストと dotnet/Adv.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    internal static class TestCase
    {
        public const string Characters = "{\"characters\": ["
            + "{\"id\": \"detective\", \"nameKey\": \"character.detective\", \"expressionIds\": [\"calm\", \"surprised\"]},"
            + "{\"id\": \"narrator\", \"nameKey\": \"character.narrator\"}"
            + "]}";

        public const string Places = "{\"places\": ["
            + "{\"id\": \"cellar\", \"nameKey\": \"place.cellar\", \"descriptionKey\": \"place.cellar.description\"}"
            + "]}";

        public const string Evidence = "{\"evidence\": ["
            + "{\"id\": \"knife\", \"nameKey\": \"evidence.knife\", \"descriptionKey\": \"evidence.knife.description\"},"
            + "{\"id\": \"letter\", \"nameKey\": \"evidence.letter\"}"
            + "]}";

        public const string Scripts = "{\"scripts\": ["
            + "{\"id\": \"opening\", \"commands\": ["
            + "  {\"type\": \"line\", \"speakerKey\": \"character.detective\", \"speakerId\": \"detective\", \"lineKey\": \"line.opening.1\", \"expressionId\": \"calm\"},"
            + "  {\"type\": \"give\", \"itemId\": \"knife\"},"
            + "  {\"type\": \"set\", \"changes\": [{\"flag\": \"metWitness\", \"operation\": \"set\", \"value\": 1}]},"
            + "  {\"type\": \"line\", \"lineKey\": \"line.opening.2\"}"
            + "]},"
            + "{\"id\": \"interlude\", \"commands\": [{\"type\": \"line\", \"lineKey\": \"line.interlude.1\"}]},"
            + "{\"id\": \"epilogue\", \"commands\": [{\"type\": \"line\", \"lineKey\": \"line.epilogue.1\"}]}"
            + "]}";

        public const string Chapters = "{\"chapters\": ["
            + "{\"id\": \"ch1\", \"nameKey\": \"chapter.1\", \"stages\": ["
            + "  {\"id\": \"opening\", \"type\": \"novel\", \"scriptId\": \"opening\", \"placeId\": \"cellar\"},"
            + "  {\"id\": \"interlude\", \"type\": \"novel\", \"scriptId\": \"interlude\"}"
            + "]},"
            + "{\"id\": \"ch2\", \"nameKey\": \"chapter.2\", \"stages\": ["
            + "  {\"id\": \"epilogue\", \"type\": \"novel\", \"scriptId\": \"epilogue\"}"
            + "]}"
            + "]}";

        // キットの Runtime が誤りに添える名前と同じ形にする。
        public static string SourceOf(string file) => CaseFiles.Folder + "/" + file + ".json";

        // 渡したファイルだけを差し替え、null を渡したファイルは見つからなかったことにする。キーは CaseFiles のファイル名。
        public static Dictionary<string, string> Files(string file = null, string text = null)
        {
            var files = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [CaseFiles.CharactersFile] = Characters,
                [CaseFiles.PlacesFile] = Places,
                [CaseFiles.EvidenceFile] = Evidence,
                [CaseFiles.ScriptsFile] = Scripts,
                [CaseFiles.ChaptersFile] = Chapters,
            };

            if (file != null)
            {
                files[file] = text;
            }

            return files;
        }

        public static CaseContent Read(Dictionary<string, string> files = null, StoryTypeSet<IStageType> stageTypes = null)
        {
            var texts = files ?? Files();
            return CaseContentJson.Read(file => new ContentSource(texts.TryGetValue(file, out var text) ? text : null, SourceOf(file)), stageTypes: stageTypes);
        }

        public static StoryScriptRunner Runner(CaseProgress progress)
        {
            return ((NovelStageRun)progress.Current).Runner;
        }
    }

    // ゲームが足した段階の種類が同じ口に差し込めることを確かめるための段階。ゲームが Complete を呼ぶまで終わらない。
    internal sealed class HeldStageType : IStageType
    {
        public const string HeldId = "held";

        public const string PlaceIdItem = "placeId";

        private static readonly string[] _itemNames = { PlaceIdItem };

        public string Id => HeldId;

        public IReadOnlyList<string> ItemNames => _itemNames;

        public object Read(ServerDataJson.Fields fields)
        {
            return SpecJsonReader.RequireText(fields, PlaceIdItem);
        }

        public void Check(StageCheck check)
        {
            var placeId = check.Data<string>();
            if (check.Catalog.FindPlace(placeId) == null)
            {
                throw check.Fail(PlaceIdItem, "searches the unknown place '" + placeId + "'");
            }
        }

        public IStageRun Begin(StageSpec stage, CaseProgress progress, int position)
        {
            return new HeldRun(stage, progress, position);
        }
    }

    internal sealed class HeldRun : IStageRun
    {
        private readonly CaseProgress _progress;

        public HeldRun(StageSpec stage, CaseProgress progress, int position)
        {
            Stage = stage;
            _progress = progress;
            Position = position;
        }

        public StageSpec Stage { get; }

        public int Position { get; set; }

        public bool Started { get; private set; }

        public bool Stopped { get; private set; }

        public void Start()
        {
            Started = true;
        }

        public void Halt()
        {
            Stopped = true;
        }

        public void Complete()
        {
            _progress.CompleteStage(this);
        }
    }
}
