using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class StoryCutsceneCommandsTests
    {
        private const string _source = "story-scripts.json";

        private static readonly string[] _expectedCutsceneItemNames = { "cutsceneId", "skipTo" };
        private static readonly string[] _expectedShotItemNames = { "cutsceneId", "shotId", "skipTo" };
        private static readonly string[] _expectedTypeIds = { "cutscene", "shot" };

        private static readonly CutsceneSpec _intro = new CutsceneSpec(
            "intro", new[] { new CameraShot("wide", "cam.a", 2f), new CameraShot("close", "cam.b", 1f) });

        [Test]
        public void TheTypesAreCutsceneAndShotWithTheirItems()
        {
            var types = StoryCutsceneCommands.Types(Find);

            Assert.That(types.Select(t => t.Id).ToArray(), Is.EqualTo(_expectedTypeIds));
            Assert.That(types[0].ItemNames, Is.EqualTo(_expectedCutsceneItemNames));
            Assert.That(types[1].ItemNames, Is.EqualTo(_expectedShotItemNames));
            Assert.That(StoryCutsceneCommands.CutsceneItemNames, Is.EqualTo(_expectedCutsceneItemNames));
            Assert.That(StoryCutsceneCommands.ShotItemNames, Is.EqualTo(_expectedShotItemNames));
        }

        [Test]
        public void TheBuiltinsDoNotHaveTheCutsceneCommands()
        {
            Assert.That(StoryCommandSet.Default.Has(StoryCutsceneCommands.CutsceneId), Is.False);
            Assert.That(StoryCommandSet.Default.Has(StoryCutsceneCommands.ShotId), Is.False);
            Assert.That(Commands().Has(StoryCutsceneCommands.CutsceneId), Is.True);
            Assert.That(Commands().Has(StoryCutsceneCommands.ShotId), Is.True);
        }

        [Test]
        public void BothCommandsAreReadAndSuspendTheRunner()
        {
            var commands = Commands();
            const string text = "{\"scripts\": [{\"id\": \"opening\", \"commands\": ["
                + "{\"type\": \"cutscene\", \"cutsceneId\": \" intro \", \"skipTo\": \"after\"},"
                + "{\"type\": \"shot\", \"cutsceneId\": \"intro\", \"shotId\": \"close\"},"
                + "{\"type\": \"line\", \"label\": \"after\", \"lineKey\": \"line.after\"}"
                + "]}]}";
            var script = StoryScriptJson.Parse(text, _source, commands).Find("opening");

            var cutscene = (StoryCutscene)script.Commands[0].Data;
            Assert.That(cutscene.CutsceneId, Is.EqualTo("intro"));
            Assert.That(cutscene.SkipTo, Is.EqualTo("after"));
            var shot = (StoryShot)script.Commands[1].Data;
            Assert.That(shot.CutsceneId, Is.EqualTo("intro"));
            Assert.That(shot.ShotId, Is.EqualTo("close"));
            Assert.That(shot.SkipTo, Is.EqualTo(string.Empty));

            var runner = new StoryScriptRunner(script, new StoryFlags(), commands);
            var suspended = new List<StoryCommand>();
            runner.Suspended += command => suspended.Add(command);

            runner.Start();
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Suspended));
            Assert.That(runner.Index, Is.Zero);

            runner.Resume();
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Suspended));
            Assert.That(runner.Index, Is.EqualTo(1));
            Assert.That(suspended.Select(c => c.Type).ToArray(), Is.EqualTo(_expectedTypeIds));

            runner.Resume();
            Assert.That(runner.Line.LineKey, Is.EqualTo("line.after"));
        }

        [Test]
        public void AnUnknownCutsceneIsRefused()
        {
            var e = Reject("{\"type\": \"cutscene\", \"cutsceneId\": \"outro\"}");
            Assert.That(e.Item, Is.EqualTo("scripts[0]"));
            Assert.That(e.Message, Does.Contain("outro"));

            Assert.That(Reject("{\"type\": \"shot\", \"cutsceneId\": \"outro\", \"shotId\": \"wide\"}").Message, Does.Contain("outro"));

            var script = new StoryScript("s", new[] { new StoryCommand(StoryCutsceneCommands.CutsceneId, new StoryCutscene("outro")) });
            Assert.Throws<ArgumentException>(() => new StoryScriptRunner(script, new StoryFlags(), Commands()));
        }

        [Test]
        public void AShotTheCutsceneDoesNotHaveIsRefused()
        {
            var e = Reject("{\"type\": \"shot\", \"cutsceneId\": \"intro\", \"shotId\": \"far\"}");

            Assert.That(e.Item, Is.EqualTo("scripts[0]"));
            Assert.That(e.Message, Does.Contain("far"));
        }

        [Test]
        public void AnUnknownSkipLabelIsRefused()
        {
            Assert.That(Reject("{\"type\": \"cutscene\", \"cutsceneId\": \"intro\", \"skipTo\": \"nowhere\"}").Message, Does.Contain("nowhere"));
            Assert.That(
                Reject("{\"type\": \"shot\", \"cutsceneId\": \"intro\", \"shotId\": \"wide\", \"skipTo\": \"nowhere\"}").Message,
                Does.Contain("nowhere"));
        }

        [Test]
        public void AMissingOrStrayItemNamesItsItem()
        {
            Assert.That(Reject("{\"type\": \"cutscene\"}").Item, Is.EqualTo("scripts[0].commands[0].cutsceneId"));
            Assert.That(Reject("{\"type\": \"shot\", \"cutsceneId\": \"intro\"}").Item, Is.EqualTo("scripts[0].commands[0].shotId"));
            Assert.That(
                Reject("{\"type\": \"cutscene\", \"cutsceneId\": \"intro\", \"shotId\": \"wide\"}").Item,
                Is.EqualTo("scripts[0].commands[0].shotId"));
        }

        [Test]
        public void TheDataRefusesBadValues()
        {
            Assert.Throws<ArgumentNullException>(() => StoryCutsceneCommands.Types(null));
            Assert.Throws<ArgumentException>(() => new StoryCutscene(" "));
            Assert.Throws<ArgumentException>(() => new StoryShot("intro", null));
            Assert.Throws<ArgumentException>(() => new StoryShot(null, "wide"));
            Assert.That(new StoryCutscene("intro", " ").SkipTo, Is.EqualTo(string.Empty));
        }

        private static CutsceneSpec Find(string id)
        {
            return id == _intro.Id ? _intro : null;
        }

        private static StoryCommandSet Commands()
        {
            var commands = StoryCommandSet.Default;
            foreach (var type in StoryCutsceneCommands.Types(Find))
            {
                commands = commands.With(type);
            }

            return commands;
        }

        private static TuningJsonException Reject(string command)
        {
            var text = "{\"scripts\": [{\"id\": \"s\", \"commands\": [" + command + "]}]}";
            return Assert.Throws<TuningJsonException>(() => StoryScriptJson.Parse(text, _source, Commands()));
        }
    }
}
