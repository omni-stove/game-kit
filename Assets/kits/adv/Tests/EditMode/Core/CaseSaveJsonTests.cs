using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Adv.Core.Tests
{
    public sealed class CaseSaveJsonTests
    {
        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly string[] _knife = { "knife" };
        private static readonly string[] _keys = { "version", "case", "read" };

        [Test]
        public void TheSaveWrapsTheStateAndTheReadLogAsStrings()
        {
            var state = new CaseState("ch1", "opening", 3, new Dictionary<string, int> { ["metWitness"] = 1 }, _knife);
            var readLog = new StoryReadLog();
            readLog.MarkRead("opening", 0);
            readLog.MarkRead("opening", 1);

            var json = CaseSaveJson.ToJson(state, readLog);

            var root = (Dictionary<string, object>)SaveJson.Parse(json);
            Assert.That(root.Keys, Is.EquivalentTo(_keys));
            Assert.That(root["version"], Is.EqualTo(1L));
            Assert.That(root["case"], Is.EqualTo(CaseStateJson.ToJson(state)));
            Assert.That(root["read"], Is.EqualTo(readLog.ToJson()));
            Assert.That(json, Does.Not.Contain("\n"), "one line like the other saves");
        }

        [Test]
        public void WritingAndReadingBackGivesTheSameStateAndReadLines()
        {
            var progress = new CaseProgress(TestCase.Read());
            progress.Start();
            TestCase.Runner(progress).Advance();
            var readLog = new StoryReadLog();
            readLog.MarkRead("opening", 0);
            readLog.MarkRead("opening", 3);

            var json = CaseSaveJson.ToJson(progress.Save(), readLog);
            var read = CaseSaveJson.FromJson(json);

            Assert.That(read.State.ChapterId, Is.EqualTo("ch1"));
            Assert.That(read.State.StageId, Is.EqualTo("opening"));
            Assert.That(read.State.Position, Is.EqualTo(3));
            Assert.That(read.State.Flags["metWitness"], Is.EqualTo(1));
            Assert.That(read.State.EvidenceIds, Is.EqualTo(_knife));
            Assert.That(read.ReadLog.IsRead("opening", 0), Is.True);
            Assert.That(read.ReadLog.IsRead("opening", 3), Is.True);
            Assert.That(read.ReadLog.IsRead("opening", 1), Is.False);
            Assert.That(CaseSaveJson.ToJson(read.State, read.ReadLog), Is.EqualTo(json));

            var resumed = new CaseProgress(TestCase.Read());
            resumed.Restore(read.State);
            Assert.That(resumed.Stage.Id, Is.EqualTo("opening"));
            Assert.That(resumed.Current.Position, Is.EqualTo(3));
        }

        [Test]
        public void ASaveOfTheCurrentVersionIsWrittenBackToTheSameText()
        {
            const string saved = @"{""version"":1,"
                + @"""case"":""{\""version\"":1,\""chapterId\"":\""ch1\"",\""stageId\"":\""opening\"",\""position\"":3,"
                + @"\""flags\"":{\""metWitness\"":1},\""evidence\"":[\""knife\""]}"","
                + @"""read"":""{\""version\"":1,\""scripts\"":[{\""id\"":\""opening\"",\""ranges\"":[{\""from\"":0,\""to\"":1}]}]}""}";

            var read = CaseSaveJson.FromJson(saved);

            Assert.That(read.State.Position, Is.EqualTo(3));
            Assert.That(read.ReadLog.IsRead("opening", 1), Is.True);
            Assert.That(CaseSaveJson.ToJson(read.State, read.ReadLog), Is.EqualTo(saved));
        }

        [Test]
        public void ANewerVersionIsRefusedWithTheVersionInTheMessage()
        {
            var good = CaseSaveJson.ToJson(new CaseState("ch1", "opening"), new StoryReadLog());

            var e = Assert.Throws<FormatException>(() => CaseSaveJson.FromJson(good.Replace("{\"version\":1,\"case\"", "{\"version\":2,\"case\"")));

            Assert.That(e.Message, Is.EqualTo("unsupported case save version: version 2 is newer than the current version 1"));
        }

        [Test]
        public void AFinishedCaseIsSavedToo()
        {
            var json = CaseSaveJson.ToJson(CaseState.Finished(), new StoryReadLog());

            var read = CaseSaveJson.FromJson(json);

            Assert.That(read.State.IsFinished, Is.True);
            Assert.That(read.ReadLog.Count, Is.Zero);
        }

        [Test]
        public void BrokenSavesAreRefusedAsFormatErrors()
        {
            var good = CaseSaveJson.ToJson(new CaseState("ch1", "opening"), new StoryReadLog());

            Assert.Throws<FormatException>(() => CaseSaveJson.FromJson("{ not json"));
            Assert.Throws<FormatException>(() => CaseSaveJson.FromJson("[]"));
            Assert.Throws<FormatException>(() => CaseSaveJson.FromJson(good.Replace("\"version\":1", "\"version\":2")));
            Assert.Throws<FormatException>(() => CaseSaveJson.FromJson(good.Replace("\"read\":", "\"seen\":")), "an unknown or missing key");
            Assert.Throws<FormatException>(() => CaseSaveJson.FromJson("{\"version\":1,\"case\":{},\"read\":\"{}\"}"), "the parts are strings");
            Assert.Throws<FormatException>(() => CaseSaveJson.FromJson("{\"version\":1,\"case\":\"{}\",\"read\":\"{}\"}"), "the parts are read too");
            Assert.Throws<ArgumentNullException>(() => CaseSaveJson.FromJson(null));
            Assert.Throws<ArgumentNullException>(() => CaseSaveJson.ToJson(null, new StoryReadLog()));
            Assert.Throws<ArgumentNullException>(() => CaseSaveJson.ToJson(new CaseState("ch1", "opening"), null));
        }

        [Test]
        public void ASaveThatDoesNotFitTheCaseIsRefusedWhenRestored()
        {
            var json = CaseSaveJson.ToJson(new CaseState("ch9", "opening"), new StoryReadLog());
            var read = CaseSaveJson.FromJson(json);

            Assert.Throws<ArgumentException>(() => new CaseProgress(TestCase.Read()).Restore(read.State));
        }
    }
}
