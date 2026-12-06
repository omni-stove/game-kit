using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using GameKit.Samples.Minimal.Editor;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using NumericsVector2 = System.Numerics.Vector2;
using NumericsVector3 = System.Numerics.Vector3;

namespace GameKit.Samples.Minimal.Tests
{
    // Edit Mode では Awake・Update・LateUpdate が走らないので、ブートストラップが Play の始めに組む MinimalCameraWork を直に組んで確かめる。
    public sealed class MinimalCameraTests
    {
        private const float _dt = 1f / 60f;
        private const float _tolerance = 1e-3f;

        private static readonly MinimalInput _attack = new MinimalInput(NumericsVector2.Zero, false, true);

        private readonly List<Object> _created = new List<Object>();
        private readonly List<MinimalCameraWork> _works = new List<MinimalCameraWork>();
        private Scene _scene;

        [SetUp]
        public void SetUp()
        {
            _scene = MinimalTestScenes.NewAdditive();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var work in _works)
            {
                work.Dispose();
            }

            _works.Clear();
            foreach (var created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
            if (_scene.IsValid())
            {
                EditorSceneManager.CloseScene(_scene, true);
            }
        }

        [Test]
        public void TheSampleCameraFollowIsReadAndLagsBehindThePlayer()
        {
            var follow = CameraFollowJson.Parse(MinimalTestData.Text(MinimalResources.CameraFollowPath), MinimalResources.CameraFollowPath);

            Assert.That(follow.HalfLifeSeconds, Is.EqualTo(0.25f), "the camera follows late instead of sticking to the player");
            Assert.That(follow.DeadZoneY, Is.EqualTo(0.6f), "a jump does not move the camera");
            Assert.That(follow.LookaheadSeconds, Is.EqualTo(0.2f));
            Assert.That(follow.MaxLagDistance, Is.EqualTo(6f));
        }

        [Test]
        public void TheSampleCameraFeelIsReadAndWidensTheViewAtTheSampleWalkingSpeed()
        {
            var feel = CameraFeelJson.Parse(MinimalTestData.Text(MinimalResources.CameraFeelPath), MinimalResources.CameraFeelPath);
            var spec = MinimalBootstrap.ReadSpec(MinimalTestData.Text(MinimalResources.TuningPath), MinimalResources.TuningPath);

            Assert.That(feel.FovMinSpeed, Is.LessThan(spec.MoveSpeed), "moving at the tuned speed widens the view");
            Assert.That(feel.FovMaxSpeed, Is.EqualTo(8f));
            Assert.That(feel.MaxFovBoost, Is.EqualTo(5f));
            Assert.That(feel.MaxPunch, Is.GreaterThanOrEqualTo(spec.HitCameraPunch), "the hit punch is not cut short");
            Assert.That(feel.PunchDamping, Is.EqualTo(0.4f));
        }

        [Test]
        public void TheSampleScreenEffectsAreReadAndTheHitFlashesAndShiftsTheColors()
        {
            var effects = MinimalData.ReadScreenEffects(MinimalTestData.Text(MinimalResources.ScreenEffectsPath), MinimalResources.ScreenEffectsPath);
            var spec = MinimalBootstrap.ReadSpec(MinimalTestData.Text(MinimalResources.TuningPath), MinimalResources.TuningPath);

            Assert.That(spec.HitScreenPulseId, Is.EqualTo(ScreenEffectSpec.HitId));
            var hit = effects.Find(spec.HitScreenPulseId);
            Assert.That(hit, Is.Not.Null, "the tuning names a pulse of the screen effects");
            Assert.That(hit.Strength(ScreenEffectKind.ChromaticAberration), Is.EqualTo(0.5f));
            Assert.That(hit.Strength(ScreenEffectKind.Flash), Is.EqualTo(0.35f));
            Assert.That(hit.Strength(ScreenEffectKind.Vignette), Is.EqualTo(0.2f));
            Assert.That(hit.Strength(ScreenEffectKind.RadialBlur), Is.Zero, "the sample needs no Renderer Feature");
            Assert.That(effects.DecayPerSecond(ScreenEffectKind.Flash), Is.EqualTo(6f), "the flash is gone in a sixth of a second");
        }

        [Test]
        public void MissingScreenEffectsFallBackToTheKitDefaults()
        {
            LogAssert.Expect(LogType.Error, "[Minimal] no data at Resources/" + MinimalResources.ScreenEffectsPath + ".json; using the built-in defaults");

            Assert.That(MinimalData.ReadScreenEffects(null, null), Is.SameAs(ScreenEffectSpec.Default));
        }

