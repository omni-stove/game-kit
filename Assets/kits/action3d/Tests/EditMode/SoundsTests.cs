using System.Collections.Generic;
using Action3D.Runtime;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Action3D.Tests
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
            foreach (var sounds in new[] { new Sounds(), new Sounds(null, null, null, null, null, null, null, null, null, null) })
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
            var clips = new AudioClip[10];
            for (var i = 0; i < clips.Length; i++)
            {
                clips[i] = Clip("Cue" + i);
            }

            var sounds = new Sounds(clips[0], clips[1], clips[2], clips[3], clips[4], clips[5], clips[6], clips[7], clips[8], clips[9]);

            var cues = Cues(sounds);
            for (var i = 0; i < clips.Length; i++)
            {
                Assert.That(cues[i].Asset, Is.SameAs(clips[i]), "cue " + i);
            }
        }

        [Test]
        public void ADestroyedClipCountsAsEmpty()
        {
            var clip = Clip("Gone");
            var sounds = new Sounds(star: clip);
            Object.DestroyImmediate(clip);

            Assert.That(sounds.Star.IsSet, Is.False);
        }

        private static AssetOverride<AudioClip>[] Cues(Sounds sounds)
        {
            return new[]
            {
                sounds.Jump, sounds.Pound, sounds.Coin, sounds.Star, sounds.DoorOpened, sounds.Stomp, sounds.Hurt, sounds.Fell, sounds.Won, sounds.Lost,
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
