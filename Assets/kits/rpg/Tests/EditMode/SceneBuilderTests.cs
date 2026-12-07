using System;
using System.Linq;
using GameKit.Runtime;
using NUnit.Framework;
using Rpg.Core;
using Rpg.Editor;
using Rpg.Runtime;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Rpg.Tests
{
    // シーンを保存する Build はプロジェクトのファイルを書き換えるので、-executeMethod Rpg.Editor.SceneBuilder.Build で確かめる。
    public sealed class SceneBuilderTests
    {
        private Scene _scene;

        [SetUp]
        public void SetUp()
        {
            _scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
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
        public void TheMenuAndTheArgumentAreTheDocumentedOnes()
        {
            Assert.That(SceneBuilder.MenuPath, Is.EqualTo("Tools/Game Kit/Rpg/Build Scene"));
            Assert.That(SceneBuilder.ScenePathArgument, Is.EqualTo("-rpgScenePath"));
            Assert.That(SceneBuilder.DefaultScenePath, Is.EqualTo("Assets/Rpg/Scenes/Rpg.unity"));
            Assert.That(typeof(SceneBuilder).GetMethod(nameof(SceneBuilder.Build), Type.EmptyTypes), Is.Not.Null, "-executeMethod Rpg.Editor.SceneBuilder.Build");
            Assert.That(ScreenTrialBuilder.MenuPath, Does.StartWith("Tools/Game Kit/Rpg/"), "both builders sit under the same menu");
        }

        [Test]
        public void ReadsTheScenePathArgument()
        {
            Assert.That(SceneBuilder.ResolveScenePath(new[] { "Unity", "-batchmode" }), Is.EqualTo(SceneBuilder.DefaultScenePath));
            Assert.That(SceneBuilder.ResolveScenePath(null), Is.EqualTo(SceneBuilder.DefaultScenePath));
            Assert.That(
                SceneBuilder.ResolveScenePath(new[] { "Unity", SceneBuilder.ScenePathArgument, @"Assets\Scenes\Quest.unity", "-quit" }),
                Is.EqualTo("Assets/Scenes/Quest.unity"));
            Assert.Throws<ArgumentException>(() => SceneBuilder.ResolveScenePath(new[] { SceneBuilder.ScenePathArgument }));
            Assert.Throws<ArgumentException>(() => SceneBuilder.ResolveScenePath(new[] { SceneBuilder.ScenePathArgument, "-quit" }));
            Assert.Throws<ArgumentException>(() => SceneBuilder.ResolveScenePath(new[] { SceneBuilder.ScenePathArgument, "Quest.unity" }));
            Assert.Throws<ArgumentException>(() => SceneBuilder.ResolveScenePath(new[] { SceneBuilder.ScenePathArgument, "Assets/../Quest.unity" }));
            Assert.Throws<ArgumentException>(() => SceneBuilder.ResolveScenePath(
                new[] { SceneBuilder.ScenePathArgument, "Assets/A.unity", SceneBuilder.ScenePathArgument, "Assets/B.unity" }));
            Assert.Throws<ArgumentException>(() => SceneBuilder.ResolveScenePath(new string[0], "rpgScenePath", SceneBuilder.DefaultScenePath));
        }

        [Test]
        public void TheSceneHoldsTheCameraAndTheBootstrapWiredToItsScreens()
        {
            var adventure = SceneBuilder.PopulateScene(_scene);
            var bootstrap = adventure.Bootstrap;

            var roots = _scene.GetRootGameObjects();
            Assert.That(roots.Select(r => r.name), Is.EqualTo(new[] { SceneBuilder.LightName, SceneBuilder.CameraName, SceneBuilder.HostName }));
            Assert.That(roots[1].CompareTag(SceneBuilder.MainCameraTag), Is.True);
            Assert.That(roots[1].GetComponent<AudioListener>(), Is.Not.Null);
            Assert.That(bootstrap.gameObject, Is.SameAs(roots[2]));
            Assert.That(bootstrap.Camera, Is.SameAs(roots[1].GetComponent<Camera>()));
            Assert.That(bootstrap.Window, Is.InstanceOf<MessageWindow>());
            Assert.That(bootstrap.Window.name, Is.EqualTo(SceneBuilder.WindowName));
            Assert.That(bootstrap.Window.transform.parent, Is.SameAs(bootstrap.transform));
            Assert.That(bootstrap.View, Is.Not.Null);
            Assert.That(bootstrap.View.transform.parent, Is.SameAs(bootstrap.transform));
            Assert.That(adventure.Battle.name, Is.EqualTo(SceneBuilder.BattleName));
            Assert.That(adventure.Battle.transform.parent, Is.SameAs(bootstrap.transform));
            Assert.That(adventure.Battle.Camera, Is.SameAs(bootstrap.Camera));
            Assert.That(adventure.Menu.name, Is.EqualTo(SceneBuilder.MenuName));
            Assert.That(adventure.Menu.transform.parent, Is.SameAs(bootstrap.transform));
        }

        // Awake と Start は EditMode で呼ばれないので、同じ埋め方で欄から読み、Begin で始めて Play と同じ冒険になるかを見る。
        [Test]
        public void PlayReadsTheKitAdventureFromResources()
        {
            var adventure = SceneBuilder.PopulateScene(_scene);
            var bootstrap = adventure.Bootstrap;

            var data = bootstrap.Data.WithResources();
            var more = adventure.Data.WithResources();
            var content = Bootstrap.LoadContent(data);
            var field = Bootstrap.LoadField(content, data);
            bootstrap.Begin(content, field);
            adventure.Begin(Adventure.LoadMenu(content, field, more));

            Assert.That(more[DataFiles.StringsFile], Is.Not.Null);
            Assert.That(more[DataFiles.SaveSlotsFile], Is.Not.Null);
            Assert.That(more[DataFiles.ScreenInputFile], Is.Not.Null);
            Assert.That(adventure.MenuSpec.FindShop("village-shop"), Is.Not.Null);
            Assert.That(adventure.Page, Is.EqualTo(SystemPage.Title));
            Assert.That(bootstrap.Game.MapId, Is.EqualTo("village"));
        }

        [Test]
        public void TheDataGoesIntoTheSlotsOfTheBootstrapAndTheAdventure()
        {
            var menu = new TextAsset("{}") { name = "menu" };
            var strings = new TextAsset("{}") { name = "strings" };
            var rules = new TextAsset("{}") { name = "rules" };
            try
            {
                var data = DataFiles.Create().Set(DataFiles.MenuFile, menu).Set(DataFiles.StringsFile, strings).Set(ContentFile.Rules, rules);
                var adventure = SceneBuilder.PopulateScene(_scene, data);

                Assert.That(adventure.Data[DataFiles.MenuFile], Is.SameAs(menu));
                Assert.That(adventure.Data[DataFiles.StringsFile], Is.SameAs(strings));
                Assert.That(adventure.Data[DataFiles.SaveSlotsFile], Is.Null);
                Assert.That(adventure.Bootstrap.Data.Get(ContentFile.Rules), Is.SameAs(rules));
            }
            finally
            {
                Object.DestroyImmediate(menu);
                Object.DestroyImmediate(strings);
                Object.DestroyImmediate(rules);
            }
        }

        [Test]
        public void DataThatCannotBePlayedIsRefusedBeforeTheSceneIsMade()
        {
            var kit = DataFiles.Create().WithResources().Get(FieldFile.Scripts).text;
            var scripts = new TextAsset(kit.Replace("\"shopId\": \"village-shop\"", "\"shopId\": \"nowhere\"")) { name = "field-scripts" };
            try
            {
                var e = Assert.Throws<GameKit.Core.TuningJsonException>(() => SceneBuilder.CheckData(DataFiles.Create().Set(FieldFile.Scripts, scripts)));
                Assert.That(e.Message, Does.Contain("'nowhere'"));
                Assert.That(e.Message, Does.Contain("field-scripts"));
            }
            finally
            {
                Object.DestroyImmediate(scripts);
            }

            Assert.That(SceneBuilder.CheckData(DataFiles.Create()).FindInn("village-inn"), Is.Not.Null);
            Assert.That(_scene.rootCount, Is.EqualTo(0));
        }
    }
}
