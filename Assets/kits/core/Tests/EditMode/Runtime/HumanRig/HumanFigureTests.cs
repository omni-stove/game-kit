using System;
using System.Reflection;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class HumanFigureTests
    {
        private GameObject _body;

        [TearDown]
        public void TearDown()
        {
            if (_body != null)
            {
                Object.DestroyImmediate(_body);
            }
        }

        [Test]
        public void NothingIsAttachedToAModelWithoutAnAnimator()
        {
            _body = new GameObject("Model");

            Assert.That(HumanFigure.AttachIfHuman(_body), Is.Null);
            Assert.That(_body.GetComponent<HumanFigure>(), Is.Null);
            Assert.That(HumanFigure.AttachIfHuman(null), Is.Null);
        }

        [Test]
        public void NothingIsAttachedToAModelWhoseAnimatorIsNotHumanoid()
        {
            _body = new GameObject("Model");
            new GameObject("Rig").AddComponent<Animator>().transform.SetParent(_body.transform, false);

            Assert.That(HumanFigure.AttachIfHuman(_body), Is.Null);
            Assert.That(_body.GetComponent<HumanFigure>(), Is.Null);
        }

        [Test]
        public void TheAnimatorValuesKeepTheNamesTheAction3DModelsWereMadeFor()
        {
            Assert.That(HumanFigure.DefaultSpeedParameter, Is.EqualTo("Speed"));
            Assert.That(HumanFigure.DefaultStrideRateParameter, Is.EqualTo("StrideRate"));
            Assert.That(HumanFigure.DefaultGroundedParameter, Is.EqualTo("Grounded"));
            Assert.That(HumanFigure.DefaultSharpness, Is.EqualTo(12f));
            Assert.That(HumanFigure.DefaultHipShare, Is.EqualTo(0.6f));
        }

        [Test]
        public void ANewFigureWritesTheDefaultAnimatorValueNames()
        {
            _body = new GameObject("Model");
            var figure = _body.AddComponent<HumanFigure>();

            Assert.That(figure.SpeedParameter, Is.EqualTo(HumanFigure.DefaultSpeedParameter));
            Assert.That(figure.StrideRateParameter, Is.EqualTo(HumanFigure.DefaultStrideRateParameter));
            Assert.That(figure.GroundedParameter, Is.EqualTo(HumanFigure.DefaultGroundedParameter));
        }

        [Test]
        public void TheAnimatorValueNamesCanBeSwappedForAnotherController()
        {
            _body = new GameObject("Model");
            var figure = _body.AddComponent<HumanFigure>();

            figure.SpeedParameter = "MoveBlend";
            figure.StrideRateParameter = "";
            figure.GroundedParameter = "OnGround";

            Assert.That(figure.SpeedParameter, Is.EqualTo("MoveBlend"));
            Assert.That(figure.StrideRateParameter, Is.Empty);
            Assert.That(figure.GroundedParameter, Is.EqualTo("OnGround"));
            Assert.DoesNotThrow(() => figure.Drive(new Vector3(1f, 0f, 0f), true));
        }

        [Test]
        public void TheAnimatorValueNamesAreSerializedSoAnAssetCanSwapThem()
        {
            _body = new GameObject("Model");
            var figure = _body.AddComponent<HumanFigure>();
            var serialized = new UnityEditor.SerializedObject(figure);
            serialized.FindProperty("_speedParameter").stringValue = "Blend";
            serialized.FindProperty("_strideRateParameter").stringValue = "Rate";
            serialized.FindProperty("_groundedParameter").stringValue = "Landed";
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.That(figure.SpeedParameter, Is.EqualTo("Blend"));
            Assert.That(figure.StrideRateParameter, Is.EqualTo("Rate"));
            Assert.That(figure.GroundedParameter, Is.EqualTo("Landed"));
        }

        [Test]
        public void AFigureWithoutAnAnimatorStaysStillAndTakesAnyMotion()
        {
            _body = new GameObject("Model");
            var figure = _body.AddComponent<HumanFigure>();

            Assert.DoesNotThrow(() => figure.Drive(new Vector3(float.NaN, 0f, float.PositiveInfinity), true));
            Assert.DoesNotThrow(() => figure.Drive(new Vector3(3f, 0f, 1f), false));
            Assert.That(figure.Animator, Is.Null);
            Assert.That(figure.LegDegrees, Is.EqualTo(0f));
            Assert.That(figure.Lift, Is.EqualTo(0f));
        }

        [Test]
        public void WithoutSettingsTheFigureWalksOnTheKitDefaults()
        {
            _body = new GameObject("Model");
            var figure = _body.AddComponent<HumanFigure>();

            Assert.That(figure.Settings, Is.Null);
            Assert.That(figure.StrideSpec, Is.SameAs(StrideSpec.Default));
            Assert.That(figure.StepHeightSpec, Is.SameAs(StepHeightSpec.Default));
            Assert.That(figure.StillSpeed, Is.EqualTo(HumanFigureSettings.DefaultStillSpeed));
            Assert.That(HumanFigureSettings.DefaultStillSpeed, Is.EqualTo(0.05f));
        }

        [Test]
        public void TheFigureReadsItsStrideStepAndStillSpeedFromTheSettings()
        {
            _body = new GameObject("Model");
            var figure = _body.AddComponent<HumanFigure>();
            var settings = ScriptableObject.CreateInstance<HumanFigureSettings>();
            try
            {
                settings.WalkClipSpeed = 1.1f;
                settings.RunClipSpeed = 3.2f;
                settings.FastRunClipSpeed = 6f;
                settings.FastRunStartSpeed = 4.5f;
                settings.StillSpeed = 0.2f;
                settings.StepFrequency = 5f;
                settings.StepMaxLag = 0.1f;
                settings.StepSnapDistance = 0.8f;
                settings.StepMaxSeconds = 0.02f;

                figure.Configure(settings);

                Assert.That(figure.Settings, Is.SameAs(settings));
                Assert.That(figure.StrideSpec.WalkClipSpeed, Is.EqualTo(1.1f));
                Assert.That(figure.StrideSpec.RunClipSpeed, Is.EqualTo(3.2f));
                Assert.That(figure.StrideSpec.FastRunClipSpeed, Is.EqualTo(6f));
                Assert.That(figure.StrideSpec.FastRunStartSpeed, Is.EqualTo(4.5f));
                Assert.That(figure.StrideSpec.WalkStartSpeed, Is.EqualTo(StrideSpec.DefaultWalkStartSpeed));
                Assert.That(figure.StillSpeed, Is.EqualTo(0.2f));
                Assert.That(figure.StepHeightSpec.Frequency, Is.EqualTo(5f));
                Assert.That(figure.StepHeightSpec.MaxLag, Is.EqualTo(0.1f));
                Assert.That(figure.StepHeightSpec.SnapDistance, Is.EqualTo(0.8f));
                Assert.That(figure.StepHeightSpec.MaxStepSeconds, Is.EqualTo(0.02f));

                figure.Configure(null);
                Assert.That(figure.StrideSpec, Is.SameAs(StrideSpec.Default));
                Assert.That(figure.StillSpeed, Is.EqualTo(HumanFigureSettings.DefaultStillSpeed));
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void SettingsTheSpecsRefuseLeaveTheDefaultsAndWarnOnce()
        {
            _body = new GameObject("Model");
            var figure = _body.AddComponent<HumanFigure>();
            var settings = ScriptableObject.CreateInstance<HumanFigureSettings>();
            settings.name = "SlowRun";
            try
            {
                settings.RunClipSpeed = settings.WalkClipSpeed;
                settings.StillSpeed = 0.3f;
                figure.Configure(settings);

                LogAssert.Expect(LogType.Warning, new Regex(@"^\[HumanFigure\] 'Model' uses the built-in defaults: human figure settings 'SlowRun' are invalid: .*runClipSpeed"));
                Assert.That(figure.StrideSpec, Is.SameAs(StrideSpec.Default));
                Assert.That(figure.StepHeightSpec, Is.SameAs(StepHeightSpec.Default));
                Assert.That(figure.StillSpeed, Is.EqualTo(HumanFigureSettings.DefaultStillSpeed), "the whole asset falls back, not only the refused part");
                LogAssert.NoUnexpectedReceived();

                Assert.Throws<InvalidOperationException>(() => settings.ToStrideSpec());
                settings.RunClipSpeed = StrideSpec.DefaultRunClipSpeed;
                settings.StillSpeed = float.NaN;
                Assert.Throws<InvalidOperationException>(() => settings.ToStillSpeed());
                settings.StepFrequency = 0f;
                Assert.Throws<InvalidOperationException>(() => settings.ToStepHeightSpec());
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void TheSettingsAssetDefaultsToTheKitValuesAndHasAMenu()
        {
            var settings = ScriptableObject.CreateInstance<HumanFigureSettings>();
            try
            {
                var stride = settings.ToStrideSpec();
                var step = settings.ToStepHeightSpec();

                Assert.That(stride.WalkClipSpeed, Is.EqualTo(StrideSpec.DefaultWalkClipSpeed));
                Assert.That(stride.RunClipSpeed, Is.EqualTo(StrideSpec.DefaultRunClipSpeed));
                Assert.That(stride.FastRunClipSpeed, Is.EqualTo(StrideSpec.DefaultFastRunClipSpeed));
                Assert.That(stride.WalkStartSpeed, Is.EqualTo(StrideSpec.DefaultWalkStartSpeed));
                Assert.That(stride.FastRunStartSpeed, Is.EqualTo(StrideSpec.DefaultFastRunStartSpeed));
                Assert.That(stride.MinRate, Is.EqualTo(StrideSpec.DefaultMinRate));
                Assert.That(stride.MaxRate, Is.EqualTo(StrideSpec.DefaultMaxRate));
                Assert.That(stride.BackwardDegrees, Is.EqualTo(StrideSpec.DefaultBackwardDegrees));
                Assert.That(stride.ForwardDegrees, Is.EqualTo(StrideSpec.DefaultForwardDegrees));
                Assert.That(step.Frequency, Is.EqualTo(StepHeightSpec.DefaultFrequency));
                Assert.That(step.MaxLag, Is.EqualTo(StepHeightSpec.DefaultMaxLag));
                Assert.That(step.SnapDistance, Is.EqualTo(StepHeightSpec.DefaultSnapDistance));
                Assert.That(step.MaxStepSeconds, Is.EqualTo(StepHeightSpec.DefaultMaxStepSeconds));
                Assert.That(settings.ToStillSpeed(), Is.EqualTo(HumanFigureSettings.DefaultStillSpeed));

                var menu = typeof(HumanFigureSettings).GetCustomAttribute<CreateAssetMenuAttribute>();
                Assert.That(menu, Is.Not.Null);
                Assert.That(menu.menuName, Is.EqualTo("GameKit/Human Figure Settings"));
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }
    }
}