        [Test]
        public void TheSceneBuilderPutsTheRigAndTheEffectsOnTheCameraAndWiresThem()
        {
            var bootstrap = MinimalSceneBuilder.PopulateScene(_scene, MinimalSpec.Default);

            var camera = bootstrap.Camera;
            Assert.That(camera.name, Is.EqualTo(MinimalSceneBuilder.CameraName));
            Assert.That(bootstrap.CameraRig, Is.SameAs(camera.GetComponent<CameraRig>()), "the bootstrap is wired to the camera rig");
            Assert.That(bootstrap.ScreenEffects, Is.SameAs(camera.GetComponent<ScreenEffects>()), "the bootstrap is wired to the screen effects");
            Assert.That(bootstrap.CameraRig.TargetCamera, Is.SameAs(camera), "the rig moves the scene camera");
            Assert.That(bootstrap.CameraRig.FollowTuning, Is.Null, "the sample's camera JSON is handed over on Play");
            Assert.That(bootstrap.CameraRig.FeelTuning, Is.Null);
            Assert.That(bootstrap.ScreenEffects.Tuning, Is.Null, "the sample's screen effect JSON is handed over on Play");
            Assert.That(bootstrap.CameraWork, Is.Null, "the camera work is put together on Play");
            Assert.That(bootstrap.Cutscene.TargetCamera, Is.SameAs(camera), "the cutscene films the same camera the rig moves");
        }

        [Test]
        public void TheCameraStartsWhereTheBuilderPutItAndLooksAtTheMiddleOfThePlayer()
        {
            var spec = MinimalSpec.Default;
            var camera = MinimalSceneBuilder.PopulateScene(_scene, spec).Camera;
            var built = camera.transform.position;
            var builtRotation = camera.transform.rotation;
            var work = Work(spec, out var rig, out _);

            work.Watch(new MinimalGame(spec));

            AssertVector(rig.Offset, MinimalStage.ToUnity(spec.CameraOffset) - (Vector3.up * (spec.PlayerHeight * 0.5f)));
            AssertVector(rig.TargetCamera.transform.position, built);
            Assert.That(Quaternion.Angle(rig.TargetCamera.transform.rotation, builtRotation), Is.LessThan(0.01f));
        }

        [Test]
        public void HittingATargetPunchesTheCameraAndPulsesTheScreen()
        {
            var spec = HitSpec();
            var work = Work(spec, out _, out var effects);
            var game = Started(spec);
            work.Watch(game);
            Run(game, MinimalInput.None, 0.5f);

            LogAssert.Expect(LogType.Log, "[CameraRig] punch direction=(-1, 0, 0) strength=1.5");
            LogAssert.Expect(LogType.Log, "[ScreenEffects] pulse id=hit");
            game.Step(_attack, _dt);

            Assert.That(game.Targets[0].Health.Current, Is.EqualTo(25), "the attack hit the target");
            var weights = effects.Model.Tick(0f, 1f, 1f);
            Assert.That(weights.ChromaticAberration, Is.EqualTo(0.5f).Within(_tolerance));
            Assert.That(weights.Flash, Is.EqualTo(0.35f).Within(_tolerance));
            Assert.That(effects.Model.LevelOf(ScreenEffectKind.Flash), Is.Zero, "a pulse is not a lasting level");
        }

        [Test]
        public void AfterRestartingOnlyTheNewGameReachesTheCamera()
        {
            var spec = HitSpec();
            var work = Work(spec, out _, out var effects);
            var old = Started(spec);
            work.Watch(old);
            var next = Started(spec);
            work.Watch(next);
            Run(old, MinimalInput.None, 0.5f);

            old.Step(_attack, _dt);

            Assert.That(old.Targets[0].Health.Current, Is.EqualTo(25), "the old game still runs");
            Assert.That(effects.Model.Tick(0f, 1f, 1f).IsZero, Is.True, "the old game's hit does not pulse the screen");
            Assert.That(work.Game, Is.SameAs(next));
        }

        [Test]
        public void TheRigHoldsStillDuringTheCutsceneAndSnapsBackToThePlayerAfter()
        {
            var spec = MinimalSpec.Default;
            var work = Work(spec, out var rig, out _);
            var game = Started(spec);
            work.Watch(game);

            work.Hold(true);
            Assert.That(rig.IsSuspended, Is.True);
            Assert.That(work.IsHeld, Is.True);
            rig.TargetCamera.transform.position = new Vector3(20f, 20f, 20f);

            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex(@"^\[CameraRig\] snapped to "));
            work.Hold(false);

            Assert.That(rig.IsSuspended, Is.False);
            AssertVector(rig.TargetCamera.transform.position, MinimalStage.ToUnity(game.PlayerPosition + spec.CameraOffset));
        }

