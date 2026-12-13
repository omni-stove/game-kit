using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed class PrefabEffectPlaybackTests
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
        public void SpawnCopiesThePrefabAtTheWorldPoseUnderTheParent()
        {
            var prefab = Make("Prefab");
            var parent = Make("Parent");
            parent.transform.SetPositionAndRotation(new Vector3(10f, 0f, 0f), Quaternion.Euler(0f, 45f, 0f));
            var rotation = Quaternion.Euler(0f, 90f, 0f);

            var playback = Track(PrefabEffectAsset.Spawn(prefab, new Vector3(1f, 2f, 3f), rotation, parent.transform, 0f));

            Assert.That(playback.gameObject, Is.Not.SameAs(prefab));
            Assert.That(playback.gameObject.name, Is.EqualTo("Prefab(Clone)"));
            Assert.That(playback.transform.parent, Is.SameAs(parent.transform));
            Assert.That(Vector3.Distance(playback.transform.position, new Vector3(1f, 2f, 3f)), Is.LessThan(1e-4f));
            Assert.That(Quaternion.Angle(playback.transform.rotation, rotation), Is.LessThan(0.01f));
            Assert.That(playback.IsFinished, Is.False);
            Assert.That(prefab.GetComponent<PrefabEffectPlayback>(), Is.Null, "the prefab itself is left untouched");
        }

        [Test]
        public void SpawningWithoutAPrefabIsRejected()
        {
            Assert.Throws<System.ArgumentNullException>(() => PrefabEffectAsset.Spawn(null, Vector3.zero, Quaternion.identity, null, 0f));
            Assert.Throws<System.ArgumentNullException>(() => PrefabEffectPlayback.Attach(null, 0f));
        }

        [Test]
        public void StoppingImmediatelyRemovesTheCopy()
        {
            var prefab = MakeTrailPrefab(0.5f);
            var playback = Track(PrefabEffectAsset.Spawn(prefab, Vector3.zero, Quaternion.identity, null, 0f));
            var copy = playback.gameObject;

            playback.Stop(true);

            Assert.That(playback.IsFinished, Is.True);
            Assert.That(copy == null, Is.True);
        }

        [Test]
        public void ATrailKeepsGoingUntilStoppedThenFadesForItsTime()
        {
            var prefab = MakeTrailPrefab(0.5f);
            var playback = Track(PrefabEffectAsset.Spawn(prefab, Vector3.zero, Quaternion.identity, null, 0f));
            var copy = playback.gameObject;
            var trail = copy.GetComponent<TrailRenderer>();

            playback.Tick(10f);
            Assert.That(playback.IsFinished, Is.False, "a trail has no end of its own while it is emitting");

            playback.Stop(false);
            Assert.That(playback.IsStopping, Is.True);
            Assert.That(trail.emitting, Is.False);

            playback.Tick(0.4f);
            Assert.That(playback.IsFinished, Is.False, "the drawn line is left to fade for the trail's time");

            playback.Tick(0.2f);
            Assert.That(playback.IsFinished, Is.True);
            Assert.That(copy == null, Is.True);
        }

        [Test]
        public void ParticlesThatAreGoneRemoveTheCopy()
        {
            var prefab = Make("Particles");
            prefab.AddComponent<ParticleSystem>();
            var playback = Track(PrefabEffectAsset.Spawn(prefab, Vector3.zero, Quaternion.identity, null, 0f));
            var copy = playback.gameObject;
            copy.GetComponent<ParticleSystem>().Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            playback.Tick(0.1f);

            Assert.That(playback.IsFinished, Is.True);
            Assert.That(copy == null, Is.True);
        }

        [Test]
        public void TheLifetimeCapRemovesTheCopyEvenWhileEmitting()
        {
            var prefab = MakeTrailPrefab(0.5f);
            var playback = Track(PrefabEffectAsset.Spawn(prefab, Vector3.zero, Quaternion.identity, null, 1f));

            playback.Tick(0.5f);
            Assert.That(playback.IsFinished, Is.False);

            playback.Tick(0.6f);
            Assert.That(playback.IsFinished, Is.True);
        }

        [Test]
        public void ACopyWithNothingToFadeStaysUntilStoppedAndThenGoesAtOnce()
        {
            var prefab = Make("Shape");
            var playback = Track(PrefabEffectAsset.Spawn(prefab, Vector3.zero, Quaternion.identity, null, 0f));
            var copy = playback.gameObject;

            playback.Tick(100f);
            Assert.That(playback.IsFinished, Is.False);

            playback.Stop(false);
            Assert.That(playback.IsFinished, Is.True);
            Assert.That(copy == null, Is.True);
        }

        [Test]
        public void StoppingTwiceOrAfterTheEndDoesNothing()
        {
            var prefab = MakeTrailPrefab(0.5f);
            var playback = Track(PrefabEffectAsset.Spawn(prefab, Vector3.zero, Quaternion.identity, null, 0f));

            playback.Stop(false);
            playback.Tick(0.3f);
            playback.Stop(false);
            playback.Tick(0.3f);
            Assert.That(playback.IsFinished, Is.True, "a second soft stop does not restart the fade");

            Assert.DoesNotThrow(() => playback.Stop(true));
            Assert.DoesNotThrow(() => playback.Tick(1f));
        }

        [Test]
        public void ACopyDestroyedFromOutsideReadsAsFinished()
        {
            var prefab = Make("Shape");
            var playback = PrefabEffectAsset.Spawn(prefab, Vector3.zero, Quaternion.identity, null, 0f);
            IEffectHandle handle = playback;

            Object.DestroyImmediate(playback.gameObject);

            Assert.That(handle.IsFinished, Is.True);
            Assert.DoesNotThrow(() => handle.Stop(true));
        }

        [Test]
        public void ANegativeLifetimeMeansNoCap()
        {
            var prefab = Make("Shape");
            var playback = Track(PrefabEffectAsset.Spawn(prefab, Vector3.zero, Quaternion.identity, null, -1f));

            playback.Tick(100f);

            Assert.That(playback.MaxLifetime, Is.EqualTo(0f));
            Assert.That(playback.IsFinished, Is.False);
        }

        private GameObject Make(string name)
        {
            var made = new GameObject(name);
            _made.Add(made);
            return made;
        }

        private GameObject MakeTrailPrefab(float time)
        {
            var prefab = Make("Trail");
            prefab.AddComponent<TrailRenderer>().time = time;
            return prefab;
        }

        private PrefabEffectPlayback Track(PrefabEffectPlayback playback)
        {
            _made.Add(playback.gameObject);
            return playback;
        }
    }
}
