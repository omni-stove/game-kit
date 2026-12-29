using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class ChoiceAndBacklogViewTests
    {
        private GameObject _host;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("ChoiceAndBacklogViewTests");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
        }

        [Test]
        public void TextsOfLooksUpTheOptionKeysInOrder()
        {
            var options = new[] { new StoryOption("option.press"), new StoryOption("option.leave", "end") };

            var texts = ChoiceView.TextsOf(options, Table(("option.press", "Press him"), ("option.leave", "Leave")));

            Assert.That(texts, Is.EqualTo(new[] { "Press him", "Leave" }));
            Assert.That(ChoiceView.TextsOf(options, new TextLookup(null)), Is.EqualTo(new[] { "option.press", "option.leave" }), "without a table the keys are shown");
            Assert.That(ChoiceView.TextsOf(Array.Empty<StoryOption>(), new TextLookup(null)), Is.Empty);
        }

        [Test]
        public void TextsOfRefusesMissingArguments()
        {
            Assert.Throws<ArgumentNullException>(() => ChoiceView.TextsOf(null, new TextLookup(null)));
            Assert.Throws<ArgumentNullException>(() => ChoiceView.TextsOf(Array.Empty<StoryOption>(), null));
        }

        [Test]
        public void TheStandInChoiceViewCopiesTheOptions()
        {
            var view = _host.AddComponent<StandInChoiceView>();
            var options = new List<string> { "Yes", null };

            view.Show(options, 1);
            options[0] = "No";

            Assert.That(view.IsVisible, Is.True);
            Assert.That(view.Options, Is.EqualTo(new[] { "Yes", string.Empty }));
            Assert.That(view.Selected, Is.EqualTo(1));

            view.Hide();

            Assert.That(view.IsVisible, Is.False);
            Assert.Throws<ArgumentNullException>(() => view.Show(null, 0));
        }

        [Test]
        public void BacklogLinesLookUpTheSpeakerAndTheLine()
        {
            var entries = new[] { new BacklogEntry("line.2", "character.owner"), new BacklogEntry("line.1") };

            var lines = BacklogLine.Of(entries, Table(("line.1", "It was raining."), ("line.2", "Come in."), ("character.owner", "Owner")));

            Assert.That(lines, Has.Length.EqualTo(2));
            Assert.That(lines[0].Speaker, Is.EqualTo("Owner"));
            Assert.That(lines[0].Body, Is.EqualTo("Come in."));
            Assert.That(lines[1].Speaker, Is.Empty, "narration has no speaker");
            Assert.That(lines[1].Body, Is.EqualTo("It was raining."));
        }

        [Test]
        public void BacklogLinesRefuseMissingArguments()
        {
            Assert.Throws<ArgumentNullException>(() => BacklogLine.Of(null, new TextLookup(null)));
            Assert.Throws<ArgumentNullException>(() => BacklogLine.Of(Array.Empty<BacklogEntry>(), null));
            Assert.That(new BacklogLine(null, null).Speaker, Is.Empty);
            Assert.That(new BacklogLine(null, null).Body, Is.Empty);
        }

        [Test]
        public void TheStandInBacklogViewKeepsTheLinesAndThePointedOne()
        {
            var view = _host.AddComponent<StandInBacklogView>();

            view.Show(new[] { new BacklogLine("Owner", "Come in."), new BacklogLine(string.Empty, "It was raining.") }, 1);

            Assert.That(view.IsVisible, Is.True);
            Assert.That(view.Lines, Has.Count.EqualTo(2));
            Assert.That(view.Lines[0].Speaker, Is.EqualTo("Owner"));
            Assert.That(view.Selected, Is.EqualTo(1));

            view.Hide();

            Assert.That(view.IsVisible, Is.False);
            Assert.Throws<ArgumentNullException>(() => view.Show(null, 0));
        }

        [Test]
        public void RubyLeavesTheChoiceAndBacklogTextsAndIsKeptApart()
        {
            var table = Table(("option.enter", "｜書庫《しょこ》に入る"), ("line.1", "古い｜書庫《しょこ》だ。"), ("character.a", "｜月村《つきむら》先生"));
            var options = new[] { new StoryOption("option.enter") };
            var view = _host.AddComponent<StandInChoiceView>();

            view.ShowRuby(ChoiceView.RubyTextsOf(options, table), 0);
            var line = BacklogLine.Of(new[] { new BacklogEntry("line.1", "character.a") }, table)[0];

            Assert.That(ChoiceView.TextsOf(options, table), Is.EqualTo(new[] { "書庫に入る" }));
            Assert.That(view.Options, Is.EqualTo(new[] { "書庫に入る" }));
            Assert.That(view.RubyOptions[0].Spans[0].Reading, Is.EqualTo("しょこ"));
            Assert.That(line.Body, Is.EqualTo("古い書庫だ。"));
            Assert.That(line.RubyBody.Spans[0].Start, Is.EqualTo(2));
            Assert.That(line.Speaker, Is.EqualTo("月村先生"));
            Assert.That(line.RubySpeaker.Spans[0].Reading, Is.EqualTo("つきむら"));
        }

        private static TextLookup Table(params (string Key, string Text)[] entries)
        {
            var map = new Dictionary<string, string>();
            foreach (var (key, text) in entries)
            {
                map[key] = text;
            }

            var table = new StringTable(map);
            return new TextLookup(() => table);
        }
    }
}
