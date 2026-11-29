using System.Collections.Generic;
using GameKit.Runtime;
using NUnit.Framework;
using Tactics.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Tactics.Tests
{
    public sealed class TacticsSoundsTests
    {
        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            TacticsTestGames.Destroy(_made);
            _made.Clear();
        }

        [Test]
        public void AnEmptySetHasNoClipAndPlaysNothing()
        {
            var source = Track(new GameObject("Audio")).AddComponent<AudioSource>();

            foreach (var sounds in new[] { new TacticsSounds(), new TacticsSounds(null, null, null, null, null, null, null, null, null, null) })
            {
                foreach (var slot in Slots(sounds))
                {
                    Assert.That(slot.IsSet, Is.False);
                    Assert.That(TacticsSounds.Play(source, slot), Is.False, "an empty slot is silent");
                }
            }
        }

        [Test]
        public void EverySlotKeepsTheClipGivenForIt()
        {
            var clips = new AudioClip[10];
            for (var i = 0; i < clips.Length; i++)
            {
                clips[i] = Clip("TacticsSoundsTests." + i);
            }

            var sounds = new TacticsSounds(clips[0], clips[1], clips[2], clips[3], clips[4], clips[5], clips[6], clips[7], clips[8], clips[9]);

            var slots = Slots(sounds);
            Assert.That(slots, Has.Count.EqualTo(clips.Length));
            for (var i = 0; i < clips.Length; i++)
            {
                Assert.That(slots[i].Asset, Is.SameAs(clips[i]), "slot " + i);
            }
        }

        [Test]
        public void ASetClipIsPlayedOnTheSource()
        {
            var source = Track(new GameObject("Audio")).AddComponent<AudioSource>();
            var sounds = new TacticsSounds(confirm: Clip("Confirm"));

            Assert.That(TacticsSounds.Play(source, sounds.Confirm), Is.True);
            Assert.That(TacticsSounds.Play(source, sounds.Cancel), Is.False, "the unset cancel slot stays silent");
        }

        [Test]
        public void NoSourceOrADestroyedClipPlaysNothing()
        {
            var source = Track(new GameObject("Audio")).AddComponent<AudioSource>();
            var clip = AudioClip.Create("Gone", 441, 1, 44100, false);
            var sounds = new TacticsSounds(won: clip, lost: Clip("Lost"));
            Object.DestroyImmediate(clip);

            Assert.That(sounds.Won.IsSet, Is.False);
            Assert.That(TacticsSounds.Play(source, sounds.Won), Is.False);
            Assert.That(TacticsSounds.Play(null, sounds.Lost), Is.False);
        }

        private static List<AssetOverride<AudioClip>> Slots(TacticsSounds sounds)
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
