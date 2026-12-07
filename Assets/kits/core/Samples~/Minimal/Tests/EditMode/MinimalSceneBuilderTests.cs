using System;
using System.Linq;
using GameKit.Runtime;
using GameKit.Samples.Minimal.Editor;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameKit.Samples.Minimal.Tests
{
    // シーンを保存する Build はプロジェクトのファイルを書き換えるので、-executeMethod GameKit.Samples.Minimal.Editor.MinimalSceneBuilder.Build で確かめる。
    public sealed class MinimalSceneBuilderTests
    {
        private Scene _scene;

        [SetUp]
        public void SetUp()
        {
            _scene = MinimalTestScenes.NewAdditive();
        }

        [TearDown]
        public void TearDown()
        {
            if (_scene.IsValid())
            {
                EditorSceneManager.CloseScene(_scene, true);
            }
        }

        [Test]
        public void TheSampleRootIsThreeFoldersAboveTheEditorAsmdef()
        {
            Assert.That(
                MinimalSceneBuilder.RootOf("Assets/Samples/Game Kit/0.1.0/Minimal/Scripts/Editor/GameKit.Samples.Minimal.Editor.asmdef"),
                Is.EqualTo("Assets/Samples/Game Kit/0.1.0/Minimal"));
            Assert.That(
                MinimalSceneBuilder.RootOf(@"Assets\Samples\Minimal\Scripts\Editor\GameKit.Samples.Minimal.Editor.asmdef"),
                Is.EqualTo("Assets/Samples/Minimal"));
            Assert.That(MinimalSceneBuilder.RootOf("Packages/com.omnistove.game-kit/Samples~/Minimal/Scripts/Editor/A.asmdef"), Is.Null);
            Assert.That(MinimalSceneBuilder.RootOf("Scripts/Editor/A.asmdef"), Is.Null);
            Assert.That(MinimalSceneBuilder.RootOf(null), Is.Null);
        }

        [Test]
        public void TheDefaultSceneIsInTheSampleScenesFolder()
        {
            var root = MinimalSceneBuilder.SampleRoot;
            Assume.That(root, Is.Not.Null, "the sample is imported under Assets");

            Assert.That(MinimalSceneBuilder.DefaultScenePath, Is.EqualTo(root + "/Scenes/Minimal.unity"));
            Assert.That(
                MinimalSceneBuilder.ResolveScenePath(new[] { "Unity", "-batchmode", "-executeMethod", "GameKit.Samples.Minimal.Editor.MinimalSceneBuilder.Build" }),
                Is.EqualTo(MinimalSceneBuilder.DefaultScenePath));
            Assert.That(MinimalSceneBuilder.ResolveScenePath(null), Is.EqualTo(MinimalSceneBuilder.DefaultScenePath));
        }

        [Test]
        public void ReadsTheScenePathArgument()
        {
            var args = new[] { "Unity", MinimalSceneBuilder.ScenePathArgument, @"Assets\Scenes\Other.unity", "-quit" };

            Assert.That(MinimalSceneBuilder.ResolveScenePath(args), Is.EqualTo("Assets/Scenes/Other.unity"));
        }

        private static readonly object[] _malformedArgs =
        {
            new object[] { new[] { "-minimalScenePath" } },
            new object[] { new[] { "-minimalScenePath", "-quit" } },
            new object[] { new[] { "-minimalScenePath", " " } },
            new object[] { new[] { "-minimalScenePath", "Assets/A.unity", "-minimalScenePath", "Assets/B.unity" } },
            new object[] { new[] { "-minimalScenePath", "Minimal.unity" } },
        };

        [TestCaseSource(nameof(_malformedArgs))]
        public void RefusesAMalformedScenePathArgument(string[] args)
        {
            Assert.Throws<ArgumentException>(() => MinimalSceneBuilder.ResolveScenePath(args));
        }

        [TestCase("")]
        [TestCase("Minimal.unity")]
        [TestCase("/Assets/Minimal.unity")]
        [TestCase("Assets/Minimal.prefab")]
        [TestCase("Assets/../Minimal.unity")]
        [TestCase("Assets/./Minimal.unity")]
        [TestCase("Assets//Minimal.unity")]
        public void RefusesAScenePathOutsideAssets(string path)
        {
            Assert.Throws<ArgumentException>(() => MinimalSceneBuilder.ValidateScenePath(path));
        }

        [Test]
        public void TheBuilderReadsTheSampleTuning()
        {
            var spec = MinimalSceneBuilder.LoadSpec();

            Assert.That(spec.TargetPositions.Count, Is.EqualTo(MinimalSpec.Default.TargetPositions.Count));
            Assert.That(spec.TargetsToWin, Is.EqualTo(MinimalSpec.Default.TargetsToWin));
        }

        [Test]
        public void ThePopulatedSceneHoldsTheLightTheCameraTheBootstrapAndTheStage()
        {
            var spec = MinimalSpec.Default;

            var bootstrap = MinimalSceneBuilder.PopulateScene(_scene, spec);

            var roots = _scene.GetRootGameObjects();
            Assert.That(
                roots.Select(r => r.name),
                Is.EqualTo(new[]
                {
                    MinimalSceneBuilder.LightName,
                    MinimalSceneBuilder.CameraName,
                    MinimalSceneBuilder.BootstrapName,
                    MinimalStage.StageName,
                    MinimalSceneBuilder.CutsceneName,
                    MinimalSceneBuilder.StoryName,
                }));
            Assert.That(roots[0].GetComponent<Light>().type, Is.EqualTo(LightType.Directional));
            Assert.That(roots[1].GetComponent<Camera>(), Is.Not.Null);
            Assert.That(roots[1].CompareTag(MinimalSceneBuilder.MainCameraTag), Is.True);
            Assert.That(roots[2].GetComponent<MinimalBootstrap>(), Is.SameAs(bootstrap));
            Assert.That(roots[2].GetComponent<MinimalHud>(), Is.Not.Null);
            Assert.That(bootstrap.VolumeApplier, Is.SameAs(roots[2].GetComponent<GameKit.Runtime.VolumeApplier>()), "the bootstrap is wired to the volume");
            Assert.That(bootstrap.VolumeApplier.HasMixer, Is.False, "without a mixer the volume goes to AudioListener.volume");
            Assert.That(bootstrap.AutoPauser, Is.SameAs(roots[2].GetComponent<GameKit.Runtime.AutoPauser>()), "the bootstrap is wired to the auto pause");
            Assert.That(bootstrap.TimeOfDay, Is.SameAs(roots[2].GetComponent<GameKit.Runtime.TimeOfDayController>()), "the bootstrap is wired to the time of day");
            Assert.That(bootstrap.Sun, Is.SameAs(roots[0].GetComponent<Light>()), "the time of day drives the scene light");
            Assert.That(bootstrap.TimeOfDay.TimeOfDayTuning, Is.Null, "the sample's time of day JSON is read on Play");
            Assert.That(bootstrap.TimeOfDay.TargetLight, Is.Null, "the light is handed over on Play, so building does not recolor it");
            var stage = roots[3].GetComponent<MinimalStage>();
            Assert.That(bootstrap.Stage, Is.SameAs(stage), "the bootstrap is wired to the stage");
            Assert.That(bootstrap.Camera, Is.SameAs(roots[1].GetComponent<Camera>()), "the bootstrap is wired to the camera");
            Assert.That(bootstrap.Cutscene, Is.SameAs(roots[4].GetComponent<CutscenePlayer>()), "the bootstrap is wired to the cutscene player");
            Assert.That(bootstrap.Cutscene.TargetCamera, Is.SameAs(roots[1].GetComponent<Camera>()), "the cutscene films the scene camera");
            Assert.That(roots[4].GetComponentsInChildren<CutsceneAnchor>(), Is.Empty, "without a cutscene no anchors are placed");
            Assert.That(bootstrap.MessageWindow, Is.SameAs(roots[5].GetComponent<MessageWindow>()), "the bootstrap is wired to the message window");
            Assert.That(bootstrap.StoryDirector, Is.SameAs(roots[5].GetComponent<StoryCutsceneDirector>()), "the bootstrap is wired to the story director");
            Assert.That(bootstrap.StoryDirector.IsBound, Is.False, "the story is bound on Play");
            Assert.That(bootstrap.StoryDirector.Tuning.IsSet, Is.False, "the sample's story JSON is read on Play");
            Assert.That(bootstrap.StoryDirector.SkipEventAction, Is.Null, "the skip input is made from the input JSON on Play");
            Assert.That(roots[5].transform.childCount, Is.Zero, "the stand-in window is made on Play, not saved in the scene");
            Assert.That(stage.Fits(spec), Is.True);
            Assert.That(stage.Floor.name, Is.EqualTo(MinimalStage.FloorName));
            Assert.That(stage.Player.name, Is.EqualTo(MinimalStage.PlayerName));
            Assert.That(stage.Player.localPosition, Is.EqualTo(spec.PlayerSpawn.ToUnity()));
            for (var i = 0; i < spec.TargetPositions.Count; i++)
            {
                Assert.That(stage.Targets[i].name, Is.EqualTo(MinimalStage.TargetNamePrefix + i));
                Assert.That(stage.Targets[i].localPosition, Is.EqualTo(spec.TargetPositions[i].ToUnity()));
                Assert.That(stage.Targets[i].gameObject.activeSelf, Is.True);
            }
        }

        [Test]
        public void WithNothingToSwapInTheStageIsBuiltFromStandInShapesOfTheTunedSizes()
        {
            var spec = MinimalSpec.Default;

            var stage = MinimalSceneBuilder.PopulateScene(_scene, spec).Stage;

            var floor = Body(stage.Floor);
            Assert.That(floor.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(Resources.GetBuiltinResource<Mesh>(StandInShapes.CubeMesh)));
            Assert.That(floor.localScale, Is.EqualTo((spec.FloorHalfExtents * 2f).ToUnity()));
            Assert.That(floor.localPosition, Is.EqualTo(new Vector3(0f, -spec.FloorHalfExtents.Y, 0f)), "the floor top is at 0");
            Assert.That(floor.GetComponent<StandInTint>().Color, Is.EqualTo(MinimalStage.FloorColor));

            var player = Body(stage.Player);
            Assert.That(player.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(Resources.GetBuiltinResource<Mesh>(StandInShapes.CapsuleMesh)));
            Assert.That(player.localScale, Is.EqualTo(new Vector3(spec.PlayerRadius * 2f, spec.PlayerHeight / 2f, spec.PlayerRadius * 2f)));
            Assert.That(player.localPosition, Is.EqualTo(new Vector3(0f, spec.PlayerHeight / 2f, 0f)), "the capsule stands on its feet");

            var target = Body(stage.Targets[0]);
            Assert.That(target.localScale, Is.EqualTo((spec.TargetHalfExtents * 2f).ToUnity()));
            Assert.That(target.localPosition, Is.EqualTo(new Vector3(0f, spec.TargetHalfExtents.Y, 0f)));
            Assert.That(target.GetComponent<StandInTint>().Color, Is.EqualTo(MinimalStage.TargetColor));
        }

        [Test]
        public void TheSampleTuningBuildsTheFriendlyTargetInItsOwnColor()
        {
            var spec = MinimalSceneBuilder.LoadSpec();

            var stage = MinimalSceneBuilder.PopulateScene(_scene, spec, MinimalSceneBuilder.LoadFactions()).Stage;

            Assert.That(stage.FriendlyTargets, Is.EqualTo(new[] { false, true, false, false, false }));
            Assert.That(Body(stage.Targets[1]).GetComponent<StandInTint>().Color, Is.EqualTo(MinimalStage.FriendlyTargetColor));
            Assert.That(Body(stage.Targets[0]).GetComponent<StandInTint>().Color, Is.EqualTo(MinimalStage.TargetColor));
            Assert.That(stage.Fits(spec, stage.FriendlyTargets), Is.True);
            Assert.That(stage.Fits(spec, new[] { false, false, false, false, false }), Is.False, "changing the factions rebuilds the stage on Play");
            Assert.That(stage.Fits(spec), Is.True, "without factions only the target count is compared");
        }

        [Test]
        public void ASwappedInFriendlyPrefabIsUsedOnlyForTheFriendlyTargets()
        {
            var prefab = new GameObject("CustomFriend");
            try
            {
                var friendly = new[] { false, true, false, false, false };
                var stage = MinimalStage.Create(MinimalSpec.Default, new MinimalLook(null, null, null, prefab, null, null), friendly);
                try
                {
                    Assert.That(Body(stage.Targets[1]).GetComponent<StandInTint>(), Is.Null);
                    Assert.That(Body(stage.Targets[0]).GetComponent<StandInTint>(), Is.Not.Null);
                    Assert.Throws<ArgumentException>(() => MinimalStage.Create(MinimalSpec.Default, new MinimalLook(), new[] { true }));
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(stage.gameObject);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(prefab);
            }
        }

        [Test]
        public void ASwappedInPrefabIsUsedInsteadOfTheStandInShape()
        {
            var prefab = new GameObject("CustomTarget");
            try
            {
                var stage = MinimalStage.Create(MinimalSpec.Default, new MinimalLook(null, null, prefab, null));
                try
                {
                    foreach (var target in stage.Targets)
                    {
                        var body = Body(target);
                        Assert.That(body.GetComponent<StandInTint>(), Is.Null, "a swapped-in target is not a stand-in shape");
                        Assert.That(body.GetComponent<MeshRenderer>(), Is.Null);
                    }

                    Assert.That(Body(stage.Floor).GetComponent<StandInTint>(), Is.Not.Null, "the floor without a prefab is still a stand-in");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(stage.gameObject);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(prefab);
            }
        }

        [Test]
        public void TheStageShowsAndHidesTargetsAndStaysAtTheOrigin()
        {
            var spec = MinimalSpec.Default;
            var stage = MinimalSceneBuilder.PopulateScene(_scene, spec).Stage;
            stage.transform.position = new Vector3(3f, 0f, 0f);

            stage.ShowTarget(1, false);
            Assert.That(stage.Targets[1].gameObject.activeSelf, Is.False);

            stage.Place(spec);
            Assert.That(stage.transform.position, Is.EqualTo(Vector3.zero), "the colliders are built around the origin");
            Assert.That(stage.Targets[1].gameObject.activeSelf, Is.True, "a new play shows every target again");

            stage.PlacePlayer(new System.Numerics.Vector3(1f, 0f, 2f), new System.Numerics.Vector3(1f, 0f, 0f));
            Assert.That(stage.Player.localPosition, Is.EqualTo(new Vector3(1f, 0f, 2f)));
            Assert.That(Vector3.Angle(stage.Player.forward, Vector3.right), Is.LessThan(0.01f));

            Assert.Throws<ArgumentOutOfRangeException>(() => stage.ShowTarget(spec.TargetPositions.Count, true));
            var fewer = new MinimalSpec(targetPositions: new[] { new System.Numerics.Vector3(0f, 0f, 3f) }, targetsToWin: 1);
            Assert.That(stage.Fits(fewer), Is.False, "a stage built for five targets does not fit one");
            Assert.Throws<InvalidOperationException>(() => stage.Place(fewer));
        }

        [Test]
        public void RefusesANonEmptySceneOrNoTuning()
        {
            Assert.Throws<ArgumentNullException>(() => MinimalSceneBuilder.PopulateScene(_scene, null));
            Assert.Throws<ArgumentException>(() => MinimalSceneBuilder.PopulateScene(default, MinimalSpec.Default));
            Assert.That(_scene.rootCount, Is.Zero);

            var stray = new GameObject("Stray");
            SceneManager.MoveGameObjectToScene(stray, _scene);

            Assert.Throws<InvalidOperationException>(() => MinimalSceneBuilder.PopulateScene(_scene, MinimalSpec.Default));
            Assert.That(_scene.rootCount, Is.EqualTo(1));
        }

        private static Transform Body(Transform piece)
        {
            var body = piece.Find(MinimalStage.BodyName);
            Assert.That(body, Is.Not.Null, piece.name + " has a " + MinimalStage.BodyName);
            return body;
        }
    }
}
