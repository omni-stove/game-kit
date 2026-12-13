using System;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class DistanceDetailTests
    {
        // 段の境目は 10、30 より遠いと描かない。境目を 1 越えるまで段を変えない。
        private static readonly DetailSpec _spec = new DetailSpec(new[] { 10f }, cullDistance: 30f, hysteresis: 1f, checksPerFrame: 2);

        private GameObject _root;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Piece");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
        }

        [Test]
        public void WithNoLevelsOnlyTheCullDistanceSwitchesTheRenderers()
        {
            var body = Shape("Body", _root.transform);
            var detail = _root.AddComponent<DistanceDetail>();

            Assert.That(detail.LevelCount, Is.EqualTo(1));
            Assert.That(detail.Apply(_spec, new Vector3(0f, 0f, 20f)), Is.EqualTo(new DetailStep(1, true)));
            Assert.That(body.enabled, Is.True, "the only look is drawn at every data level");

            Assert.That(detail.Apply(_spec, new Vector3(0f, 0f, 31f)), Is.EqualTo(new DetailStep(1, false)));
            Assert.That(body.enabled, Is.False);

            Assert.That(detail.Apply(_spec, new Vector3(0f, 0f, 29.5f)).Visible, Is.False, "inside the band it stays hidden");
            Assert.That(body.enabled, Is.False);

            Assert.That(detail.Apply(_spec, new Vector3(0f, 0f, 28f)), Is.EqualTo(new DetailStep(1, true)));
            Assert.That(body.enabled, Is.True);
        }

        [Test]
        public void TheLevelOfTheDistanceIsTheOnlyOneDrawn()
        {
            var near = Shape("Near", _root.transform);
            var far = Shape("Far", _root.transform);
            var detail = _root.AddComponent<DistanceDetail>();
            detail.SetLevels(new[] { near.gameObject, far.gameObject });

            Assert.That(detail.LevelCount, Is.EqualTo(2));
            Assert.That((near.enabled, far.enabled), Is.EqualTo((true, false)), "before any distance only the finest level is drawn");
            Assert.That(detail.Levels, Is.EqualTo(new[] { near.gameObject, far.gameObject }));

            detail.Apply(_spec, new Vector3(0f, 0f, 5f));
            Assert.That((near.enabled, far.enabled), Is.EqualTo((true, false)));

            detail.Apply(_spec, new Vector3(0f, 0f, 10.5f));
            Assert.That((near.enabled, far.enabled), Is.EqualTo((true, false)), "inside the band");

            detail.Apply(_spec, new Vector3(0f, 0f, 11f));
            Assert.That((near.enabled, far.enabled), Is.EqualTo((false, true)));

            detail.Apply(_spec, new Vector3(0f, 0f, 40f));
            Assert.That((near.enabled, far.enabled), Is.EqualTo((false, false)));

            detail.Apply(_spec, new Vector3(0f, 0f, 2f));
            Assert.That((near.enabled, far.enabled), Is.EqualTo((true, false)));
        }

        [Test]
        public void MoreDataLevelsThanLookLevelsShowTheCoarsestLook()
        {
            var spec = new DetailSpec(new[] { 10f, 20f });
            var near = Shape("Near", _root.transform);
            var far = Shape("Far", _root.transform);
            var detail = _root.AddComponent<DistanceDetail>();
            detail.SetLevels(new[] { near.gameObject, far.gameObject });

            Assert.That(detail.Apply(spec, new Vector3(0f, 0f, 50f)), Is.EqualTo(new DetailStep(2, true)));
            Assert.That((near.enabled, far.enabled), Is.EqualTo((false, true)));
        }

        [Test]
        public void HidingCutsChildrenAddedLaterAndRestoresOnlyWhatWasOn()
        {
            var body = Shape("Body", _root.transform);
            var off = Shape("Off", _root.transform);
            off.enabled = false;
            var detail = _root.AddComponent<DistanceDetail>();
            detail.Apply(_spec, Vector3.zero);
            var ring = Shape("Ring", _root.transform);

            detail.Show(new DetailStep(0, false));
            Assert.That((body.enabled, ring.enabled, off.enabled), Is.EqualTo((false, false, false)));

            detail.Show(new DetailStep(0, true));
            Assert.That((body.enabled, ring.enabled, off.enabled), Is.EqualTo((true, true, false)), "the renderer that was off stays off");
        }

        [Test]
        public void TheGroupChecksNoMoreThanTheLimitEachStep()
        {
            var details = new DistanceDetails(_spec);
            var pieces = new DistanceDetail[5];
            for (var i = 0; i < pieces.Length; i++)
            {
                var piece = new GameObject("Piece" + i);
                piece.transform.SetParent(_root.transform, false);
                Shape("Body", piece.transform);
                pieces[i] = piece.AddComponent<DistanceDetail>();
                details.Add(pieces[i]);
            }

            var far = new Vector3(0f, 0f, 100f);
            Assert.That(details.Step(far), Is.EqualTo(2));
            Assert.That(Hidden(pieces), Is.EqualTo(new[] { true, true, false, false, false }));

            Assert.That(details.Step(far), Is.EqualTo(2));
            Assert.That(Hidden(pieces), Is.EqualTo(new[] { true, true, true, true, false }));

            Assert.That(details.Step(far), Is.EqualTo(2));
            Assert.That(Hidden(pieces), Is.EqualTo(new[] { true, true, true, true, true }));
        }

        [Test]
        public void TheGroupDropsDestroyedPieces()
        {
            var details = new DistanceDetails(_spec);
            var gone = new GameObject("Gone").AddComponent<DistanceDetail>();
            details.Add(gone);
            details.Add(_root.AddComponent<DistanceDetail>());
            Object.DestroyImmediate(gone.gameObject);

            Assert.That(details.Step(Vector3.zero), Is.EqualTo(1));
            Assert.That(details.Count, Is.EqualTo(1));
        }

        [Test]
        public void DataThatNeverChangesWithDistanceLeavesTheLookAlone()
        {
            var body = Shape("Body", _root.transform);
            var details = new DistanceDetails(DetailSpec.Default);
            var detail = _root.AddComponent<DistanceDetail>();
            details.Add(detail);

            Assert.That(details.Step(new Vector3(0f, 0f, 1e6f)), Is.Zero);
            Assert.That(detail.Step.Known, Is.False);
            Assert.That(body.enabled, Is.True);
        }

        [Test]
        public void RefusesMissingArguments()
        {
            var detail = _root.AddComponent<DistanceDetail>();

            Assert.Throws<ArgumentNullException>(() => detail.Apply(null, Vector3.zero));
            Assert.Throws<ArgumentNullException>(() => detail.SetLevels(null));
            Assert.Throws<ArgumentException>(() => detail.Show(DetailStep.Unknown));
            Assert.Throws<ArgumentNullException>(() => new DistanceDetails(null));
            Assert.Throws<ArgumentNullException>(() => new DistanceDetails(_spec).Add(null));
        }

        private static MeshRenderer Shape(string name, Transform parent)
        {
            var shape = new GameObject(name);
            shape.transform.SetParent(parent, false);
            shape.AddComponent<MeshFilter>();
            return shape.AddComponent<MeshRenderer>();
        }

        private static bool[] Hidden(DistanceDetail[] pieces)
        {
            var hidden = new bool[pieces.Length];
            for (var i = 0; i < pieces.Length; i++)
            {
                hidden[i] = !pieces[i].GetComponentInChildren<Renderer>(true).enabled;
            }

            return hidden;
        }
    }
}
