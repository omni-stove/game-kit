using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Universal.Tests
{
    public sealed class RadialBlurVolumeTests
    {
        private RadialBlurVolume _volume;

        [SetUp]
        public void SetUp()
        {
            _volume = ScriptableObject.CreateInstance<RadialBlurVolume>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_volume);
        }

        [Test]
        public void ItIsOffByDefault()
        {
            Assert.That(_volume.intensity.value, Is.EqualTo(0f));
            Assert.That(_volume.center.value, Is.EqualTo(new Vector2(0.5f, 0.5f)));
            Assert.That(_volume.sampleCount.value, Is.EqualTo(12));
            Assert.That(_volume.IsActive(), Is.False);
            Assert.That(RadialBlurFeature.IsActive(_volume), Is.False);
        }

        [Test]
        public void AnIntensityAboveZeroTurnsItOnAndZeroTurnsItOff()
        {
            _volume.intensity.value = 0.5f;
            Assert.That(_volume.IsActive(), Is.True);
            Assert.That(RadialBlurFeature.IsActive(_volume), Is.True);

            _volume.intensity.value = 0f;
            Assert.That(_volume.IsActive(), Is.False);
            Assert.That(RadialBlurFeature.IsActive(_volume), Is.False);
        }

        [Test]
        public void ADisabledComponentIsOffWhateverTheIntensity()
        {
            _volume.intensity.value = 1f;
            _volume.active = false;

            Assert.That(RadialBlurFeature.IsActive(_volume), Is.False);
        }

        [Test]
        public void NoVolumeIsOff()
        {
            Assert.That(RadialBlurFeature.IsActive(null), Is.False);
        }

        [Test]
        public void TheIntensityStaysWithinZeroAndOne()
        {
            _volume.intensity.value = 1.5f;
            Assert.That(_volume.intensity.value, Is.EqualTo(1f));

            _volume.intensity.value = -0.5f;
            Assert.That(_volume.intensity.value, Is.EqualTo(0f));
        }

        [Test]
        public void TheCenterStaysOnTheScreen()
        {
            _volume.center.value = new Vector2(-0.25f, 1.75f);
            Assert.That(_volume.center.value, Is.EqualTo(new Vector2(0f, 1f)));

            _volume.center.value = new Vector2(0.2f, 0.8f);
            Assert.That(_volume.center.value, Is.EqualTo(new Vector2(0.2f, 0.8f)));
        }

        [Test]
        public void TheSampleCountStaysWithinItsRange()
        {
            _volume.sampleCount.value = 0;
            Assert.That(_volume.sampleCount.value, Is.EqualTo(RadialBlurVolume.MinSampleCount));

            _volume.sampleCount.value = 1000;
            Assert.That(_volume.sampleCount.value, Is.EqualTo(RadialBlurVolume.MaxSampleCount));
            Assert.That(RadialBlurVolume.MinSampleCount, Is.EqualTo(2));
            Assert.That(RadialBlurVolume.MaxSampleCount, Is.EqualTo(64));
        }

        [Test]
        public void TheShaderParametersScaleTheLengthByTheIntensity()
        {
            _volume.intensity.value = 0.5f;
            _volume.center.value = new Vector2(0.25f, 0.75f);
            _volume.sampleCount.value = 16;

            var parameters = RadialBlurFeature.Parameters(_volume, 0.4f);

            Assert.That(parameters.x, Is.EqualTo(0.25f));
            Assert.That(parameters.y, Is.EqualTo(0.75f));
            Assert.That(parameters.z, Is.EqualTo(0.2f).Within(1e-6f));
            Assert.That(parameters.w, Is.EqualTo(16f));
        }

        [Test]
        public void TheShaderParametersKeepAStoredValueOutOfRangeWithinIt()
        {
            _volume.intensity.value = 1f;
            _volume.center.min = new Vector2(-1f, -1f);
            _volume.center.max = new Vector2(2f, 2f);
            _volume.center.value = new Vector2(-1f, 2f);

            var parameters = RadialBlurFeature.Parameters(_volume, -1f);

            Assert.That(parameters.x, Is.EqualTo(0f));
            Assert.That(parameters.y, Is.EqualTo(1f));
            Assert.That(parameters.z, Is.EqualTo(0f));
        }
    }
}
