using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class FacePartsModelTests
    {
        private const float _tolerance = 1e-5f;

        private static readonly string[] _expectedDefaultIds = { "eyes", "nose", "mouth" };

        [Test]
        public void TheOffsetFollowsTheKeysInStraightLines()
        {
            var part = new FacePartSpec(
                "mouth",
                yaw: new[] { new FaceCurveKey(90f, 0.1f, 0.02f), new FaceCurveKey(-90f, -0.1f), new FaceCurveKey(0f) });

            AssertOffset(part.OffsetAt(new FaceViewAngles(0f, 0f)), 0f, 0f);
            AssertOffset(part.OffsetAt(new FaceViewAngles(45f, 0f)), 0.05f, 0.01f);
            AssertOffset(part.OffsetAt(new FaceViewAngles(-45f, 0f)), -0.05f, 0f);

            // 端のキーより外は端の値のまま。
            AssertOffset(part.OffsetAt(new FaceViewAngles(150f, 0f)), 0.1f, 0.02f);
            AssertOffset(part.OffsetAt(new FaceViewAngles(-150f, 0f)), -0.1f, 0f);
        }

        [Test]
        public void YawAndPitchAddUp()
        {
            var part = new FacePartSpec(
                "mouth",
                yaw: new[] { new FaceCurveKey(0f), new FaceCurveKey(90f, x: 0.08f) },
                pitch: new[] { new FaceCurveKey(-60f, y: -0.03f), new FaceCurveKey(60f, y: 0.03f) });

            AssertOffset(part.OffsetAt(new FaceViewAngles(45f, 30f)), 0.04f, 0.015f);
        }

        [Test]
        public void AMirroredPartFlipsXOnTheLeft()
        {
            var part = new FacePartSpec(
                "nose",
                mirror: true,
                yaw: new[] { new FaceCurveKey(0f), new FaceCurveKey(90f, 0.04f, 0.01f) });

            AssertOffset(part.OffsetAt(new FaceViewAngles(45f, 0f)), 0.02f, 0.005f);
            AssertOffset(part.OffsetAt(new FaceViewAngles(-45f, 0f)), -0.02f, 0.005f);
            Assert.That(part.SideYaw(-30f), Is.EqualTo(30f));
            Assert.That(new FacePartSpec("nose").SideYaw(-30f), Is.EqualTo(-30f));
        }

        [Test]
        public void AMirroredPartReadsTheCellsOnBothSides()
        {
            var model = new FacePartsModel(new FacePartsSpec(0f, new[]
            {
                new FacePartSpec("mouth", mirror: true, cells: new[] { new FacePartCell(0f, 0), new FacePartCell(70f, 3) }),
            }));

            model.Step(new FaceViewAngles(80f, 0f));
            Assert.That(model.Poses[0].Cell, Is.EqualTo(3));

            model.Step(new FaceViewAngles(-80f, 0f));
            Assert.That(model.Poses[0].Cell, Is.EqualTo(3));

            model.Step(new FaceViewAngles(-20f, 0f));
            Assert.That(model.Poses[0].Cell, Is.EqualTo(0));
        }

        [Test]
        public void TheCellHoldsWithinTheHysteresis()
        {
            var model = new FacePartsModel(new FacePartsSpec(5f, new[]
            {
                new FacePartSpec("eyes", cells: new[] { new FacePartCell(-180f, 0), new FacePartCell(45f, 1), new FacePartCell(90f, 2) }),
            }));

            Assert.That(CellAfter(model, 44f), Is.EqualTo(0));
            Assert.That(CellAfter(model, 49f), Is.EqualTo(0));
            Assert.That(CellAfter(model, 50f), Is.EqualTo(1));

            // 境目の手前へ戻っても、幅の中なら替わったコマに留まる。
            Assert.That(CellAfter(model, 41f), Is.EqualTo(1));
            Assert.That(CellAfter(model, 40f), Is.EqualTo(1));
            Assert.That(CellAfter(model, 39.9f), Is.EqualTo(0));

            // 幅を超えて飛べば、間のコマを飛ばしてそこのコマに替わる。
            Assert.That(CellAfter(model, 120f), Is.EqualTo(2));
        }

        [Test]
        public void ResetPicksTheCellAgainWithoutHysteresis()
        {
            var model = new FacePartsModel(new FacePartsSpec(10f, new[]
            {
                new FacePartSpec("eyes", cells: new[] { new FacePartCell(0f, 0), new FacePartCell(45f, 1) }),
            }));

            Assert.That(CellAfter(model, 60f), Is.EqualTo(1));
            Assert.That(CellAfter(model, 40f), Is.EqualTo(1));

            model.Reset();
            Assert.That(model.View, Is.EqualTo(FaceViewAngles.Front));
            Assert.That(model.Poses[0].Cell, Is.EqualTo(0));
            Assert.That(CellAfter(model, 40f), Is.EqualTo(0));

            // 正面のコマに留まろうとせず、幅の中 (50 度) でもその角度のコマを選ぶ。
            model.Reset();
            Assert.That(CellAfter(model, 50f), Is.EqualTo(1));
        }

        [Test]
        public void BeforeTheFirstCellIsTheFirstCellAndNoCellsIsZero()
        {
            var model = new FacePartsModel(new FacePartsSpec(0f, new[]
            {
                new FacePartSpec("brows", cells: new[] { new FacePartCell(10f, 4) }),
                new FacePartSpec("cheeks"),
            }));

            model.Step(new FaceViewAngles(-90f, 0f));

            Assert.That(model.Poses[0].Cell, Is.EqualTo(4));
            Assert.That(model.Poses[1].Cell, Is.EqualTo(0));
            AssertOffset(model.Poses[1].Offset, 0f, 0f);
        }

        [Test]
        public void PosesAreFoundById()
        {
            var model = new FacePartsModel(FacePartsSpec.Default);
            model.Step(new FaceViewAngles(90f, 0f));

            Assert.That(model.TryFind("mouth", out var mouth), Is.True);
            Assert.That(mouth.Id, Is.EqualTo("mouth"));
            AssertOffset(mouth.Offset, 0.06f, 0f);
            Assert.That(mouth.Cell, Is.EqualTo(1));

            Assert.That(model.TryFind("missing", out _), Is.False);
            Assert.That(model.TryFind(null, out _), Is.False);
        }

        [Test]
        public void TheDefaultsSlideTheNoseAndMouthAndSwapToProfile()
        {
            var spec = FacePartsSpec.Default;
            Assert.That(spec.CellHysteresis, Is.EqualTo(4f));
            Assert.That(IdsOf(spec), Is.EqualTo(_expectedDefaultIds));

            var model = new FacePartsModel(spec);
            model.Step(new FaceViewAngles(-60f, 30f));
            model.TryFind("eyes", out var eyes);
            model.TryFind("nose", out var nose);
            model.TryFind("mouth", out var mouth);

            AssertOffset(eyes.Offset, 0f, 0.005f);
            AssertOffset(nose.Offset, -0.04f * 60f / 90f, 0f);
            Assert.That(nose.Cell, Is.EqualTo(1));
            AssertOffset(mouth.Offset, -0.04f, 0.01f);
            Assert.That(mouth.Cell, Is.EqualTo(0));
        }

        [Test]
        public void TheSpecRefusesBadValues()
        {
            Assert.Throws<ArgumentException>(() => new FacePartSpec(" "));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FaceCurveKey(181f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FaceCurveKey(0f, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FaceCurveKey(0f, y: float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FacePartCell(-181f, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FacePartCell(0f, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FacePartsSpec(-1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FacePartsSpec(float.NaN));

            // mirror のパーツは左を右から作るので、左の角度を書かせない。
            Assert.Throws<ArgumentOutOfRangeException>(() => new FacePartSpec("a", mirror: true, yaw: new[] { new FaceCurveKey(-10f) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FacePartSpec("a", mirror: true, cells: new[] { new FacePartCell(-10f, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FacePartSpec("a", pitch: new[] { new FaceCurveKey(100f) }));

            Assert.Throws<ArgumentException>(() => new FacePartSpec("a", yaw: new[] { new FaceCurveKey(10f), new FaceCurveKey(10f, 1f) }));
            Assert.Throws<ArgumentException>(() => new FacePartSpec("a", cells: new[] { new FacePartCell(10f, 0), new FacePartCell(10f, 1) }));
            Assert.Throws<ArgumentException>(() => new FacePartSpec("a", yaw: new FaceCurveKey[] { null }));
            Assert.Throws<ArgumentException>(() => new FacePartsSpec(parts: new[] { new FacePartSpec("a"), new FacePartSpec("a") }));
            Assert.Throws<ArgumentNullException>(() => new FacePartsModel(null));
        }

        private static int CellAfter(FacePartsModel model, float yaw)
        {
            model.Step(new FaceViewAngles(yaw, 0f));
            return model.Poses[0].Cell;
        }

        private static void AssertOffset(Vector2 actual, float x, float y)
        {
            Assert.That(actual.X, Is.EqualTo(x).Within(_tolerance));
            Assert.That(actual.Y, Is.EqualTo(y).Within(_tolerance));
        }

        private static string[] IdsOf(FacePartsSpec spec)
        {
            var ids = new string[spec.Parts.Count];
            for (var i = 0; i < ids.Length; i++)
            {
                ids[i] = spec.Parts[i].Id;
            }

            return ids;
        }
    }
}
