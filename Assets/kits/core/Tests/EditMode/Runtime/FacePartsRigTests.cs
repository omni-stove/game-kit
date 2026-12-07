using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Utils;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    // Edit Mode では LateUpdate が走らないので、FacePartsRig.Tick を直接呼ぶ。core には Resources/Tuning/face-parts を置かない前提で既定値を確かめる。
    public sealed class FacePartsRigTests
    {
        private const float _tolerance = 1e-4f;
        private const string _missing = "[FaceParts] no tuning JSON in the field or at Resources/Tuning/face-parts; using the built-in defaults";
        private const string _defaultsLoaded = "[FaceParts] tuning=built-in defaults parts=3";

        private const string _tuningJson =
            "{\"cellHysteresis\": 0, \"parts\": ["
            + "{\"id\": \"mouth\", \"mirror\": true, \"yaw\": [{\"angle\": 0}, {\"angle\": 90, \"x\": 0.1}],"
            + " \"cells\": [{\"from\": 0, \"cell\": 0}, {\"from\": 60, \"cell\": 2}]},"
            + "{\"id\": \"eyes\", \"pitch\": [{\"angle\": -90, \"y\": -0.2}, {\"angle\": 90, \"y\": 0.2}]}]}";

        private static readonly int _paramsId = Shader.PropertyToID(FacePartsRig.ParamsProperty);

        private readonly List<Object> _created = new List<Object>();

        private FacePartsRig _rig;
        private Camera _camera;
        private Transform _head;

        [SetUp]
        public void SetUp()
        {
            _head = Create("Head").transform;
            _rig = _head.gameObject.AddComponent<FacePartsRig>();
            _camera = Create("FaceCamera").AddComponent<Camera>();
            _rig.TargetCamera = _camera;
        }

        [TearDown]
        public void TearDown()
        {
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
        public void WithoutDataTheRigRunsOnTheDefaults()
        {
            LogAssert.Expect(LogType.Warning, _missing);
            LogAssert.Expect(LogType.Log, _defaultsLoaded);
            var mouth = Part("mouth");

            // 既定の口は真横で頬へ 0.06 寄り、横顔のコマ (1) に替わる。
            _camera.transform.position = new Vector3(5f, 0f, 0f);
            _rig.Tick();

            AssertParams(Read(mouth), 0.06f, 0f, 1f);
            Assert.That(_rig.Source, Is.EqualTo(FacePartsRig.DefaultsSource));

            // 読み直しても、data が無いという警告は 2 度目を出さない。
            LogAssert.Expect(LogType.Log, _defaultsLoaded);
            _rig.Tuning = null;
            Assert.That(_rig.Model.Spec.Parts.Count, Is.EqualTo(3));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void TheFieldJsonDrivesEachPartById()
        {
            LogAssert.Expect(LogType.Log, "[FaceParts] tuning='FaceTuning' parts=2");
            _rig.Tuning = Json("FaceTuning", _tuningJson);
            var mouth = Part("mouth");
            var eyes = Part("eyes");

            // 顔の左 (-X) の斜め上 45 度。mirror の口は X の符号を反し、eyes は上下だけ動く。
            _camera.transform.position = new Vector3(-3f, Mathf.Sqrt(18f), 3f);
            _rig.Tick();

            AssertParams(Read(mouth), -0.05f, 0f, 0f);
            AssertParams(Read(eyes), 0f, 0.1f, 0f);

            _camera.transform.position = new Vector3(-5f, 0f, -0.5f);
            _rig.Tick();

            Assert.That(Read(mouth).z, Is.EqualTo(2f));
            Assert.That(Read(mouth).x, Is.EqualTo(-0.1f).Within(_tolerance));
        }

        [Test]
        public void TheFaceAxesFollowTheBone()
        {
            LogAssert.Expect(LogType.Log, "[FaceParts] tuning='FaceTuning' parts=2");
            _rig.Tuning = Json("FaceTuning", _tuningJson);
            var mouth = Part("mouth");

            // Blender の骨のように Y が顔の前、-Z が上の骨を、右 (+X) へ向けた形。
            _rig.SetFaceAxes(Vector3.up, Vector3.back);
            _head.rotation = Quaternion.LookRotation(Vector3.down, Vector3.right);
            Assert.That(_head.TransformDirection(Vector3.up), Is.EqualTo(Vector3.right).Using(Vector3EqualityComparer.Instance));

            // 顔の正面 (+X) にカメラを置くと正面のまま、元の +Z は顔の左になる。
            _camera.transform.position = new Vector3(4f, 0f, 0f);
            _rig.Tick();
            AssertParams(Read(mouth), 0f, 0f, 0f);

            _camera.transform.position = new Vector3(0f, 0f, 4f);
            _rig.Tick();
            AssertParams(Read(mouth), -0.1f, 0f, 2f);

            Assert.Throws<System.ArgumentException>(() => _rig.SetFaceAxes(Vector3.up, Vector3.up));
            Assert.Throws<System.ArgumentException>(() => _rig.SetFaceAxes(Vector3.zero, Vector3.up));
        }

        [Test]
        public void OneMaterialSlotIsWrittenAlone()
        {
            LogAssert.Expect(LogType.Log, "[FaceParts] tuning='FaceTuning' parts=2");
            _rig.Tuning = Json("FaceTuning", _tuningJson);
            var renderer = Create("FaceMesh").AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { Track(NewMaterial()), Track(NewMaterial()) };
            _rig.Bind(new FacePartBinding("mouth", renderer, 1));

            _camera.transform.position = new Vector3(5f, 0f, 0f);
            _rig.Tick();

            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block, 1);
            AssertParams(block.GetVector(_paramsId), 0.1f, 0f, 2f);
            renderer.GetPropertyBlock(block, 0);
            Assert.That(block.GetVector(_paramsId), Is.EqualTo(Vector4.zero));
        }

        [Test]
        public void AnUnknownPartIsWarnedOnceAndLeftAlone()
        {
            LogAssert.Expect(LogType.Log, "[FaceParts] tuning='FaceTuning' parts=2");
            _rig.Tuning = Json("FaceTuning", _tuningJson);
            var brows = Part("brows");
            LogAssert.Expect(LogType.Warning, "[FaceParts] no part 'brows' in 'FaceTuning'; its renderer is left as it is");

            _camera.transform.position = new Vector3(5f, 0f, 0f);
            _rig.Tick();
            _rig.Tick();

            Assert.That(Read(brows), Is.EqualTo(Vector4.zero));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void BrokenJsonFallsBackToTheDefaults()
        {
            LogAssert.Expect(LogType.Error, new Regex(@"^\[FaceParts\] .*; using the built-in defaults$"));
            LogAssert.Expect(LogType.Log, _defaultsLoaded);
            _rig.Tuning = Json("Broken", "{\"parts\": [{\"id\": \"a\", \"yaw\": [{\"x\": 1}]}]}");

            Assert.That(_rig.Model.Spec.Parts.Count, Is.EqualTo(FacePartsSpec.Default.Parts.Count));
            Assert.That(_rig.Source, Is.EqualTo(FacePartsRig.DefaultsSource));
        }

        [Test]
        public void CutPicksTheCellAgain()
        {
            LogAssert.Expect(LogType.Log, "[FaceParts] tuning='Sticky' parts=1");
            _rig.Tuning = Json("Sticky", "{\"cellHysteresis\": 20, \"parts\": [{\"id\": \"mouth\", \"cells\": [{\"from\": -180, \"cell\": 0}, {\"from\": 45, \"cell\": 1}]}]}");
            var mouth = Part("mouth");

            _camera.transform.position = new Vector3(5f, 0f, 0f);
            _rig.Tick();
            Assert.That(Read(mouth).z, Is.EqualTo(1f));

            // 幅 20 度の中 (30 度) へ戻っても替わったコマに留まり、Cut の後は今の角度で選び直す。
            _camera.transform.position = Quaternion.Euler(0f, 30f, 0f) * new Vector3(0f, 0f, 5f);
            _rig.Tick();
            Assert.That(Read(mouth).z, Is.EqualTo(1f));

            _rig.Cut();
            _rig.Tick();
            Assert.That(Read(mouth).z, Is.EqualTo(0f));

            // 正面のコマに留まらず、幅の中 (50 度) でもその角度のコマを選ぶ。
            _camera.transform.position = Quaternion.Euler(0f, 50f, 0f) * new Vector3(0f, 0f, 5f);
            _rig.Cut();
            _rig.Tick();
            Assert.That(Read(mouth).z, Is.EqualTo(1f));
        }

        private MeshRenderer Part(string id)
        {
            var renderer = Create(id).AddComponent<MeshRenderer>();
            _rig.Bind(new FacePartBinding(id, renderer));
            return renderer;
        }

        private static Vector4 Read(Renderer renderer)
        {
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            return block.GetVector(_paramsId);
        }

        private static void AssertParams(Vector4 actual, float x, float y, float cell)
        {
            Assert.That(actual.x, Is.EqualTo(x).Within(_tolerance));
            Assert.That(actual.y, Is.EqualTo(y).Within(_tolerance));
            Assert.That(actual.z, Is.EqualTo(cell));
        }

        private TextAsset Json(string name, string text)
        {
            var asset = Track(new TextAsset(text));
            asset.name = name;
            return asset;
        }

        private static Material NewMaterial()
        {
            return new Material(Shader.Find("Hidden/InternalErrorShader"));
        }

        private GameObject Create(string name)
        {
            return Track(new GameObject(name));
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}