        [Test]
        public void TheMotionReadsTheSpeedAndTheSidewaysSpeedFromTheSteps()
        {
            var motion = new MinimalCameraMotion(MinimalSpec.DefaultCameraOffset);
            Assert.That(motion.CameraRight, Is.EqualTo(NumericsVector3.UnitX), "the sample camera looks down +Z");

            motion.Reset(NumericsVector3.Zero, NumericsVector3.UnitZ);
            var input = motion.Step(new NumericsVector3(0.1f, 0.5f, 0f), NumericsVector3.UnitX, 0.02f);

            Assert.That(input.Speed, Is.EqualTo(5f).Within(_tolerance), "the height change is not speed");
            Assert.That(input.LateralSpeed, Is.EqualTo(5f).Within(_tolerance), "moving right on screen is positive");
            Assert.That(input.TurnRate, Is.EqualTo(4500f).Within(0.5f), "a quarter turn to the right in 0.02 s");
            Assert.That(input.Grounded, Is.False, "the sample has no step phase, so the camera does not bob");

            var still = motion.Step(new NumericsVector3(0.1f, 0.5f, 0f), NumericsVector3.UnitX, 0f);
            Assert.That(still.Speed, Is.EqualTo(input.Speed), "a step without time keeps the last input");

            motion.Reset(new NumericsVector3(9f, 0f, 9f), NumericsVector3.UnitZ);
            Assert.That(motion.Input.Speed, Is.Zero, "a jump to another place is not speed");
        }

        [Test]
        public void TheRightOfATopDownCameraIsTheWorldRight()
        {
            Assert.That(MinimalCameraMotion.RightOf(new NumericsVector3(0f, 10f, 0f)), Is.EqualTo(NumericsVector3.UnitX));
            var right = MinimalCameraMotion.RightOf(new NumericsVector3(9f, 7f, 0f));
            Assert.That(right.X, Is.EqualTo(0f).Within(_tolerance));
            Assert.That(right.Z, Is.EqualTo(1f).Within(_tolerance), "a camera on +X looking down -X has +Z on its right");
        }

        [Test]
        public void TheMotionRefusesBadSteps()
        {
            var motion = new MinimalCameraMotion(MinimalSpec.DefaultCameraOffset);

            Assert.Throws<ArgumentOutOfRangeException>(() => motion.Step(NumericsVector3.Zero, NumericsVector3.UnitZ, -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => motion.Step(new NumericsVector3(float.NaN, 0f, 0f), NumericsVector3.UnitZ, _dt));
            Assert.Throws<ArgumentOutOfRangeException>(() => motion.Reset(NumericsVector3.Zero, new NumericsVector3(0f, float.PositiveInfinity, 0f)));
        }

        [Test]
        public void TheCameraWorkNeedsTheRigTheEffectsAndTheTuning()
        {
            Work(MinimalSpec.Default, out var rig, out var effects);

            Assert.Throws<ArgumentNullException>(() => new MinimalCameraWork(null, effects, MinimalSpec.Default));
            Assert.Throws<ArgumentNullException>(() => new MinimalCameraWork(rig, null, MinimalSpec.Default));
            Assert.Throws<ArgumentNullException>(() => new MinimalCameraWork(rig, effects, null));
            Assert.Throws<ArgumentNullException>(() => new MinimalCameraWork(rig, effects, MinimalSpec.Default).Watch(null));
        }

        // 欄に JSON を入れずに作ると CameraRig が Resources/Tuning を探して警告するので、ブートストラップと同じくサンプルの JSON を入れる。
        private MinimalCameraWork Work(MinimalSpec spec, out CameraRig rig, out ScreenEffects effects)
        {
            var host = new GameObject("MinimalCameraTests");
            _created.Add(host);
            var camera = host.AddComponent<Camera>();
            rig = host.AddComponent<CameraRig>();
            rig.TargetCamera = camera;
            rig.FollowTuning = Resources.Load<TextAsset>(MinimalResources.CameraFollowPath);
            rig.FeelTuning = Resources.Load<TextAsset>(MinimalResources.CameraFeelPath);
            effects = host.AddComponent<ScreenEffects>();
            effects.Use(MinimalData.ReadScreenEffects(MinimalTestData.Text(MinimalResources.ScreenEffectsPath), MinimalResources.ScreenEffectsPath));
            var work = new MinimalCameraWork(rig, effects, spec);
            _works.Add(work);
            return work;
        }

        private static MinimalSpec HitSpec()
        {
            return new MinimalSpec(
                targetPositions: new[] { new NumericsVector3(0f, 0f, 0f), new NumericsVector3(8f, 0f, 8f) },
                targetsToWin: 2,
                playerSpawn: new NumericsVector3(0f, 0.05f, -2f),
                targetMaxHealth: 50,
                attackDamage: 25,
                attackCooldownSeconds: 0f);
        }

        private static MinimalGame Started(MinimalSpec spec)
        {
            var game = new MinimalGame(spec);
            game.Start();
            return game;
        }

        private static void Run(MinimalGame game, MinimalInput input, float seconds)
        {
            var steps = (int)Math.Round(seconds / _dt);
            for (var i = 0; i < steps; i++)
            {
                game.Step(input, _dt);
            }
        }

        private static void AssertVector(Vector3 actual, Vector3 expected)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(_tolerance), actual + " should be " + expected);
        }
    }
}
