using System.Linq;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using Rts.Runtime;
using UnityEngine;

namespace Rts.Tests
{
    // キットの sounds.json・feedback.json・touch-controls.json が読めて、Bootstrap が鳴らすキーと入力のアクションに合うかを確かめる。
    // キーが欠けると、その出来事だけ黙って鳴らなくなるため。
    public sealed class PresentationDataTests
    {
        // 既定は控えめにする。強い手触りはゲームが自分の JSON で足す。
        private const float _gentleMotor = 0.3f;
        private const float _gentleSeconds = 0.3f;

        [Test]
        public void TheKitSoundsCoverEveryKeyAndClipIdsDefaultToTheKey()
        {
            var spec = SoundJson.Parse(Text(ResourcePaths.SoundsFile), ResourcePaths.SourceName(ResourcePaths.SoundsFile));

            Assert.That(spec.Sounds.Select(s => s.Key), Is.EquivalentTo(SoundKeys.All));
            foreach (var entry in spec.Sounds)
            {
                Assert.That(entry.Clips, Is.EqualTo(new[] { entry.Key }), entry.Key + " reads the catalog clip with the same id");
            }
        }

        [TestCase(SoundKeys.Shot)]
        [TestCase(SoundKeys.Select)]
        [TestCase(SoundKeys.UnitDestroyed)]
        public void TheManySoundsAreThinnedAndCapped(string key)
        {
            var spec = SoundJson.Parse(Text(ResourcePaths.SoundsFile), ResourcePaths.SourceName(ResourcePaths.SoundsFile));

            var entry = spec.Find(key);

            Assert.That(entry.HasVoiceLimit, Is.True, key);
            Assert.That(entry.MaxVoices, Is.LessThanOrEqualTo(4), key);
            Assert.That(entry.MinIntervalSeconds, Is.GreaterThan(0f), key);
        }

        [Test]
        public void TheKitFeedbackIsGentleAndPlaysTheSoundOfTheSameEvent()
        {
            var spec = FeedbackJson.Parse(Text(ResourcePaths.FeedbackFile), ResourcePaths.SourceName(ResourcePaths.FeedbackFile));
            var sounds = SoundJson.Parse(Text(ResourcePaths.SoundsFile), ResourcePaths.SourceName(ResourcePaths.SoundsFile));

            Assert.That(spec.Feedbacks.Select(f => f.Key), Is.EquivalentTo(FeedbackKeys.All));
            foreach (var entry in spec.Feedbacks)
            {
                Assert.That(entry.Sound, Is.EqualTo(entry.Key), entry.Key);
                Assert.That(sounds.Find(entry.Sound), Is.Not.Null, entry.Key);
                Assert.That(entry.HasHitStop, Is.False, entry.Key + ": the bootstrap does not slow the battlefield");
                Assert.That(entry.HasRumble, Is.True, entry.Key);
                var rumble = entry.Rumble.Value;
                Assert.That(rumble.Low, Is.LessThanOrEqualTo(_gentleMotor), entry.Key);
                Assert.That(rumble.High, Is.LessThanOrEqualTo(_gentleMotor), entry.Key);
                Assert.That(rumble.Seconds, Is.LessThanOrEqualTo(_gentleSeconds), entry.Key);
            }
        }

        [Test]
        public void TheFeedbackKeysAreSoundKeys()
        {
            Assert.That(FeedbackKeys.All, Is.SubsetOf(SoundKeys.All));
            Assert.That(SoundKeys.All, Is.Unique);
            Assert.That(SoundKeys.All, Has.All.Matches<string>(key => SpecGuard.ReferenceId(key) == key));
        }

        // タッチのボタンは割り当てのパッドのコントロールを画面上の機器で押すので、どのボタンのアクションにもパッドの割り当てが要る。
        [Test]
        public void EveryTouchControlDrivesAnActionWithAGamepadBinding()
        {
            var spec = TouchControlsJson.Parse(Text(ResourcePaths.TouchControlsFile), ResourcePaths.SourceName(ResourcePaths.TouchControlsFile));
            var controls = Controls.Load(Text(ResourcePaths.InputActionsFile));
            try
            {
                foreach (var stick in spec.Sticks)
                {
                    var action = controls.Actions.FindAction(Controls.MapName + "/" + stick.Action, false);
                    Assert.That(action, Is.Not.Null, stick.Id);
                    Assert.That(TouchControlBinding.FindPath(action, TouchControlBinding.StickLayout), Is.Not.Null, stick.Id);
                }

                foreach (var button in spec.Buttons)
                {
                    var action = controls.Actions.FindAction(Controls.MapName + "/" + button.Action, false);
                    Assert.That(action, Is.Not.Null, button.Id);
                    Assert.That(TouchControlBinding.FindPath(action, TouchControlBinding.ButtonLayout), Is.Not.Null, button.Id);
                }

                Assert.That(spec.Buttons.Select(b => b.Action), Does.Contain(Controls.PauseAction).And.Contain(Controls.CancelAction));
            }
            finally
            {
                controls.Dispose();
            }
        }

        private static string Text(string file)
        {
            var asset = ResourcePaths.KitData()[file];
            Assert.That(asset, Is.Not.Null, ResourcePaths.SourceName(file));
            return asset.text;
        }
    }
}
