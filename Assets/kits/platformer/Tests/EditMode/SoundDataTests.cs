using System.Linq;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using Platformer.Core;
using Platformer.Runtime;
using UnityEngine;

namespace Platformer.Tests
{
    // キットの sounds.json・feedback.json の sound・touch-controls.json が、Bootstrap の鳴らすキーとキットの操作に合うかを確かめる。
    // キーが欠けると、その出来事だけ黙って鳴らず、タッチのボタンが知らないアクションを指すと押しても何も起きないため。
    public sealed class SoundDataTests
    {
        // 続けて出る出来事 (振る・当てる・倒す・敵の弾) は、重ねすぎて濁らないよう間引きと上限を付ける。
        private static readonly string[] _repeating = { SoundKeys.Attack, SoundKeys.EnemyHit, SoundKeys.EnemyDown, SoundKeys.EnemyShot };

        // 控えめに付けるので、ずっと鳴らなくなるほどの間は空けない。
        private const float _gentleIntervalSeconds = 0.25f;

        [Test]
        public void TheKitSoundsReadWithoutProblemsAndCoverEveryKey()
        {
            var spec = Read(ResourcePaths.SoundsPath, SoundJson.Parse);

            Assert.That(spec.Sounds.Select(s => s.Key), Is.EquivalentTo(SoundKeys.All));
            foreach (var entry in spec.Sounds)
            {
                Assert.That(entry.Clips, Is.EqualTo(new[] { entry.Key }), entry.Key + " plays the catalog clip named after its key");
            }
        }

        [Test]
        public void TheRepeatingSoundsAreThinnedOutGently()
        {
            var spec = Read(ResourcePaths.SoundsPath, SoundJson.Parse);

            foreach (var key in _repeating)
            {
                var entry = spec.Find(key);
                Assert.That(entry.HasVoiceLimit, Is.True, key);
                Assert.That(entry.MaxVoices, Is.InRange(1, 4), key);
                Assert.That(entry.MinIntervalSeconds, Is.GreaterThan(0f).And.LessThanOrEqualTo(_gentleIntervalSeconds), key);
            }

            Assert.That(spec.MaxVoices, Is.LessThan(SoundSpec.DefaultMaxVoices));
        }

        [Test]
        public void EveryFeedbackRowPlaysTheSoundOfTheSameEvent()
        {
            var feedback = Read(ResourcePaths.FeedbackPath, FeedbackJson.Parse);
            var sounds = Read(ResourcePaths.SoundsPath, SoundJson.Parse);

            foreach (var entry in feedback.Feedbacks)
            {
                Assert.That(entry.HasSound, Is.True, entry.Key);
                Assert.That(entry.Sound, Is.EqualTo(SoundKeys.ByFeedback[entry.Key]), entry.Key);
                Assert.That(sounds.Find(entry.Sound), Is.Not.Null, entry.Key);
            }

            Assert.That(SoundKeys.ByFeedback.Keys, Is.EquivalentTo(FeedbackKeys.All));
        }

        [Test]
        public void TheKeysAreUniqueIds()
        {
            Assert.That(SoundKeys.All, Is.Unique);
            Assert.That(SoundKeys.All, Has.All.Matches<string>(key => SpecGuard.ReferenceId(key) == key));
            Assert.That(SoundKeys.ByFeedback.Values, Is.SubsetOf(SoundKeys.All));
        }

        [Test]
        public void TheTouchControlsDriveTheKitActions()
        {
            var spec = Read(ResourcePaths.TouchControlsPath, TouchControlsJson.Parse);

            using (var controls = Controls.Load(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text))
            {
                var map = controls.Actions.FindActionMap(InputActions.MapName);
                foreach (var stick in spec.Sticks)
                {
                    var action = map.FindAction(stick.Action);
                    Assert.That(action, Is.Not.Null, stick.Id);
                    Assert.That(TouchControlBinding.Resolve(action, stick.ControlPath, TouchControlBinding.StickLayout), Is.Not.Null, stick.Id + " finds a gamepad stick to move");
                }

                foreach (var button in spec.Buttons)
                {
                    var action = map.FindAction(button.Action);
                    Assert.That(action, Is.Not.Null, button.Id);
                    Assert.That(TouchControlBinding.Resolve(action, button.ControlPath, TouchControlBinding.ButtonLayout), Is.Not.Null, button.Id + " finds a gamepad button to press");
                }
            }

            Assert.That(spec.Sticks.Select(s => s.Action), Is.EqualTo(new[] { InputActions.Move }));
            Assert.That(
                spec.Buttons.Select(b => b.Action),
                Is.EquivalentTo(new[] { InputActions.Jump, InputActions.Attack, InputActions.Dash, InputActions.Pause }),
                "Restart shares the gamepad Start with Pause, so the pause button also restarts after the goal");
        }

        private static T Read<T>(string path, System.Func<string, string, T> parse)
        {
            var asset = Resources.Load<TextAsset>(path);
            Assert.That(asset, Is.Not.Null, "Resources/" + path + ".json");
            return parse(asset.text, asset.name);
        }
    }
}
