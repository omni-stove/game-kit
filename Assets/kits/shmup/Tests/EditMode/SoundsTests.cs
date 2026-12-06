using System.Collections.Generic;
using GameKit.Runtime;
using NUnit.Framework;
using Shmup.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shmup.Tests
{
    public sealed class SoundsTests
    {
        private readonly List<AudioClip> _clips = new List<AudioClip>();

        [TearDown]
        public void TearDown()
        {
            foreach (var clip in _clips)
            {
                if (clip != null)
                {
                    Object.DestroyImmediate(clip);
                }
            }

            _clips.Clear();
        }

        [Test]
        public void EmptySoundsPlayNothing()
        {
            foreach (var sounds in new[] { new Sounds(), new Sounds(null, null, null, null, null, null, null) })
            {
                foreach (var cue in Cues(sounds))
                {
                    Assert.That(cue.IsSet, Is.False);
                    Assert.That(cue.Asset, Is.Null);
                }
            }
        }

        [Test]
        public void EachSetClipIsKeptUnderItsOwnCue()
        {
            var clips = new AudioClip[7];
            for (var i = 0; i < clips.Length; i++)
            {
                clips[i] = Clip("Cue" + i);
            }

            var sounds = new Sounds(clips[0], clips[1], clips[2], clips[3], clips[4], clips[5], clips[6]);

            var cues = Cues(sounds);
            for (var i = 0; i < clips.Length; i++)
            {
                Assert.That(cues[i].IsSet, Is.True, clips[i].name);
                Assert.That(cues[i].Asset, Is.SameAs(clips[i]), clips[i].name);
            }
        }

        [Test]
        public void OnlyTheSetCuePlays()
        {
            var hit = Clip("PlayerHit");

            var sounds = new Sounds(playerHit: hit);

            Assert.That(sounds.PlayerHit.Asset, Is.SameAs(hit));
            var cues = Cues(sounds);
            for (var i = 1; i < cues.Length; i++)
            {
                Assert.That(cues[i].IsSet, Is.False, "cue " + i);
            }
        }

        [Test]
        public void ADestroyedClipCountsAsEmpty()
        {
            var won = Clip("Won");
            var sounds = new Sounds(won: won);

            Object.DestroyImmediate(won);

            Assert.That(sounds.Won.IsSet, Is.False);
            Assert.That(sounds.Won.Asset, Is.Null);
        }

        private static AssetOverride<AudioClip>[] Cues(Sounds sounds)
        {
            return new[]
            {
                sounds.PlayerHit,
                sounds.Bomb,
                sounds.EnemyDown,
                sounds.BossAppeared,
                sounds.PhaseChanged,
                sounds.Won,
                sounds.Lost,
            };
        }

        private AudioClip Clip(string name)
        {
            var clip = AudioClip.Create(name, 1, 1, 44100, false);
            _clips.Add(clip);
            return clip;
        }
    }
}
