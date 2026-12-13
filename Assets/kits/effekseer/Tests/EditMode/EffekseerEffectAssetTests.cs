using System;
using System.Collections.Generic;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Efk = global::Effekseer;
using Object = UnityEngine.Object;

namespace GameKit.Effekseer.Tests
{
    public sealed class EffekseerEffectAssetTests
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
        public void ANewAssetHoldsTheDefaultsAndNoEffect()
        {
            var asset = MakeAsset();

            Assert.That(asset.Effect, Is.Null);
            Assert.That(asset.IsPlayable, Is.False);
            Assert.That(asset.Speed, Is.EqualTo(1f));
            Assert.That(asset.Scale, Is.EqualTo(1f));
            Assert.That(asset.Color, Is.EqualTo(Color.white));
            Assert.That(asset.MaxLifetime, Is.EqualTo(0f));
        }

        [Test]
        public void TheSerializedFieldsAreReadBack()
        {
            var asset = MakeAsset();
            var effect = Make<Efk.EffekseerEffectAsset>();
            var color = new Color(1f, 0.5f, 0.25f, 0.75f);

            using (var serialized = new SerializedObject(asset))
            {
                serialized.FindProperty("_effect").objectReferenceValue = effect;
                serialized.FindProperty("_speed").floatValue = 2.5f;
                serialized.FindProperty("_scale").floatValue = 0.5f;
                serialized.FindProperty("_color").colorValue = color;
                serialized.FindProperty("_maxLifetime").floatValue = 3f;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            Assert.That(asset.Effect, Is.SameAs(effect));
            Assert.That(asset.IsPlayable, Is.True);
            Assert.That(asset.Speed, Is.EqualTo(2.5f));
            Assert.That(asset.Scale, Is.EqualTo(0.5f));
            Assert.That(asset.Color, Is.EqualTo(color));
            Assert.That(asset.MaxLifetime, Is.EqualTo(3f));
        }

        [Test]
        public void TheFieldsAreReadFromJsonData()
        {
            var asset = MakeAsset();

            JsonUtility.FromJsonOverwrite("{\"_speed\":0.25,\"_scale\":4,\"_color\":{\"r\":0,\"g\":1,\"b\":0,\"a\":1},\"_maxLifetime\":1.5}", asset);

            Assert.That(asset.Speed, Is.EqualTo(0.25f));
            Assert.That(asset.Scale, Is.EqualTo(4f));
            Assert.That(asset.Color, Is.EqualTo(Color.green));
            Assert.That(asset.MaxLifetime, Is.EqualTo(1.5f));
        }

        [Test]
        public void NegativeValuesAreClampedToZero()
        {
            var asset = MakeAsset();

            asset.Speed = -1f;
            asset.Scale = -2f;
            asset.MaxLifetime = -3f;

            Assert.That(asset.Speed, Is.EqualTo(0f));
            Assert.That(asset.Scale, Is.EqualTo(0f));
            Assert.That(asset.MaxLifetime, Is.EqualTo(0f));
        }

        [Test]
        public void ADestroyedEffectCountsAsEmpty()
        {
            var asset = MakeAsset();
            var effect = Make<Efk.EffekseerEffectAsset>();
            asset.Effect = effect;

            Object.DestroyImmediate(effect);

            Assert.That(asset.Effect, Is.Null);
            Assert.That(asset.IsPlayable, Is.False);
        }

        [Test]
        public void PlayingWithoutAnEffectGivesAFinishedHandle()
        {
            var handle = MakeAsset().Play(Vector3.zero, Quaternion.identity, null);

            Assert.That(handle, Is.SameAs(FinishedEffectHandle.Instance));
        }

        [Test]
        public void AReferenceToAnAssetWithoutAnEffectFallsBack()
        {
            var parent = Make("Parent");
            var shape = Make("Fallback");
            EffectReference reference = MakeAsset();
            var position = new Vector3(2f, 0f, -1f);
            var rotation = Quaternion.Euler(0f, 90f, 0f);

            var handle = reference.Play(position, rotation, parent.transform, () => shape);

            Assert.That(reference.IsSet, Is.False);
            Assert.That(handle, Is.SameAs(shape.GetComponent<PrefabEffectPlayback>()));
            Assert.That(shape.transform.parent, Is.SameAs(parent.transform));
            Assert.That(Vector3.Distance(shape.transform.position, position), Is.LessThan(1e-4f));
            Assert.That(Quaternion.Angle(shape.transform.rotation, rotation), Is.LessThan(0.01f));
        }

        [Test]
        public void AReferenceToAnAssetWithoutAnEffectUsesItsPrefabBeforeTheFallback()
        {
            var prefab = Make("Prefab");
            var reference = new EffectReference(MakeAsset(), prefab);
            Func<GameObject> mustNotBuild = () => throw new AssertionException("must not build the fallback");

            var handle = reference.Play(Vector3.zero, Quaternion.identity, mustNotBuild);
            var copy = ((PrefabEffectPlayback)handle).gameObject;
            _made.Add(copy);

            Assert.That(reference.IsSet, Is.True);
            Assert.That(copy, Is.Not.SameAs(prefab));
        }

        private EffekseerEffectAsset MakeAsset()
        {
            return Make<EffekseerEffectAsset>();
        }

        private T Make<T>()
            where T : ScriptableObject
        {
            var made = ScriptableObject.CreateInstance<T>();
            _made.Add(made);
            return made;
        }

        private GameObject Make(string name)
        {
            var made = new GameObject(name);
            _made.Add(made);
            return made;
        }
    }
}
