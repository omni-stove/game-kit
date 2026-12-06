using System.Collections.Generic;
using GameKit.Runtime;
using NUnit.Framework;
using RailShooter.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RailShooter.Tests
{
    public sealed class SoundsTests
    {
        private const int CueCount = 13;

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
            foreach (var sounds in new[] { new Sounds(), new Sounds(null, null, null, null, null, null, null, null, null, null, null, null, null) })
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
            var clips = new AudioClip[CueCount];
            for (var i = 0; i < clips.Length; i++)
            {
                clips[i] = Clip("Cue" + i);
            }

            var sounds = new Sounds(
                clips[0], clips[1], clips[2], clips[3], clips[4], clips[5], clips[6], clips[7], clips[8], clips[9], clips[10], clips[11], clips[12]);

            var cues = Cues(sounds);
            Assert.That(cues, Has.Count.EqualTo(CueCount));
            for (var i = 0; i < clips.Length; i++)
            {
                Assert.That(cues[i].IsSet, Is.True, clips[i].name);
                Assert.That(cues[i].Asset, Is.SameAs(clips[i]), clips[i].name);
            }
        }

        [Test]
        public void ADestroyedClipCountsAsEmpty()
        {
            var clip = Clip("Gone");
            var sounds = new Sounds(shot: clip);

            Object.DestroyImmediate(clip);

            Assert.That(sounds.Shot.IsSet, Is.False);
        }

        private static List<AssetOverride<AudioClip>> Cues(Sounds sounds)
        {
            return new List<AssetOverride<AudioClip>>
            {
                sounds.Shot,
                sounds.HomingShot,
                sounds.Marked,
                sounds.EnemyDown,
                sounds.EnemyShot,
                sounds.Deflected,
                sounds.PlayerHit,
                sounds.Chain,
                sounds.Ring,
                sounds.BossAppeared,
                sounds.BossPartDown,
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
