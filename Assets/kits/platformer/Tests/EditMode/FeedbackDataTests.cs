using System.Linq;
using GameKit.Core;
using NUnit.Framework;
using Platformer.Runtime;
using UnityEngine;

namespace Platformer.Tests
{
    // キットの feedback.json が読めて、Bootstrap が出す出来事のキーをすべて持つかを確かめる。キーが欠けると、その出来事だけ黙って何も出ないため。
    public sealed class FeedbackDataTests
    {
        // 既定は控えめにする。強い手触りはゲームが自分の JSON で足す。
        private const float _gentleMotor = 0.5f;
        private const float _gentleSeconds = 0.3f;

        [Test]
        public void TheKitFeedbackReadsWithoutProblemsAndCoversEveryKey()
        {
            var asset = Resources.Load<TextAsset>(ResourcePaths.FeedbackPath);
            Assert.That(asset, Is.Not.Null, "Resources/" + ResourcePaths.FeedbackPath + ".json");

            var spec = FeedbackJson.Parse(asset.text, asset.name);

            Assert.That(spec.Feedbacks.Select(f => f.Key), Is.EquivalentTo(FeedbackKeys.All));
            foreach (var entry in spec.Feedbacks)
            {
                Assert.That(entry.HasHitStop || entry.HasRumble, Is.True, entry.Key + " does something");
                Assert.That(entry.HasScreenEffect, Is.False, entry.Key + ": the bootstrap has no screen effects to play");
                if (entry.HasHitStop)
                {
                    Assert.That(HitStopSpec.Default.Find(entry.HitStop), Is.Not.Null, entry.Key + " names a built-in hit stop");
                }
            }
        }

        [Test]
        public void TheKitFeedbackIsGentle()
        {
            var asset = Resources.Load<TextAsset>(ResourcePaths.FeedbackPath);
            var spec = FeedbackJson.Parse(asset.text, asset.name);

            foreach (var entry in spec.Feedbacks)
            {
                Assert.That(entry.HitStop, Is.Not.EqualTo(HitStopSpec.HeavyId), entry.Key);
                if (entry.HasRumble)
                {
                    var rumble = entry.Rumble.Value;
                    Assert.That(rumble.Low, Is.LessThanOrEqualTo(_gentleMotor), entry.Key);
                    Assert.That(rumble.High, Is.LessThanOrEqualTo(_gentleMotor), entry.Key);
                    Assert.That(rumble.Seconds, Is.LessThanOrEqualTo(_gentleSeconds), entry.Key);
                }
            }
        }

        [Test]
        public void TheKeysAreUniqueIds()
        {
            Assert.That(FeedbackKeys.All, Is.Unique);
            Assert.That(FeedbackKeys.All, Has.All.Matches<string>(key => SpecGuard.ReferenceId(key) == key));
        }
    }
}
