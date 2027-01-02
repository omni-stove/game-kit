using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class QuestSaveTests
    {
        private const string _text = "{\"quests\": ["
            + "{\"id\": \"first-steps\", \"objectives\": [{\"id\": \"elder\", \"kind\": \"talk\", \"target\": \"elder\"}]},"
            + "{\"id\": \"wolves\", \"objectives\": [{\"id\": \"hunt\", \"kind\": \"defeat\", \"target\": \"wolf\", \"count\": 3},"
            + " {\"id\": \"pelts\", \"kind\": \"collect\", \"count\": 2}]},"
            + "{\"id\": \"escort\", \"objectives\": [{\"id\": \"reach\", \"kind\": \"reach\", \"target\": \"gate\"}]}"
            + "]}";

        [Test]
        public void AcceptedQuestsAndFlagsComeBackTheSameAfterSavingAndLoading()
        {
            var spec = QuestJson.Parse(_text, "quests.json");
            var journal = new QuestJournal(spec);
            var flags = new StoryFlags();
            journal.Accept("first-steps");
            journal.Report(QuestSpec.TalkKind, "elder");
            journal.Accept("wolves");
            journal.Report(QuestSpec.DefeatKind, "wolf", 2);
            journal.Accept("escort");
            journal.Fail("escort");
            flags.Set("metElder", 1);
            flags.Set("wolfBounty", -3);

            var saved = QuestSave.ToJson(journal, flags);
            var loaded = QuestSave.FromJson(saved, out var problem);

            Assert.That(problem, Is.Null);
            var restored = loaded.ToJournal(spec);
            var restoredFlags = loaded.ToFlags();
            Assert.That(restored.Progress, Is.EqualTo(journal.Progress));
            Assert.That(restored.StatusOf("first-steps"), Is.EqualTo(QuestStatus.Completed));
            Assert.That(restored.StatusOf("wolves"), Is.EqualTo(QuestStatus.Active));
            Assert.That(restored.StatusOf("escort"), Is.EqualTo(QuestStatus.Failed));
            Assert.That(restored.CountOf("wolves", "hunt"), Is.EqualTo(2));
            Assert.That(restored.CountOf("wolves", "pelts"), Is.Zero);
            Assert.That(restoredFlags.Get("metElder"), Is.EqualTo(1));
            Assert.That(restoredFlags.Get("wolfBounty"), Is.EqualTo(-3));
            Assert.That(QuestSave.ToJson(restored, restoredFlags), Is.EqualTo(saved));

            // 読み直した後も同じように数え続けられる。
            restored.Report(QuestSpec.DefeatKind, "wolf");
            restored.Report(QuestSpec.CollectKind, "pelt", 2);
            Assert.That(restored.StatusOf("wolves"), Is.EqualTo(QuestStatus.Completed));
        }

        [Test]
        public void TheSavedTextKeepsAStableOrder()
        {
            var quests = new[]
            {
                new QuestProgress("wolves", QuestStatus.Active, new Dictionary<string, int> { ["pelts"] = 1, ["hunt"] = 2 }),
            };
            var flags = new StoryFlags();
            flags.Set("b", 2);
            flags.Set("a", 1);

            Assert.That(
                QuestSave.ToJson(quests, flags),
                Is.EqualTo("{\"version\":1,\"quests\":[{\"questId\":\"wolves\",\"status\":\"active\",\"counts\":{\"hunt\":2,\"pelts\":1}}],\"flags\":{\"a\":1,\"b\":2}}"));
        }

        [Test]
        public void NothingAcceptedSavesAnEmptyDocument()
        {
            var json = QuestSave.ToJson(new QuestJournal(QuestSpec.Default), new StoryFlags());

            Assert.That(json, Is.EqualTo("{\"version\":1,\"quests\":[],\"flags\":{}}"));
            var loaded = QuestSave.FromJson(json, out var problem);
            Assert.That(problem, Is.Null);
            Assert.That(loaded.Quests, Is.Empty);
            Assert.That(loaded.Flags, Is.Empty);
        }

        [Test]
        public void ASaveOfTheCurrentVersionIsWrittenBackToTheSameText()
        {
            const string saved = "{\"version\":1,\"quests\":[{\"questId\":\"wolves\",\"status\":\"active\",\"counts\":{\"hunt\":2,\"pelts\":1}},"
                + "{\"questId\":\"escort\",\"status\":\"failed\",\"counts\":{\"reach\":0}}],\"flags\":{\"a\":1,\"b\":-2}}";

            var loaded = QuestSave.FromJson(saved, out var problem);

            Assert.That(problem, Is.Null);
            Assert.That(QuestSave.ToJson(loaded.Quests, loaded.ToFlags()), Is.EqualTo(saved));
        }

        [Test]
        public void ANewerVersionIsRefusedWithTheVersionInTheProblem()
        {
            var loaded = QuestSave.FromJson("{\"version\":2,\"quests\":[],\"flags\":{}}", out var problem);

            Assert.That(loaded, Is.Null);
            Assert.That(problem, Is.EqualTo("the saved quests have an unknown version: version 2 is newer than the current version 1"));
        }

        [TestCase("")]
        [TestCase("{")]
        [TestCase("[]")]
        [TestCase("{\"version\":2,\"quests\":[],\"flags\":{}}")]
        [TestCase("{\"version\":1,\"flags\":{}}")]
        [TestCase("{\"version\":1,\"quests\":[]}")]
        [TestCase("{\"version\":1,\"quests\":[1],\"flags\":{}}")]
        [TestCase("{\"version\":1,\"quests\":[{\"status\":\"active\",\"counts\":{}}],\"flags\":{}}")]
        [TestCase("{\"version\":1,\"quests\":[{\"questId\":\"a\",\"status\":\"lost\",\"counts\":{}}],\"flags\":{}}")]
        [TestCase("{\"version\":1,\"quests\":[{\"questId\":\"a\",\"status\":\"active\"}],\"flags\":{}}")]
        [TestCase("{\"version\":1,\"quests\":[{\"questId\":\"a\",\"status\":\"active\",\"counts\":{\"o\":-1}}],\"flags\":{}}")]
        [TestCase("{\"version\":1,\"quests\":[{\"questId\":\"a\",\"status\":\"active\",\"counts\":{\"o\":\"1\"}}],\"flags\":{}}")]
        [TestCase("{\"version\":1,\"quests\":[{\"questId\":\"a\",\"status\":\"active\",\"counts\":{}},{\"questId\":\"a\",\"status\":\"failed\",\"counts\":{}}],\"flags\":{}}")]
        [TestCase("{\"version\":1,\"quests\":[],\"flags\":{\"f\":3000000000}}")]
        [TestCase("{\"version\":1,\"quests\":[],\"flags\":{\"f\":1.5}}")]
        [TestCase("{\"version\":1,\"quests\":[],\"flags\":{\" \":1}}")]
        [TestCase("{\"version\":1,\"quests\":[],\"flags\":{\"f\":1,\" f\":2}}")]
        public void BrokenSavesAreRefusedWithAProblem(string text)
        {
            var loaded = QuestSave.FromJson(text, out var problem);

            Assert.That(loaded, Is.Null);
            Assert.That(problem, Is.Not.Null.And.Not.Empty);
        }
    }
}
