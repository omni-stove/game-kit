using System.Collections.Generic;
using GameKit.Runtime;
using NUnit.Framework;
using Tactics.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Tactics.Tests
{
    public sealed class SoundsTests
    {
        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            TestGames.Destroy(_made);
            _made.Clear();
        }

        [Test]
        public void AnEmptySetHasNoClip()
        {
            foreach (var sounds in new[] { new Sounds(), new Sounds(null, null, null, null, null, null, null, null, null, null) })
            {
                foreach (var slot in Slots(sounds))
                {
                    Assert.That(slot.IsSet, Is.False);
                }
            }
        }

        [Test]
        public void EverySlotKeepsTheClipGivenForIt()
        {
            var clips = new AudioClip[10];
            for (var i = 0; i < clips.Length; i++)
            {
                clips[i] = Clip("SoundsTests." + i);
            }

            var sounds = new Sounds(clips[0], clips[1], clips[2], clips[3], clips[4], clips[5], clips[6], clips[7], clips[8], clips[9]);

            var slots = Slots(sounds);
            Assert.That(slots, Has.Count.EqualTo(clips.Length));
            for (var i = 0; i < clips.Length; i++)
            {
                Assert.That(slots[i].Asset, Is.SameAs(clips[i]), "slot " + i);
            }
        }

        private static List<AssetOverride<AudioClip>> Slots(Sounds sounds)
        {
            return new List<AssetOverride<AudioClip>>
            {
                sounds.Confirm,
                sounds.Cancel,
                sounds.Cursor,
                sounds.Move,
                sounds.Attack,
                sounds.Hit,
                sounds.Killed,
                sounds.TurnStarted,
                sounds.Won,
                sounds.Lost,
            };
        }

        private AudioClip Clip(string name)
        {
            return Track(AudioClip.Create(name, 441, 1, 44100, false));
        }

        private T Track<T>(T item)
            where T : Object
        {
            _made.Add(item);
            return item;
        }
    }
}
