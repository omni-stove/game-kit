using System;
using System.Reflection;
using NUnit.Framework;
using Shooter.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    // 既存のアセットは欄の名前と型で参照を保存しているので、包んだ後も欄そのものは変えていないことを確かめる。
    public sealed class StealthAssetOverrideSlotsTests
    {
        [TestCase(typeof(DecoyDeployDefinition), "_callSound", typeof(AudioClip))]
        [TestCase(typeof(DistractionThrowDefinition), "_prefab", typeof(GameObject))]
        [TestCase(typeof(DistractionThrowDefinition), "_landingSound", typeof(AudioClip))]
        public void TheSerializedSlotKeepsItsNameAndType(Type owner, string fieldName, Type fieldType)
        {
            var field = owner.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.That(field, Is.Not.Null, $"{owner.Name}.{fieldName} is still there");
            Assert.That(field.FieldType, Is.EqualTo(fieldType));
            Assert.That(field.GetCustomAttribute<SerializeField>(), Is.Not.Null);
        }

        [Test]
        public void TheOverridesWrapWhatTheSlotsHold()
        {
            var prefab = new GameObject("Art");
            var clip = AudioClip.Create("Clip", 1, 1, 8000, false);
            var decoy = ScriptableObject.CreateInstance<DecoyDeployDefinition>();
            var distraction = ScriptableObject.CreateInstance<DistractionThrowDefinition>();
            try
            {
                Assert.That(decoy.CallSoundOverride.IsSet, Is.False);
                Assert.That(distraction.PrefabOverride.IsSet, Is.False);
                Assert.That(distraction.LandingSoundOverride.IsSet, Is.False);

                decoy.CallSound = clip;
                distraction.Prefab = prefab;
                distraction.LandingSound = clip;

                Assert.That(decoy.CallSoundOverride.Asset, Is.SameAs(clip));
                Assert.That(distraction.PrefabOverride.Asset, Is.SameAs(prefab));
                Assert.That(distraction.LandingSoundOverride.Asset, Is.SameAs(clip));

                Object.DestroyImmediate(prefab);
                Assert.That(distraction.PrefabOverride.IsSet, Is.False, "a destroyed prefab falls back to the code-built ball");
            }
            finally
            {
                if (prefab != null)
                {
                    Object.DestroyImmediate(prefab);
                }

                Object.DestroyImmediate(clip);
                Object.DestroyImmediate(decoy);
                Object.DestroyImmediate(distraction);
            }
        }
    }
}
