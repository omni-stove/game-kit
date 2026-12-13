using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed class PrefabEffectAssetTests
    {
        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var made in _made)
            {
                if (made != null)
                {
                    Object.DestroyImmediate(made);
                }
            }

            _made.Clear();
        }

        [Test]
        public void PlayCopiesThePrefabWithTheConfiguredLifetime()
        {
            var prefab = Make("Prefab");
            var asset = MakeAsset();
            asset.Prefab = prefab;
            asset.MaxLifetime = 2f;
            var parent = Make("Parent");

            var handle = asset.Play(new Vector3(0f, 5f, 0f), Quaternion.identity, parent.transform);

            var playback = handle as PrefabEffectPlayback;
            Assert.That(playback, Is.Not.Null);
            _made.Add(playback.gameObject);
            Assert.That(asset.IsPlayable, Is.True);
            Assert.That(playback.transform.parent, Is.SameAs(parent.transform));
            Assert.That(Vector3.Distance(playback.transform.position, new Vector3(0f, 5f, 0f)), Is.LessThan(1e-4f));
            Assert.That(playback.MaxLifetime, Is.EqualTo(2f));
        }

        [Test]
        public void AnAssetWithoutAPrefabIsNotPlayableAndReturnsAFinishedHandle()
        {
            var asset = MakeAsset();

            var handle = asset.Play(Vector3.zero, Quaternion.identity, null);

            Assert.That(asset.IsPlayable, Is.False);
            Assert.That(handle, Is.SameAs(FinishedEffectHandle.Instance));
            Assert.That(handle.IsFinished, Is.True);
        }

        [Test]
        public void ANegativeLifetimeIsClampedToNoCap()
        {
            var asset = MakeAsset();

            asset.MaxLifetime = -3f;

            Assert.That(asset.MaxLifetime, Is.EqualTo(0f));
        }

        private GameObject Make(string name)
        {
            var made = new GameObject(name);
            _made.Add(made);
            return made;
        }

        private PrefabEffectAsset MakeAsset()
        {
            var asset = ScriptableObject.CreateInstance<PrefabEffectAsset>();
            _made.Add(asset);
            return asset;
        }
    }
}
