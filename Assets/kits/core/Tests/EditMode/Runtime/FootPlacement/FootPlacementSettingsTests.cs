using System;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed class FootPlacementSettingsTests
    {
        private FootPlacementSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<FootPlacementSettings>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_settings);
        }

        [Test]
        public void ANewAssetHoldsTheCodeDefaults()
        {
            var spec = _settings.ToFootPlacementSpec();
            Assert.That(spec.HeightFollowSpeed, Is.EqualTo(FootPlacementSpec.DefaultHeightFollowSpeed));
            Assert.That(spec.SnapHeightDifference, Is.EqualTo(FootPlacementSpec.DefaultSnapHeightDifference));
            Assert.That(spec.RaycastUp, Is.EqualTo(FootPlacementSpec.DefaultRaycastUp));
            Assert.That(spec.RaycastDown, Is.EqualTo(FootPlacementSpec.DefaultRaycastDown));
            Assert.That(spec.FootHeight, Is.EqualTo(FootPlacementSpec.DefaultFootHeight));
            Assert.That(spec.MaxPelvisDrop, Is.EqualTo(FootPlacementSpec.DefaultMaxPelvisDrop));
            Assert.That(spec.MaxFootTiltDegrees, Is.EqualTo(FootPlacementSpec.DefaultMaxFootTiltDegrees));
            Assert.That(spec.WeightBlendSpeed, Is.EqualTo(FootPlacementSpec.DefaultWeightBlendSpeed));
            Assert.That(spec.IkCullDistance, Is.EqualTo(FootPlacementSpec.DefaultIkCullDistance));

            var stair = _settings.ToStairStepSpec();
            Assert.That(stair.LiftHeight, Is.EqualTo(StairStepSpec.DefaultLiftHeight));
            Assert.That(stair.ProbeCount, Is.EqualTo(StairStepSpec.DefaultProbeCount));
            Assert.That(stair.ProbeSpacing, Is.EqualTo(StairStepSpec.DefaultProbeSpacing));
            Assert.That(stair.EdgeHeight, Is.EqualTo(StairStepSpec.DefaultEdgeHeight));
            Assert.That(stair.EdgeMargin, Is.EqualTo(StairStepSpec.DefaultEdgeMargin));
            Assert.That(stair.MaxStrideScale, Is.EqualTo(StairStepSpec.DefaultMaxStrideScale));
            Assert.That(stair.ArcClearance, Is.EqualTo(StairStepSpec.DefaultArcClearance));

            Assert.That(_settings.GroundLayers.value, Is.EqualTo(Physics.DefaultRaycastLayers));
        }

        [Test]
        public void TheBonePathsStartEmptyForTheUserToFillIn()
        {
            Assert.That(_settings.PelvisPath, Is.Empty);
            Assert.That(_settings.LeftUpperLegPath, Is.Empty);
            Assert.That(_settings.LeftLowerLegPath, Is.Empty);
            Assert.That(_settings.LeftFootPath, Is.Empty);
            Assert.That(_settings.RightUpperLegPath, Is.Empty);
            Assert.That(_settings.RightLowerLegPath, Is.Empty);
            Assert.That(_settings.RightFootPath, Is.Empty);
        }

        [Test]
        public void CopiedSpecsComeBackUnchanged()
        {
            _settings.CopyFrom(new FootPlacementSpec(5f, 2f, 0.3f, 0.6f, 0.1f, 0.25f, 20f, 3f, 40f));
            _settings.CopyFrom(new StairStepSpec(0.06f, 7, 0.04f, 0.07f, 0.1f, 1.5f, 0.08f));

            var spec = _settings.ToFootPlacementSpec();
            Assert.That(spec.HeightFollowSpeed, Is.EqualTo(5f));
            Assert.That(spec.SnapHeightDifference, Is.EqualTo(2f));
            Assert.That(spec.RaycastUp, Is.EqualTo(0.3f));
            Assert.That(spec.RaycastDown, Is.EqualTo(0.6f));
            Assert.That(spec.FootHeight, Is.EqualTo(0.1f));
            Assert.That(spec.MaxPelvisDrop, Is.EqualTo(0.25f));
            Assert.That(spec.MaxFootTiltDegrees, Is.EqualTo(20f));
            Assert.That(spec.WeightBlendSpeed, Is.EqualTo(3f));
            Assert.That(spec.IkCullDistance, Is.EqualTo(40f));

            var stair = _settings.ToStairStepSpec();
            Assert.That(stair.LiftHeight, Is.EqualTo(0.06f));
            Assert.That(stair.ProbeCount, Is.EqualTo(7));
            Assert.That(stair.ProbeSpacing, Is.EqualTo(0.04f));
            Assert.That(stair.EdgeHeight, Is.EqualTo(0.07f));
            Assert.That(stair.EdgeMargin, Is.EqualTo(0.1f));
            Assert.That(stair.MaxStrideScale, Is.EqualTo(1.5f));
            Assert.That(stair.ArcClearance, Is.EqualTo(0.08f));
        }

        [Test]
        public void InvalidValuesAreReportedWithTheAssetName()
        {
            _settings.name = "BadFeet";
            _settings.RaycastDown = 0f;
            var footError = Assert.Throws<InvalidOperationException>(() => _settings.ToFootPlacementSpec());
            Assert.That(footError.Message, Does.StartWith("foot placement settings 'BadFeet' are invalid"));

            _settings.ProbeCount = 1;
            var stairError = Assert.Throws<InvalidOperationException>(() => _settings.ToStairStepSpec());
            Assert.That(stairError.Message, Does.StartWith("foot placement settings 'BadFeet' are invalid"));
        }

        [Test]
        public void TheStepHeightComesFromTheSettings()
        {
            var defaults = _settings.ToStepHeightSpec();
            Assert.That(defaults.Frequency, Is.EqualTo(StepHeightSpec.DefaultFrequency));
            Assert.That(defaults.MaxLag, Is.EqualTo(StepHeightSpec.DefaultMaxLag));

            _settings.StepFrequency = 6f;
            _settings.StepMaxLag = 0.1f;
            var spec = _settings.ToStepHeightSpec();
            Assert.That(spec.Frequency, Is.EqualTo(6f));
            Assert.That(spec.MaxLag, Is.EqualTo(0.1f));

            _settings.name = "BadSteps";
            _settings.StepFrequency = 0f;
            var error = Assert.Throws<InvalidOperationException>(() => _settings.ToStepHeightSpec());
            Assert.That(error.Message, Does.StartWith("foot placement settings 'BadSteps' are invalid"));
        }

        [Test]
        public void CopyFromRejectsNull()
        {
            Assert.Throws<ArgumentNullException>(() => _settings.CopyFrom((FootPlacementSpec)null));
            Assert.Throws<ArgumentNullException>(() => _settings.CopyFrom((StairStepSpec)null));
        }
    }
}
