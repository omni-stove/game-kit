using System;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Effekseer.Tests
{
    public sealed class EffekseerShowcaseTests
    {
        [Test]
        public void TheSlotsAreCenteredOnTheShowcase()
        {
            Assert.That(EffekseerShowcase.SlotOffset(0, 1, 4, 3f), Is.EqualTo(Vector3.zero));
            Assert.That(EffekseerShowcase.SlotOffset(0, 2, 4, 3f), Is.EqualTo(new Vector3(-1.5f, 0f, 0f)));
            Assert.That(EffekseerShowcase.SlotOffset(1, 2, 4, 3f), Is.EqualTo(new Vector3(1.5f, 0f, 0f)));
        }

        [Test]
        public void TheSlotsWrapIntoRowsGoingBack()
        {
            // 5 つを 2 列に並べると 3 行になり、真ん中の行が台の位置に来る。
            Assert.That(EffekseerShowcase.SlotOffset(0, 5, 2, 2f), Is.EqualTo(new Vector3(-1f, 0f, -2f)));
            Assert.That(EffekseerShowcase.SlotOffset(3, 5, 2, 2f), Is.EqualTo(new Vector3(1f, 0f, 0f)));
            Assert.That(EffekseerShowcase.SlotOffset(4, 5, 2, 2f), Is.EqualTo(new Vector3(-1f, 0f, 2f)));
        }

        [Test]
        public void ColumnsBelowOneAreTreatedAsOne()
        {
            Assert.That(EffekseerShowcase.SlotOffset(1, 2, 0, 1f), Is.EqualTo(new Vector3(0f, 0f, 0.5f)));
        }

        [Test]
        public void SlotsOutsideTheCountAreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => EffekseerShowcase.SlotOffset(0, 0, 4, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => EffekseerShowcase.SlotOffset(-1, 3, 4, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => EffekseerShowcase.SlotOffset(3, 3, 4, 1f));
        }

        [Test]
        public void ThePlayLogStartsWithTheEffekseerTag()
        {
            var line = EffekseerShowcase.FormatPlayLog("Laser01", 1, 3, new Vector3(1f, 0f, -2f));

            Assert.That(line, Is.EqualTo("[Effekseer] played 'Laser01' (2/3) at (1.0, 0.0, -2.0)"));
        }

        [Test]
        public void ANewShowcaseHoldsTheDefaults()
        {
            var showcase = new GameObject("Showcase").AddComponent<EffekseerShowcase>();
            try
            {
                Assert.That(showcase.Effects, Is.Empty);
                Assert.That(showcase.Columns, Is.EqualTo(4));
                Assert.That(showcase.Spacing, Is.EqualTo(4f));
                Assert.That(showcase.ReplayDelay, Is.EqualTo(1f));

                showcase.Columns = 0;
                showcase.Spacing = -1f;
                showcase.ReplayDelay = -1f;
                showcase.Effects = null;

                Assert.That(showcase.Columns, Is.EqualTo(1));
                Assert.That(showcase.Spacing, Is.EqualTo(0f));
                Assert.That(showcase.ReplayDelay, Is.EqualTo(0f));
                Assert.That(showcase.Effects, Is.Empty);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(showcase.gameObject);
            }
        }

        [Test]
        public void ShorterEffectsWhilePlayingStopTheDroppedSlotsAndKeepReplaying()
        {
            var prefabs = new[] { new GameObject("A"), new GameObject("B"), new GameObject("C") };
            var showcase = new GameObject("Showcase").AddComponent<EffekseerShowcase>();
            try
            {
                showcase.Effects = Array.ConvertAll(prefabs, prefab => new EffectReference(prefab));
                showcase.PlayAll();
                Assert.That(showcase.transform.childCount, Is.EqualTo(3));

                showcase.Effects = new[] { new EffectReference(prefabs[0]) };

                Assert.That(showcase.transform.childCount, Is.EqualTo(1), "the dropped slots are stopped");
                foreach (var playback in showcase.GetComponentsInChildren<PrefabEffectPlayback>())
                {
                    playback.Stop(true);
                }

                Assert.DoesNotThrow(() => showcase.Tick(showcase.ReplayDelay));
                Assert.That(showcase.transform.childCount, Is.EqualTo(1), "only the slot that is left is played again");

                showcase.Effects = Array.ConvertAll(prefabs, prefab => new EffectReference(prefab));

                Assert.DoesNotThrow(() => showcase.Tick(showcase.ReplayDelay));
                Assert.That(showcase.transform.childCount, Is.EqualTo(1), "the added slots wait for PlayAll");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(showcase.gameObject);
                foreach (var prefab in prefabs)
                {
                    UnityEngine.Object.DestroyImmediate(prefab);
                }
            }
        }
    }
}
