using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class OverheadCameraJsonTests
    {
        private const string _source = "overhead-camera.json";

        private static readonly string[] _expectedItemNames =
            { "panSpeed", "edgePanPixels", "rotateSpeed", "zoomStep", "minDistance", "maxDistance", "startDistance", "pitch", "boundsMargin" };

        [Test]
        public void TheItemNamesAndThePathAreFixed()
        {
            Assert.That(OverheadCameraJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(OverheadCameraJson.ResourcePath, Is.EqualTo("Tuning/overhead-camera"));
        }

        [Test]
        public void TheDefaultsAreTheShippedRtsCamera()
        {
            var spec = OverheadCameraSpec.Default;

            Assert.That(spec.PanSpeed, Is.EqualTo(14f));
            Assert.That(spec.EdgePanPixels, Is.EqualTo(8f));
            Assert.That(spec.RotateSpeed, Is.EqualTo(90f));
            Assert.That(spec.ZoomStep, Is.EqualTo(2f));
            Assert.That(spec.MinDistance, Is.EqualTo(8f));
            Assert.That(spec.MaxDistance, Is.EqualTo(36f));
            Assert.That(spec.StartDistance, Is.EqualTo(18f));
            Assert.That(spec.Pitch, Is.EqualTo(55f));
            Assert.That(spec.BoundsMargin, Is.EqualTo(2f));
        }

        [Test]
        public void ReadsEveryItem()
        {
            var spec = OverheadCameraJson.Parse(
                "{\"panSpeed\": 20, \"edgePanPixels\": 0, \"rotateSpeed\": 45, \"zoomStep\": 1.5, \"minDistance\": 5,"
                + " \"maxDistance\": 50, \"startDistance\": 25, \"pitch\": 90, \"boundsMargin\": 0}",
                _source);

            Assert.That(spec.PanSpeed, Is.EqualTo(20f));
            Assert.That(spec.EdgePanPixels, Is.EqualTo(0f));
            Assert.That(spec.RotateSpeed, Is.EqualTo(45f));
            Assert.That(spec.ZoomStep, Is.EqualTo(1.5f));
            Assert.That(spec.MinDistance, Is.EqualTo(5f));
            Assert.That(spec.MaxDistance, Is.EqualTo(50f));
            Assert.That(spec.StartDistance, Is.EqualTo(25f));
            Assert.That(spec.Pitch, Is.EqualTo(90f));
            Assert.That(spec.BoundsMargin, Is.EqualTo(0f));
        }

        [Test]
        public void LeftOutItemsAreTheDefaults()
        {
            var spec = OverheadCameraJson.Parse("{\"panSpeed\": 3}", _source);

            Assert.That(spec.PanSpeed, Is.EqualTo(3f));
            Assert.That(spec.RotateSpeed, Is.EqualTo(OverheadCameraSpec.DefaultRotateSpeed));
            Assert.That(spec.StartDistance, Is.EqualTo(OverheadCameraSpec.DefaultStartDistance));
        }

        [TestCase("{\"panSpeed\": -1}", "panSpeed")]
        [TestCase("{\"minDistance\": 0}", "minDistance")]
        [TestCase("{\"minDistance\": 20, \"maxDistance\": 10, \"startDistance\": 15}", "maxDistance")]
        [TestCase("{\"startDistance\": 40}", "startDistance")]
        [TestCase("{\"pitch\": 0}", "pitch")]
        [TestCase("{\"pitch\": 91}", "pitch")]
        [TestCase("{\"boundsMargin\": -2}", "boundsMargin")]
        [TestCase("{\"zoomSpeed\": 2}", "zoomSpeed")]
        public void RejectsValuesOutOfRangeAndUnknownItems(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => OverheadCameraJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
        }

        [Test]
        public void TheSpecRejectsAStartOutsideTheZoomRange()
        {
            var e = Assert.Throws<ArgumentOutOfRangeException>(() => new OverheadCameraSpec(minDistance: 10f, maxDistance: 20f, startDistance: 5f));

            Assert.That(e.ParamName, Is.EqualTo("startDistance"));
        }
    }
}
