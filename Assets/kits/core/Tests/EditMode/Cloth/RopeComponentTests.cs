using System;
using System.Collections.Generic;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Cloth.Tests
{
    public sealed class RopeComponentTests
    {
        private const float Step = 1f / 60f;
        private const int Segments = 16;
        private const int Middle = Segments / 2;
        private const float EndTolerance = 1e-4f;

        private readonly List<Object> _created = new List<Object>();
        private readonly List<Rope> _ropes = new List<Rope>();
        private Vector3 _gravityBefore;

        [SetUp]
        public void SetUp()
        {
            _gravityBefore = Physics.gravity;
            Physics.gravity = new Vector3(0f, -9.81f, 0f);
        }

        // EditMode では OnDisable が呼ばれないので、NativeArray を残さないよう Hide で手放してから壊す。
        [TearDown]
        public void TearDown()
        {
            Physics.gravity = _gravityBefore;
            foreach (var rope in _ropes)
            {
                if (rope != null)
                {
                    rope.Hide();
                }
            }

            _ropes.Clear();
            foreach (var created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
        }

        [Test]
        public void AHorizontalRopeSagsInTheMiddleAndKeepsItsEnds()
        {
            var rope = NewRope(Setting());
            var start = new Vector3(-1f, 2f, 0f);
            var end = new Vector3(1f, 2f, 0f);
            rope.Show(start, end);

            Run(rope, 30);

            var line = rope.Line;
            Assert.That(line.enabled, Is.True);
            Assert.That(line.useWorldSpace, Is.True);
            Assert.That(line.positionCount, Is.EqualTo(Segments + 1));
            AssertNear(line.GetPosition(0), start, EndTolerance);
            AssertNear(line.GetPosition(Segments), end, EndTolerance);

            // 両端 2 m・たるみ 1.05 倍の縄は、放物線で見積もると中央が約 0.27 m 垂れる。
            Assert.That(line.GetPosition(Middle).y, Is.LessThan(2f - 0.1f));
            Assert.That(line.GetPosition(Middle).y, Is.LessThan(line.GetPosition(Middle / 2).y));
        }

        [Test]
        public void TheEndsFollowTheirTransforms()
        {
            var rope = NewRope(Setting());
            var start = NewObject("Start").transform;
            var end = NewObject("End").transform;
            start.position = new Vector3(0f, 1f, 0f);
            end.position = new Vector3(2f, 1f, 0f);
            rope.Show(start, end);
            Run(rope, 5);

            end.position = new Vector3(2.1f, 1.2f, 0.1f);
            Run(rope, 1);

            AssertNear(rope.Line.GetPosition(0), start.position, EndTolerance);
            AssertNear(rope.Line.GetPosition(Segments), end.position, EndTolerance);
        }

        [Test]
        public void ARopeIsRebuiltWhenItsLengthChangesALot()
        {
            var setting = Setting();
            setting.Spec.RebuildRatio = 0.2f;
            var rope = NewRope(setting);
            rope.Show(Vector3.zero, new Vector3(2f, 0f, 0f));
            Run(rope, 1);
            var first = rope.Solver;

            Assert.That(rope.CookedEndDistance, Is.EqualTo(2f).Within(EndTolerance));

            // 2 m から 2.2 m は割合 0.2 の内なので、同じソルバーで節を伸ばす。
            rope.Show(Vector3.zero, new Vector3(2.2f, 0f, 0f));
            Run(rope, 1);

            Assert.That(rope.Solver, Is.SameAs(first));
            Assert.That(rope.CookedEndDistance, Is.EqualTo(2f).Within(EndTolerance));

            rope.Show(Vector3.zero, new Vector3(4f, 0f, 0f));
            Run(rope, 1);

            Assert.That(rope.Solver, Is.Not.SameAs(first));
            Assert.That(rope.CookedEndDistance, Is.EqualTo(4f).Within(EndTolerance));
            Assert.That(rope.IsBuilt, Is.True);
            Assert.Throws<ObjectDisposedException>(() => first.TryCopyPositions(default));
            AssertNear(rope.Line.GetPosition(Segments), new Vector3(4f, 0f, 0f), EndTolerance);
        }

        [Test]
        public void ChangingTheSegmentsRebuildsTheRope()
        {
            var setting = Setting();
            var rope = NewRope(setting);
            rope.Show(Vector3.zero, Vector3.right);
            Run(rope, 1);

            setting.Spec.Segments = 4;
            Run(rope, 1);

            Assert.That(rope.Solver.ParticleCount, Is.EqualTo(5));
            Assert.That(rope.Line.positionCount, Is.EqualTo(5));
        }

        [Test]
        public void HideClearsTheLineAndDisposesTheSolver()
        {
            var rope = NewRope(Setting());
            rope.Show(Vector3.zero, Vector3.right);
            Run(rope, 2);
            var solver = rope.Solver;

            rope.Hide();

            Assert.That(rope.IsShown, Is.False);
            Assert.That(rope.Line.enabled, Is.False);
            Assert.That(rope.IsBuilt, Is.False);
            Assert.That(rope.Solver, Is.Null);
            Assert.Throws<ObjectDisposedException>(() => solver.TryCopyPositions(default));

            Run(rope, 1);

            Assert.That(rope.Line.enabled, Is.False);
            Assert.That(rope.IsBuilt, Is.False);

            rope.Show(Vector3.zero, Vector3.right);
            Run(rope, 1);

            Assert.That(rope.Line.enabled, Is.True);
            Assert.That(rope.IsBuilt, Is.True);
        }

        [Test]
        public void ARopeWithoutAMaterialDrawsWithTheStandIn()
        {
            var setting = Setting();
            Assert.That(setting.LineMaterial, Is.Null);
            var rope = NewRope(setting);
            rope.Show(Vector3.zero, Vector3.right);

            Run(rope, 1);

            Assert.That(rope.Line.enabled, Is.True);
            Assert.That(rope.Line.sharedMaterial, Is.Not.Null);
            Assert.That(rope.Line.sharedMaterial, Is.SameAs(StandInShapes.FallbackMaterial()));
            Assert.That(rope.Line.startWidth, Is.EqualTo(RopeSpec.DefaultThickness).Within(EndTolerance));
        }

        [Test]
        public void ARopeDrawsWithTheMaterialOfItsSetting()
        {
            var setting = Setting();
            var material = new Material(Shader.Find("Hidden/Internal-Colored"));
            _created.Add(material);
            setting.LineMaterial = material;
            var rope = NewRope(setting);
            rope.Show(Vector3.zero, Vector3.right);

            Run(rope, 1);

            Assert.That(rope.Line.sharedMaterial, Is.SameAs(material));
        }

        [Test]
        public void AColliderHoldsTheRopeUp()
        {
            var rope = NewRope(Setting());
            var sphere = NewObject("Sphere").AddComponent<ClothCollider>();
            sphere.transform.position = new Vector3(0f, -0.3f, 0f);
            sphere.Kind = ClothColliderKind.Sphere;
            sphere.Radius = 0.2f;
            rope.SetColliders(new[] { sphere });
            rope.Show(new Vector3(-1f, 0f, 0f), new Vector3(1f, 0f, 0f));

            Run(rope, 60);

            // 球の上端 -0.1 m に縄の半径 0.01 m を足した高さより下へは入らない。
            Assert.That(rope.Line.GetPosition(Middle).y, Is.GreaterThan(-0.1f + 0.01f - 1e-3f));
        }

        [Test]
        public void CoincidingEndsStillDraw()
        {
            var rope = NewRope(Setting());
            rope.Show(Vector3.one, Vector3.one);

            Run(rope, 1);

            Assert.That(rope.IsBuilt, Is.True);
            Assert.That(rope.CookedEndDistance, Is.EqualTo(Rope.MinCookDistance));
            Assert.That(rope.Line.enabled, Is.True);
        }

        [Test]
        public void ARopeWithoutEndsDrawsNothing()
        {
            var rope = NewRope(Setting());

            Run(rope, 1);

            Assert.That(rope.IsBuilt, Is.False);
            Assert.That(rope.Line.enabled, Is.False);
        }

        [Test]
        public void ARopeWithoutASettingRefusesToStep()
        {
            var rope = NewRope(null);
            rope.Show(Vector3.zero, Vector3.right);

            Assert.Throws<InvalidOperationException>(() => rope.Tick(Step));
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            var rope = NewRope(Setting());

            Assert.Throws<ArgumentOutOfRangeException>(() => rope.Show(new Vector3(float.NaN, 0f, 0f), Vector3.zero));
            Assert.Throws<ArgumentNullException>(() => rope.Show(null, NewObject("End").transform));
            Assert.Throws<ArgumentNullException>(() => rope.SetColliders(null));
            Assert.Throws<ArgumentException>(() => rope.SetColliders(new ClothCollider[] { null }));
            Assert.Throws<ArgumentOutOfRangeException>(() => rope.Tick(-1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => rope.Tick(float.NaN));
        }

        private static void Run(Rope rope, int frames)
        {
            for (var i = 0; i < frames; i++)
            {
                rope.Tick(Step);
            }
        }

        private static void AssertNear(Vector3 actual, Vector3 expected, float tolerance)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(tolerance), $"expected {expected} but got {actual}");
        }

        private RopeSetting Setting()
        {
            var setting = ScriptableObject.CreateInstance<RopeSetting>();
            _created.Add(setting);
            return setting;
        }

        private Rope NewRope(RopeSetting setting)
        {
            var rope = NewObject("Rope").AddComponent<Rope>();
            rope.Setting = setting;
            _ropes.Add(rope);
            return rope;
        }

        private GameObject NewObject(string name)
        {
            var go = new GameObject(name);
            _created.Add(go);
            return go;
        }
    }
}
