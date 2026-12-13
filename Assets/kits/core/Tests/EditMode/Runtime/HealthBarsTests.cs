using System;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class HealthBarsTests
    {
        private GameObject _actor;
        private GameObject _prefab;

        [SetUp]
        public void SetUp()
        {
            _actor = new GameObject("Actor");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_actor);
            if (_prefab != null)
            {
                Object.DestroyImmediate(_prefab);
            }
        }

        [Test]
        public void WithNoPrefabTheBarIsAStandInBoxOfTheDataSizeAboveTheHead()
        {
            var spec = new HealthBarSpec(0.8f, 0.08f, 0.1f, 0.25f);

            var bar = HealthBars.Create(_actor.transform, 0.9f, spec, null, null);

            Assert.That(bar.name, Is.EqualTo(HealthBars.BarName));
            Assert.That(bar.parent, Is.SameAs(_actor.transform));
            Assert.That(Vector3.Distance(bar.localPosition, new Vector3(0f, 1.15f, 0f)), Is.LessThan(1e-5f));
            var body = bar.Find(HealthBars.BodyName);
            Assert.That(body, Is.Not.Null);
            Assert.That(body.localScale, Is.EqualTo(new Vector3(0.8f, 0.08f, 0.1f)));
            Assert.That(body.GetComponent<StandInTint>().Color, Is.EqualTo(HealthBars.StandInColor));
            Assert.That(body.GetComponent<Collider>(), Is.Null);
        }

        [Test]
        public void TheStandInTakesTheGivenColorAndMaterial()
        {
            var material = new Material(Shader.Find("Hidden/InternalErrorShader"));
            try
            {
                var bar = HealthBars.Create(_actor.transform, 1f, HealthBarSpec.Default, null, Color.red, material);
                var body = bar.Find(HealthBars.BodyName);

                Assert.That(body.GetComponent<StandInTint>().Color, Is.EqualTo(Color.red));
                Assert.That(body.GetComponent<MeshRenderer>().sharedMaterial, Is.SameAs(material));
            }
            finally
            {
                Object.DestroyImmediate(material);
            }
        }

        [Test]
        public void ASetPrefabIsPutInsteadOfTheStandIn()
        {
            _prefab = new GameObject("CustomBar");
            _prefab.transform.localScale = new Vector3(2f, 1f, 1f);

            var bar = HealthBars.Create(_actor.transform, 2f, HealthBarSpec.Default, _prefab, null);
            var body = bar.Find(HealthBars.BodyName);

            Assert.That(body, Is.Not.Null);
            Assert.That(body.GetComponent<StandInTint>(), Is.Null, "a swapped-in bar is not tinted");
            Assert.That(body.localScale, Is.EqualTo(new Vector3(2f, 1f, 1f)), "the prefab keeps its own size");
            Assert.That(bar.localPosition.y, Is.EqualTo(2.35f).Within(1e-5f));
        }

        [Test]
        public void ShowingTheHealthShrinksTheBarAcross()
        {
            var bar = HealthBars.Create(_actor.transform, 1f, HealthBarSpec.Default, null, null);

            HealthBars.Show(bar, 15, 20);
            Assert.That(bar.localScale, Is.EqualTo(new Vector3(0.75f, 1f, 1f)));

            HealthBars.Show(bar, 1.5f);
            Assert.That(bar.localScale, Is.EqualTo(Vector3.one), "never longer than full");

            HealthBars.Show(bar, 3, 0);
            Assert.That(bar.localScale, Is.EqualTo(new Vector3(0f, 1f, 1f)), "no maximum reads as empty");
        }

        [Test]
        public void ABarThatFacesTheCameraGetsFaceCameraWithThatFacing()
        {
            var yAxis = HealthBars.Create(_actor.transform, 1f, new HealthBarSpec(facing: CameraFacing.YAxis), null, null);
            var match = HealthBars.Create(_actor.transform, 1f, new HealthBarSpec(facing: CameraFacing.MatchCamera), null, null);

            Assert.That(yAxis.GetComponent<FaceCamera>().Facing, Is.EqualTo(CameraFacing.YAxis));
            Assert.That(match.GetComponent<FaceCamera>().Facing, Is.EqualTo(CameraFacing.MatchCamera));
            Assert.That(yAxis.GetComponent<FaceCamera>().Camera, Is.Null, "an empty reference falls back to the main camera");
        }

        [Test]
        public void ABarThatDoesNotFaceTheCameraHasNoFaceCamera()
        {
            var bar = HealthBars.Create(_actor.transform, 1f, HealthBarSpec.Default, null, null);

            Assert.That(bar.GetComponent<FaceCamera>(), Is.Null);
        }

        [Test]
        public void TheHeightIsTheTopPlusTheGap()
        {
            Assert.That(HealthBars.Height(1.8f, new HealthBarSpec(gap: 0.3f)), Is.EqualTo(2.1f).Within(1e-5f));
        }

        [Test]
        public void RefusesAMissingActorSpecOrBar()
        {
            Assert.Throws<ArgumentNullException>(() => HealthBars.Create(null, 1f, HealthBarSpec.Default, null, null));
            Assert.Throws<ArgumentNullException>(() => HealthBars.Create(_actor.transform, 1f, null, null, null));
            Assert.Throws<ArgumentNullException>(() => HealthBars.Height(1f, null));
            Assert.Throws<ArgumentNullException>(() => HealthBars.Show(null, 0.5f));
        }
    }
}
