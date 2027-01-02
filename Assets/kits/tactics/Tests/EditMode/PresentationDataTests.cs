using System.Collections.Generic;
using System.Linq;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using Tactics.Core;
using Tactics.Runtime;
using UnityEngine;

namespace Tactics.Tests
{
    public sealed class PresentationDataTests
    {
        // 消した Sounds の欄の名前。カタログへ移すクリップの Id がこのとおりであることを確かめる。
        private static readonly string[] _formerSlots = { "confirm", "cancel", "cursor", "move", "attack", "hit", "killed", "turnStarted", "won", "lost" };

        [Test]
        public void TheKeysAreTheFormerSoundSlots()
        {
            Assert.That(SoundKeys.All, Is.EqualTo(_formerSlots));
        }

        [Test]
        public void TheShippedSoundsHaveARowForEveryKey()
        {
            var problems = new List<string>();

            var spec = Bootstrap.LoadSounds(ResourcePaths.EmptyData(), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(spec.Sounds.Select(s => s.Key), Is.EquivalentTo(SoundKeys.All));
            foreach (var key in SoundKeys.All)
            {
                Assert.That(spec.Find(key).Clips, Is.EqualTo(new[] { key }), key + " plays the catalog clip of the same id");
            }
        }

        [Test]
        public void SoundsThatComeInQuickSuccessionAreThinnedAndCapped()
        {
            var spec = Bootstrap.LoadSounds(ResourcePaths.EmptyData(), new List<string>());

            foreach (var key in new[] { SoundKeys.Cursor, SoundKeys.Attack, SoundKeys.Hit })
            {
                var entry = spec.Find(key);
                Assert.That(entry.MinIntervalSeconds, Is.GreaterThan(0f), key);
                Assert.That(entry.HasVoiceLimit, Is.True, key);
            }
        }

        [Test]
        public void UnreadableSoundsFallBackToARowForEveryKey()
        {
            var broken = new TextAsset("{ not json") { name = "sounds" };
            try
            {
                var problems = new List<string>();

                var spec = Bootstrap.LoadSounds(ResourcePaths.EmptyData().Set(ResourcePaths.SoundsFile, broken), problems);

                Assert.That(spec, Is.SameAs(SoundKeys.Defaults));
                Assert.That(problems, Has.Count.EqualTo(1));
                Assert.That(problems[0], Does.StartWith(Log.Tag));
                Assert.That(SoundKeys.Defaults.Sounds.Select(s => s.Key), Is.EqualTo(SoundKeys.All));
            }
            finally
            {
                Object.DestroyImmediate(broken);
            }
        }

        [Test]
        public void TheShippedFeedbackCoversOnlyTheBigEventsAndPlaysTheirSounds()
        {
            var problems = new List<string>();
            var sounds = Bootstrap.LoadSounds(ResourcePaths.EmptyData(), problems);

            var feedback = Bootstrap.LoadFeedback(ResourcePaths.EmptyData(), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(feedback.Feedbacks.Select(f => f.Key), Is.EquivalentTo(new[] { SoundKeys.Killed, SoundKeys.Won, SoundKeys.Lost }));
            foreach (var entry in feedback.Feedbacks)
            {
                Assert.That(entry.Sound, Is.EqualTo(entry.Key), entry.Key);
                Assert.That(sounds.Find(entry.Sound), Is.Not.Null, entry.Key + " plays a sound that sounds.json has");
                Assert.That(entry.HasRumble, Is.True, entry.Key);
                Assert.That(entry.Rumble.Value.Seconds, Is.LessThanOrEqualTo(0.5f), entry.Key + " rumbles briefly");
                Assert.That(entry.HitStop, Is.Null.Or.EqualTo(HitStopSpec.LightId), entry.Key + " stops time lightly if at all");
            }
        }

        [Test]
        public void UnreadableFeedbackFallsBackToNoRows()
        {
            var broken = new TextAsset("{ not json") { name = "feedback" };
            try
            {
                var problems = new List<string>();

                var feedback = Bootstrap.LoadFeedback(ResourcePaths.EmptyData().Set(ResourcePaths.FeedbackFile, broken), problems);

                Assert.That(feedback, Is.SameAs(FeedbackSpec.Default));
                Assert.That(problems, Has.Count.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(broken);
            }
        }

        [Test]
        public void LoadingRefusesADataSetWithoutTheKitFiles()
        {
            var problems = new List<string>();

            Assert.Throws<System.ArgumentNullException>(() => Bootstrap.LoadSounds(null, problems));
            Assert.Throws<System.ArgumentException>(() => Bootstrap.LoadFeedback(new DataFileSet(new[] { "other" }), problems));
        }

        [Test]
        public void TheTouchControlsDriveTheKitsActions()
        {
            var json = Resources.Load<TextAsset>(ResourcePaths.TouchControlsPath);
            Assert.That(json, Is.Not.Null, "Resources/" + ResourcePaths.TouchControlsPath + ".json");

            var spec = TouchControlsJson.Parse(json.text, json.name);

            Assert.That(spec.Sticks.Select(s => s.Action), Is.EqualTo(new[] { Controls.CursorAction }));
            Assert.That(
                spec.Buttons.Select(b => b.Action),
                Is.EquivalentTo(new[] { Controls.ConfirmAction, Controls.CancelAction, Controls.EndTurnAction, Controls.PauseAction }));

            // 割り当てから探すと十字キーが先に見つかり、倒した強さを読まない。スティックに書いて左スティックを動かす。
            Assert.That(spec.Sticks[0].ControlPath, Is.EqualTo("<Gamepad>/leftStick"));

            var rules = RulesSpec.Default;
            using (var controls = Controls.Load(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text, rules))
            {
                foreach (var button in spec.Buttons)
                {
                    var action = controls.Actions.FindAction(Controls.MapName + "/" + button.Action, true);
                    Assert.That(TouchControlBinding.Resolve(action, button.ControlPath, TouchControlBinding.ButtonLayout), Is.Not.Null, button.Id + " presses a pad button the action is bound to");
                }
            }
        }
    }
}
