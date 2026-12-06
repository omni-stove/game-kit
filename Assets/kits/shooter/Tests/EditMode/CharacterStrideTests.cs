using System;
using System.Collections.Generic;
using System.Reflection;
using GameKit.Core;
using NUnit.Framework;
using Shooter.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    // 速さから混ぜ方と再生速度を決める計算は GameKit.Core の StridePoseTests が確かめる。
    public sealed class CharacterStrideTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            GameContent.Use(null);
            for (var i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null)
                {
                    Object.DestroyImmediate(_created[i]);
                }
            }

            _created.Clear();
        }

        [Test]
        public void TheDefaultSettingsAttachNothingAndHoldTheTunedValues()
        {
            var settings = Track(ScriptableObject.CreateInstance<CharacterStrideSettings>());

            Assert.That(settings.AttachToCharacters, Is.False);
            Assert.That(settings.WalkClipSpeed, Is.EqualTo(1.37f));
            Assert.That(settings.RunClipSpeed, Is.EqualTo(2.94f));
            Assert.That(settings.FastRunClipSpeed, Is.EqualTo(5.55f));
            Assert.That(settings.WalkStartSpeed, Is.EqualTo(0.4f));
            Assert.That(settings.FastRunStartSpeed, Is.EqualTo(4f));
            Assert.That(settings.MinRate, Is.EqualTo(0.5f));
            Assert.That(settings.MaxRate, Is.EqualTo(1.5f));
            Assert.That(settings.BackwardDegrees, Is.EqualTo(100f));
            Assert.That(settings.ForwardDegrees, Is.EqualTo(80f));
            Assert.That(settings.HipShare, Is.EqualTo(0.6f));
            Assert.That(settings.Sharpness, Is.EqualTo(12f));
            Assert.That(settings.AirborneSeconds, Is.EqualTo(0.25f));
            Assert.That(settings.MaxSpeed, Is.EqualTo(15f));
            Assert.That(settings.WalksWhileAiming, Is.True);
        }

        [Test]
        public void TheSpecCarriesTheConfiguredClipSpeedsAndRejectsBadOnes()
        {
            var settings = Track(ScriptableObject.CreateInstance<CharacterStrideSettings>());
            settings.WalkClipSpeed = 1.2f;
            settings.RunClipSpeed = 3f;
            settings.FastRunClipSpeed = 6f;

            var spec = settings.ToStrideSpec();
            Assert.That(spec.WalkClipSpeed, Is.EqualTo(1.2f));
            Assert.That(spec.RunClipSpeed, Is.EqualTo(3f));
            Assert.That(spec.FastRunClipSpeed, Is.EqualTo(6f));

            settings.RunClipSpeed = 1f;
            Assert.Throws<InvalidOperationException>(() => settings.ToStrideSpec());
        }

        [Test]
        public void ItAttachesOnlyWhenTheSettingsTurnItOn()
        {
            var content = Track(ScriptableObject.CreateInstance<GameContent>());
            GameContent.Use(content);
            var settings = Track(ScriptableObject.CreateInstance<CharacterStrideSettings>());
            content.CharacterStride = settings;
            var character = Track(new GameObject("Body")).AddComponent<CharacterAnimator>();

            Assert.That(CharacterStride.AttachIfEnabled(character), Is.False);
            settings.AttachToCharacters = true;
            Assert.That(CharacterStride.AttachIfEnabled(character), Is.True);
            Assert.That(CharacterStride.AttachIfEnabled(character), Is.False, "it is not attached twice");
            Assert.That(CharacterStride.AttachIfEnabled(null), Is.False);
        }

        [Test]
        public void ItTurnsTheLegsBeforeTheAnimatorPlacesTheFeet()
        {
            var animator = typeof(CharacterAnimator).GetCustomAttribute<DefaultExecutionOrder>().order;
            var stride = typeof(CharacterStride).GetCustomAttribute<DefaultExecutionOrder>().order;

            Assert.That(stride, Is.LessThan(animator));
        }

        [Test]
        public void ABodyWithoutAHumanRigLeavesItsLegsAlone()
        {
            var body = Track(new GameObject("Body"));
            body.AddComponent<CharacterAnimator>();
            var stride = body.AddComponent<CharacterStride>();

            Assert.DoesNotThrow(() => Invoke(stride, "Update"));
            Assert.DoesNotThrow(() => Invoke(stride, "LateUpdate"));
            Assert.That(stride.LegDegrees, Is.EqualTo(0f));
        }

        [Test]
        public void TheClipSpeedDefaultsAreTheCoreOnes()
        {
            var settings = Track(ScriptableObject.CreateInstance<CharacterStrideSettings>());
            var spec = settings.ToStrideSpec();

            Assert.That(spec.WalkClipSpeed, Is.EqualTo(StrideSpec.Default.WalkClipSpeed));
            Assert.That(spec.RunClipSpeed, Is.EqualTo(StrideSpec.Default.RunClipSpeed));
            Assert.That(spec.FastRunClipSpeed, Is.EqualTo(StrideSpec.Default.FastRunClipSpeed));
        }

        private static void Invoke(CharacterStride stride, string method)
        {
            typeof(CharacterStride).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(stride, null);
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}
