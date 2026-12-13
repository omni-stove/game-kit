using System.Collections.Generic;
using GameKit.Cloth.Tests;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Cloth.Editor.Tests
{
    // 平らな布を GeometryImage で焼き、DCT で圧縮し、ClothBakedPlayer で流すまでを通して、どの段でも位置が許容誤差の内に収まるかを見る。
    public sealed class ClothBakedEndToEndTests
    {
        private const string PartId = "plane";
        private const int Columns = ClothTestMeshes.DefaultPlaneColumns;
        private const float FrameRate = 30f;
        private const float Duration = 1f;
        private const float LooseShapeCompliance = 1f;
        private const float ToleranceMillimeters = 5f;
        private const float ToleranceMeters = ToleranceMillimeters * 0.001f;

        private readonly List<Object> _created = new List<Object>();
        private readonly List<Vector3[]> _deformed = new List<Vector3[]>();
        private ClothTestRig _rig;
        private ClothDeformer _deformer;
        private ClothBakeSpec _spec;
        private ClothBakeResult _baked;
        private ClothDctCompression _compression;
        private ClothBakedPlayer _raw;
        private ClothBakedPlayer _compressed;

        [SetUp]
        public void SetUp()
        {
            var mesh = ClothTestMeshes.CreatePlane();
            _rig = ClothTestMeshes.CreateRig(mesh);
            // 縦に垂れた布は重力で伸びるだけなので、横に寝かせて上の辺だけを留め、落ちる向きに揺らす。
            _rig.Root.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            var pins = new float[mesh.vertexCount];
            for (var vertex = 0; vertex < pins.Length; vertex++)
            {
                pins[vertex] = vertex / (Columns + 1) == 0 ? ClothPart.FixedWeight : ClothPart.FreeWeight;
            }

            var part = new ClothPart(PartId);
            part.SetPinWeights(pins);
            part.Motion.ShapeCompliance = LooseShapeCompliance;
            var setting = Track(ScriptableObject.CreateInstance<ClothSetting>());
            setting.Mesh = mesh;
            setting.SetParts(new[] { part });
            ClothCooker.Cook(setting);

            _deformer = _rig.Root.AddComponent<ClothDeformer>();
            _deformer.Setting = setting;
            _spec = new ClothBakeSpec
            {
                FrameRate = FrameRate,
                Duration = Duration,
                ToleranceMillimeters = ToleranceMillimeters,
                TexelLayout = ClothTexelLayoutKind.GeometryImage,
            };

            _baked = ClothBaker.Bake(_deformer, _spec, (frame, deformed) => _deformed.Add(deformed.vertices));
            _compression = ClothDctCompressor.Compress(_baked.Clip, ClothBakedPositionReader.Read(_baked.Clip), _spec);
            Track(_compression.Clip);

            _raw = Player("raw");
            _raw.Clip = _baked.Clip;
            _compressed = Player("compressed");
            _compressed.CompressedClip = _compression.Clip;
            Assert.That(_raw.Play(), Is.True);
            Assert.That(_compressed.Play(), Is.True);
            _raw.Stop();
            _compressed.Stop();
        }

        [TearDown]
        public void TearDown()
        {
            // 編集中は OnDestroy が呼ばれないので、再生の複製とソルバーの NativeArray をここで手放す。
            if (_raw != null)
            {
                _raw.Deactivate();
            }

            if (_compressed != null)
            {
                _compressed.Deactivate();
            }

            if (_deformer != null)
            {
                _deformer.Deactivate();
            }

            _baked?.Dispose();
            _baked = null;
            _rig?.Dispose();
            _rig = null;
            foreach (var created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
            _deformed.Clear();
        }

        [Test]
        public void TheClipsAreBakedOnTheGeometryImageAndCompressed()
        {
            var placement = new ClothGeometryImageLayout().Place(_rig.Mesh);

            Assert.That(_baked.Clip.FrameCount, Is.EqualTo(_spec.FrameCount));
            Assert.That(_deformed, Has.Count.EqualTo(_spec.FrameCount));
            Assert.That(_baked.Clip.Texels, Is.EqualTo(placement.Texels));
            Assert.That(_compression.Clip.Texels, Is.EqualTo(placement.Texels));
            Assert.That(_compression.WithinTolerance, Is.True, _compression.Describe("raw", "compressed"));
            Assert.That(_compression.Ratio, Is.GreaterThan(1d));
            Assert.That(_raw.IsCompressed, Is.False);
            Assert.That(_compressed.IsCompressed, Is.True);
        }

        [Test]
        public void BothPlayersStayWithinTheToleranceOfTheDeformedMeshOnEveryFrame()
        {
            var raw = new List<Vector3>();
            var compressed = new List<Vector3>();
            for (var frame = 0; frame < _deformed.Count; frame++)
            {
                var time = frame / (double)FrameRate;
                _raw.PlaybackTime = time;
                _compressed.PlaybackTime = time;
                _raw.ReadPositions(raw);
                _compressed.ReadPositions(compressed);

                var expected = _deformed[frame];
                Assert.That(raw, Has.Count.EqualTo(expected.Length));
                Assert.That(compressed, Has.Count.EqualTo(expected.Length));
                for (var v = 0; v < expected.Length; v++)
                {
                    Assert.That(Vector3.Distance(raw[v], expected[v]), Is.LessThanOrEqualTo(ToleranceMeters), $"raw frame {frame} vertex {v}");
                    Assert.That(Vector3.Distance(compressed[v], expected[v]), Is.LessThanOrEqualTo(ToleranceMeters), $"compressed frame {frame} vertex {v}");
                }
            }
        }

        [Test]
        public void TheRawAndTheCompressedClipAgreeAtTheSameTime()
        {
            var raw = new List<Vector3>();
            var compressed = new List<Vector3>();
            // フレームちょうどの時刻に加え、フレームの間と、ループで最後から始めへ戻る間も見る。
            var duration = _baked.Clip.Duration(true);
            foreach (var time in new[] { 0d, 0.5d / FrameRate, 0.25d, 0.51d, Duration, duration - 0.5d / FrameRate, duration + 0.1d })
            {
                _raw.PlaybackTime = time;
                _compressed.PlaybackTime = time;

                Assert.That(_compressed.CurrentFrame, Is.EqualTo(_raw.CurrentFrame), $"time {time}");
                _raw.ReadPositions(raw);
                _compressed.ReadPositions(compressed);
                for (var v = 0; v < raw.Count; v++)
                {
                    Assert.That(Vector3.Distance(raw[v], compressed[v]), Is.LessThanOrEqualTo(ToleranceMeters), $"time {time} vertex {v}");
                }
            }
        }

        private ClothBakedPlayer Player(string name)
        {
            var gameObject = Track(new GameObject(name));
            var player = gameObject.AddComponent<ClothBakedPlayer>();
            player.PlayOnEnable = false;
            return player;
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}
