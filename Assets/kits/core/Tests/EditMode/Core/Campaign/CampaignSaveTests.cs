using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CampaignSaveTests
    {
        private const string _valid =
            "{'version':3,'missionId':'m01','checkpointId':'cp2','health':75,'items':['map','key']," +
            "'objectives':[{'id':'kills','state':'active','count':2},{'id':'exit','state':'locked','count':0}]}";

        // 前の版 (2) が書いたセーブ。core の項目は 2 から変わっていない。
        private const string _previousVersion =
            "{'version':2,'missionId':'m01','checkpointId':'cp2','health':75,'items':['map']," +
            "'objectives':[{'id':'kills','state':'completed','count':3},{'id':'exit','state':'active','count':0}]}";

        private static readonly string[] _killsAndExit = { "kills", "exit" };
        private static readonly string[] _killsOnly = { "kills" };
        private static readonly string[] _mapAndKey = { "map", "key" };
        private static readonly string[] _mapOnly = { "map" };
        private static readonly string[] _healthKey = { "health" };
        private static readonly string[] _emptyKey = { "" };
        private static readonly string[] _repeatedKey = { "extra", "extra" };
        private static readonly string[] _extraKey = { "extra" };
        private static readonly string[] _kept = { "kept" };
        private static readonly string[] _previousObjectives = { "kills:Completed:3", "exit:Active:0" };
        private static readonly string[] _coreKeys = { "version", "missionId", "checkpointId", "health", "objectives" };

        [Test]
        public void ConstructorKeepsValues()
        {
            var save = Sample();

            Assert.That(save.Version, Is.EqualTo(CampaignSave.CurrentVersion));
            Assert.That(save.MissionId, Is.EqualTo("m01"));
            Assert.That(save.CheckpointId, Is.EqualTo("cp2"));
            Assert.That(save.Health, Is.EqualTo(75));
            Assert.That(save.Part.Items, Is.EqualTo(_mapAndKey));
            Assert.That(save.Objectives.Select(o => o.Id), Is.EqualTo(_killsAndExit));
        }

        [Test]
        public void WritesVersionFirst()
        {
            Assert.That(Sample().ToJson(), Does.StartWith("{\"version\":3,"));
        }

        [Test]
        public void WritesThePartBetweenTheHealthAndTheObjectivesOnOneLine()
        {
            Assert.That(Sample().ToJson(), Is.EqualTo(Json(_valid)));
        }

        [Test]
        public void RoundTripsThroughJson()
        {
            var save = Sample();

            AssertSame(CampaignSave.FromJson(save.ToJson(), TestSavePart.Format), save);
        }

        [Test]
        public void RoundTripsAnEmptyPart()
        {
            var save = new CampaignSave<TestSavePart>("m", "", 1, Array.Empty<ObjectiveProgress>(), TestSavePart.Of());

            Assert.That(save.ToJson(), Does.Contain("\"items\":[]"));
            AssertSame(CampaignSave.FromJson(save.ToJson(), TestSavePart.Format), save);
        }

        [Test]
        public void RoundTripsAwkwardStrings()
        {
            var save = new CampaignSave<TestSavePart>(
                "m \"quoted\" \\ back/slash",
                "改行\nタブ\t制御\u0001\u001f絵文字😀",
                int.MaxValue,
                new[] { new ObjectiveProgress("目標 \"1\"", ObjectiveState.Failed, 0) },
                TestSavePart.Of("持ち物 \"1\""));

            AssertSame(CampaignSave.FromJson(save.ToJson(), TestSavePart.Format), save);
        }

        [Test]
        public void ReadsHandWrittenJsonWithWhitespaceAndEscapes()
        {
            var json = "\n{ \"version\" : 2 ,\r\n \"missionId\" : \"m\\u0030\\/1\", \"checkpointId\": \"\",\t" +
                "\"health\": 100, \"items\": [ ], \"objectives\": [ ] }\n";

            var save = CampaignSave.FromJson(json, TestSavePart.Format);

            Assert.That(save.MissionId, Is.EqualTo("m0/1"));
            Assert.That(save.CheckpointId, Is.Empty);
            Assert.That(save.Part.Items, Is.Empty);
            Assert.That(save.Objectives, Is.Empty);
        }

        [Test]
        public void ReadsASaveWrittenByThePreviousVersion()
        {
            var save = CampaignSave.FromJson(Json(_previousVersion), TestSavePart.Format);

            Assert.That(save.Version, Is.EqualTo(CampaignSave.CurrentVersion), "a save read from the previous version is written back as the current one");
            Assert.That(save.MissionId, Is.EqualTo("m01"));
            Assert.That(save.CheckpointId, Is.EqualTo("cp2"));
            Assert.That(save.Health, Is.EqualTo(75));
            Assert.That(save.Part.Items, Is.EqualTo(_mapOnly));
            Assert.That(save.Part.ReadVersion, Is.EqualTo(2), "the part is told which version wrote the save");
            Assert.That(save.Objectives.Select(o => o.Id + ":" + o.State + ":" + o.Count), Is.EqualTo(_previousObjectives));
            Assert.That(save.ToJson(), Does.StartWith("{\"version\":3,"));
        }

        [TestCase(CampaignSave.OldestReadableVersion)]
        [TestCase(CampaignSave.CurrentVersion)]
        public void PassesTheVersionOfTheSaveToThePart(int version)
        {
            var json = Json(_valid.Replace("'version':3", "'version':" + version, StringComparison.Ordinal));

            Assert.That(CampaignSave.FromJson(json, TestSavePart.Format).Part.ReadVersion, Is.EqualTo(version));
        }

        [Test]
        public void NullCheckpointMeansNone()
        {
            var save = new CampaignSave<TestSavePart>("m", null, 1, Array.Empty<ObjectiveProgress>(), TestSavePart.Of());

            Assert.That(save.CheckpointId, Is.Empty);
            Assert.That(CampaignSave.FromJson(save.ToJson(), TestSavePart.Format).CheckpointId, Is.Empty);
        }

        [Test]
        public void MissionSurvivesSaveAndLoad()
        {
            var objectives = new[]
            {
                new Objective("kills", "", 3),
                new Objective("exit", "", prerequisites: _killsOnly),
                new Objective("bonus", "", optional: true),
            };
            var mission = new Mission(objectives);
            mission.Progress("kills", 3);
            mission.Fail("bonus");
            var json = new CampaignSave<TestSavePart>("m01", "cp1", 50, mission.Snapshot(), TestSavePart.Of("map")).ToJson();

            var loaded = new Mission(objectives);
            loaded.Restore(CampaignSave.FromJson(json, TestSavePart.Format).Objectives);

            Assert.That(loaded.GetState("kills"), Is.EqualTo(ObjectiveState.Completed));
            Assert.That(loaded.GetCount("kills"), Is.EqualTo(3));
            Assert.That(loaded.GetState("exit"), Is.EqualTo(ObjectiveState.Active));
            Assert.That(loaded.GetState("bonus"), Is.EqualTo(ObjectiveState.Failed));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(4)]
        [TestCase(-1)]
        public void RejectsOtherVersions(int version)
        {
            var json = Json(_valid.Replace("'version':3", "'version':" + version, StringComparison.Ordinal));

            var e = Assert.Throws<FormatException>(() => CampaignSave.FromJson(json, TestSavePart.Format));
            Assert.That(e.Message, Does.Contain("version"));
        }

        [Test]
        public void ChecksVersionBeforeOtherFields()
        {
            var e = Assert.Throws<FormatException>(() => CampaignSave.FromJson(Json("{'version':99,'slots':[]}"), TestSavePart.Format));
            Assert.That(e.Message, Does.Contain("version"));
        }

        [Test]
        public void DoesNotAcceptKeysOfNoPart()
        {
            var json = Json(_valid.Replace("'health':75,", "'health':75,'weapons':[],", StringComparison.Ordinal));

            var e = Assert.Throws<FormatException>(() => CampaignSave.FromJson(json, TestSavePart.Format));
            Assert.That(e.Message, Does.Contain("'weapons'"));
        }

        // JSON として壊れている
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("{")]
        [TestCase("{'version':3")]
        [TestCase("{'version':3,}")]
        [TestCase("{version:3}")]
        [TestCase("{'version' 3}")]
        [TestCase("{'version':03}")]
        [TestCase("{'version':3.0}")]
        [TestCase("{'version':3e0}")]
        [TestCase("{'version':-}")]
        [TestCase("{'version':tru}")]
        [TestCase("{'version':3}{}")]
        [TestCase("{'version':3} x")]
        [TestCase("{'version':3,'missionId':'a\\x'}")]
        [TestCase("{'version':3,'missionId':'a\\u12'}")]
        [TestCase("{'version':3,'missionId':'a\\u12zz'}")]
        [TestCase("{'version':3,'missionId':'unterminated}")]
        [TestCase("{'version':3,'missionId':'raw\nnewline'}")]
        [TestCase("{'version':3,'version':3}")]
        [TestCase("{'version':99999999999999999999}")]
        // 形が違う
        [TestCase("[]")]
        [TestCase("null")]
        [TestCase("1")]
        [TestCase("{}")]
        [TestCase("{'version':'3'}")]
        [TestCase("{'version':4294967299}")]
        public void RejectsBrokenData(string text)
        {
            var json = Json(text);

            Assert.Throws<FormatException>(() => CampaignSave.FromJson(json, TestSavePart.Format));
        }

        // 項目が欠けている・余分・型違い・範囲外
        [TestCase("'missionId':'m01',", "")]
        [TestCase("'missionId':'m01'", "'missionId':''")]
        [TestCase("'missionId':'m01'", "'missionId':null")]
        [TestCase("'checkpointId':'cp2',", "")]
        [TestCase("'checkpointId':'cp2'", "'checkpointId':2")]
        [TestCase("'health':75,", "")]
        [TestCase("'health':75", "'health':'75'")]
        [TestCase("'health':75", "'health':0")]
        [TestCase("'health':75", "'health':true")]
        [TestCase("'health':75", "'health':2147483648")]
        [TestCase("'health':75,", "'health':75,'extra':1,")]
        [TestCase("'items':['map','key'],", "")]
        [TestCase("'items':['map','key']", "'items':{}")]
        [TestCase("['map','key']", "['map',2]")]
        [TestCase("['map','key']", "['map','']")]
        [TestCase(",'objectives':[{'id':'kills','state':'active','count':2},{'id':'exit','state':'locked','count':0}]", "")]
        [TestCase("'objectives':[", "'objectives':{},'x':[")]
        [TestCase("[{'id':'kills'", "[1,{'id':'kills'")]
        [TestCase("'state':'active'", "'state':'done'")]
        [TestCase("'state':'active'", "'state':'Active'")]
        [TestCase("'state':'active'", "'state':1")]
        [TestCase("'count':2", "'count':-2")]
        [TestCase("'count':2", "'count':2,'note':''")]
        [TestCase("'id':'exit'", "'id':'kills'")]
        [TestCase("'id':'exit'", "'id':''")]
        [TestCase("{'id':'exit','state':'locked','count':0}", "{'id':'exit','state':'locked'}")]
        public void RejectsInvalidFields(string from, string to)
        {
            Assert.That(_valid.Contains(from, StringComparison.Ordinal), Is.True);
            var json = Json(_valid.Replace(from, to, StringComparison.Ordinal));

            Assert.Throws<FormatException>(() => CampaignSave.FromJson(json, TestSavePart.Format));
        }

        [Test]
        public void APartThatCannotBeBuiltIsBrokenData()
        {
            var e = Assert.Throws<FormatException>(() => CampaignSave.FromJson(Json(_valid.Replace("'key'", "''", StringComparison.Ordinal)), TestSavePart.Format));

            Assert.That(e.Message, Does.StartWith("invalid save data: "));
            Assert.That(e.InnerException, Is.InstanceOf<ArgumentException>());
        }

        [Test]
        public void RejectsDeepNesting()
        {
            var json = "{\"version\":3,\"x\":" + new string('[', 10000) + new string(']', 10000) + "}";

            Assert.Throws<FormatException>(() => CampaignSave.FromJson(json, TestSavePart.Format));
        }

        [Test]
        public void RejectsNullInput()
        {
            Assert.Throws<ArgumentNullException>(() => CampaignSave.FromJson(null, TestSavePart.Format));
            Assert.Throws<ArgumentNullException>(() => CampaignSave.FromJson<TestSavePart>(Json(_valid), null));
        }

        [Test]
        public void RejectsAFormatWhoseKeysAreNotItsOwn()
        {
            Assert.Throws<ArgumentException>(() => CampaignSave.FromJson(Json(_valid), new TestSavePartFormat(_healthKey)));
            Assert.Throws<ArgumentException>(() => CampaignSave.FromJson(Json(_valid), new TestSavePartFormat(_emptyKey)));
            Assert.Throws<ArgumentException>(() => CampaignSave.FromJson(Json(_valid), new TestSavePartFormat(_repeatedKey)));
            Assert.Throws<ArgumentException>(() => CampaignSave.FromJson(Json(_valid), new TestSavePartFormat(null)));
            Assert.Throws<ArgumentException>(() => CampaignSave.FromJson("not even json", new TestSavePartFormat(_healthKey)), "the format is checked before the data");
        }

        [Test]
        public void AFormatThatReturnsNoPartIsAnError()
        {
            var format = new TestSavePartFormat(TestSavePart.Format.Keys, (_, _) => null);

            Assert.Throws<InvalidOperationException>(() => CampaignSave.FromJson(Json(_valid), format));
        }

        [Test]
        public void ThePartReadsOnlyTheKeysItListed()
        {
            var seen = new List<string>();
            var format = new TestSavePartFormat(_extraKey, (root, _) =>
            {
                seen.Add(CampaignSaveFields.ReadString(root, "extra"));
                return TestSavePart.Of();
            });
            var json = Json("{'version':3,'missionId':'m','checkpointId':'','health':1,'extra':'kept','objectives':[]}");

            CampaignSave.FromJson(json, format);

            Assert.That(seen, Is.EqualTo(_kept));
            Assert.Throws<FormatException>(() => CampaignSave.FromJson(json.Replace("\"extra\"", "\"items\"", StringComparison.Ordinal), format));
        }

        [Test]
        public void APartMayNotWriteTheKeysOfTheSave()
        {
            Assert.Throws<InvalidOperationException>(() => WithWriter(writer => writer.Int("health", 1)).ToJson());
            Assert.Throws<InvalidOperationException>(() => WithWriter(writer => writer.BeginArray("objectives")).ToJson());
        }

        [Test]
        public void APartMustCloseWhatItOpensAndWriteKeysOnlyInObjects()
        {
            Assert.Throws<InvalidOperationException>(() => WithWriter(writer => writer.BeginArray("items")).ToJson());
            Assert.Throws<InvalidOperationException>(() => WithWriter(writer => writer.StringElement("loose")).ToJson());
            Assert.Throws<InvalidOperationException>(() => WithWriter(writer => writer.EndArray()).ToJson());
            Assert.Throws<InvalidOperationException>(() => WithWriter(writer => writer.EndObject()).ToJson());
            Assert.Throws<InvalidOperationException>(() => WithWriter(writer =>
            {
                writer.BeginArray("items");
                writer.String("inside", "array");
            }).ToJson());
            Assert.Throws<InvalidOperationException>(() => WithWriter(writer =>
            {
                writer.BeginArray("items");
                writer.BeginObject();
                writer.EndArray();
            }).ToJson());
            Assert.Throws<InvalidOperationException>(() => WithWriter(writer =>
            {
                writer.BeginArray("items");
                writer.BeginObject();
                writer.Int("n", 1);
                writer.Int("n", 2);
            }).ToJson());
        }

        [Test]
        public void APartWritesNestedObjectsWithoutSpaces()
        {
            var json = WithWriter(writer =>
            {
                writer.String("name", "a");
                writer.BeginArray("list");
                writer.BeginObject();
                writer.Int("n", -1);
                writer.BeginArray("tags");
                writer.StringElement("x");
                writer.StringElement("y");
                writer.EndArray();
                writer.EndObject();
                writer.BeginObject();
                writer.EndObject();
                writer.EndArray();
            }).ToJson();

            Assert.That(json, Is.EqualTo("{\"version\":3,\"missionId\":\"m\",\"checkpointId\":\"\",\"health\":1,\"name\":\"a\",\"list\":[{\"n\":-1,\"tags\":[\"x\",\"y\"]},{}],\"objectives\":[]}"));
        }

        [Test]
        public void APartMayNotWriteNullOrUnnamedValues()
        {
            Assert.Throws<ArgumentNullException>(() => WithWriter(writer => writer.String("name", null)).ToJson());
            Assert.Throws<ArgumentException>(() => WithWriter(writer => writer.Int("", 1)).ToJson());
            Assert.Throws<ArgumentNullException>(() => WithWriter(writer =>
            {
                writer.BeginArray("list");
                writer.StringElement(null);
            }).ToJson());
        }

        [Test]
        public void ConstructorRejectsInvalidValues()
        {
            var none = Array.Empty<ObjectiveProgress>();
            var part = TestSavePart.Of();

            Assert.Throws<ArgumentNullException>(() => new CampaignSave<TestSavePart>(null, "", 1, none, part));
            Assert.Throws<ArgumentException>(() => new CampaignSave<TestSavePart>("", "", 1, none, part));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CampaignSave<TestSavePart>("m", "", 0, none, part));
            Assert.Throws<ArgumentNullException>(() => new CampaignSave<TestSavePart>("m", "", 1, null, part));
            Assert.Throws<ArgumentException>(() => new CampaignSave<TestSavePart>("m", "", 1, new ObjectiveProgress[] { null }, part));
            var twice = Assert.Throws<ArgumentException>(() => new CampaignSave<TestSavePart>("m", "", 1, new[]
            {
                new ObjectiveProgress("a", ObjectiveState.Active, 0),
                new ObjectiveProgress("a", ObjectiveState.Active, 0),
            }, part));
            Assert.That(twice.ParamName, Is.EqualTo("objectives"));
            Assert.That(twice.Message, Does.StartWith("objectives contains the id 'a' twice"));
            Assert.Throws<ArgumentNullException>(() => new CampaignSave<TestSavePart>("m", "", 1, none, null));
        }

        [Test]
        public void TheCoreKeysAreTheOnesASaveAlwaysHas()
        {
            Assert.That(CampaignSave.CoreKeys, Is.EqualTo(_coreKeys));
            Assert.That(CampaignSave.OldestReadableVersion, Is.LessThan(CampaignSave.CurrentVersion));
        }

        private static CampaignSave<TestSavePart> Sample()
        {
            return new CampaignSave<TestSavePart>(
                "m01",
                "cp2",
                75,
                new[]
                {
                    new ObjectiveProgress("kills", ObjectiveState.Active, 2),
                    new ObjectiveProgress("exit", ObjectiveState.Locked, 0),
                },
                TestSavePart.Of("map", "key"));
        }

        private static CampaignSave<TestSavePart> WithWriter(Action<CampaignSaveWriter> write)
        {
            return new CampaignSave<TestSavePart>("m", "", 1, Array.Empty<ObjectiveProgress>(), new TestSavePart(Array.Empty<string>(), write: write));
        }

        // 読みやすさのため ' で書いた JSON を " に直す。
        private static string Json(string text)
        {
            return text.Replace('\'', '"');
        }

        private static void AssertSame(CampaignSave<TestSavePart> actual, CampaignSave<TestSavePart> expected)
        {
            Assert.That(actual.Version, Is.EqualTo(expected.Version));
            Assert.That(actual.MissionId, Is.EqualTo(expected.MissionId));
            Assert.That(actual.CheckpointId, Is.EqualTo(expected.CheckpointId));
            Assert.That(actual.Health, Is.EqualTo(expected.Health));
            Assert.That(actual.Part.Items, Is.EqualTo(expected.Part.Items));
            Assert.That(
                actual.Objectives.Select(o => o.Id + ":" + o.State + ":" + o.Count),
                Is.EqualTo(expected.Objectives.Select(o => o.Id + ":" + o.State + ":" + o.Count)));
        }
    }
}
