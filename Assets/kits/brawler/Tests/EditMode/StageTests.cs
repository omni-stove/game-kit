using System.Collections.Generic;
using Brawler.Core;
using Brawler.Runtime;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Brawler.Tests
{
    public sealed class StageTests
    {
        private const string MarkerName = "Marker";

        private readonly List<Object> _made = new List<Object>();
        private Stage _stage;

        [TearDown]
        public void TearDown()
        {
            if (_stage != null)
            {
                Object.DestroyImmediate(_stage.gameObject);
            }

            foreach (var made in _made)
            {
                if (made != null)
                {
                    Object.DestroyImmediate(made);
                }
            }

            _made.Clear();
        }

        [Test]
        public void AnEmptyLookHasNothingToSwapIn()
        {
            foreach (var look in new[] { new Look(), new Look(null, null, null, null, null, null, null, null, null, null) })
            {
                Assert.That(look.Ground.IsSet || look.Backdrop.IsSet || look.Player.IsSet || look.Enemy.IsSet || look.Prop.IsSet
                    || look.Item.IsSet || look.HealthBar.IsSet || look.Material.IsSet, Is.False);
                Assert.That(look.Enemies, Is.Empty);
                Assert.That(look.Items, Is.Empty);
                Assert.That(look.EnemyPrefab("grunt"), Is.Null);
                Assert.That(look.ItemPrefab("food"), Is.Null);
                Assert.That(look.EnemyPrefab(null), Is.Null);
            }
        }

        [Test]
        public void WithAnEmptyLookEveryPieceIsAStandInShape()
        {
            var game = Fought();

            _stage = Stage.Create(game, new Look());
            _stage.Sync(game);

            AssertStandIn(_stage.Ground.Find(Stage.BodyName), Stage.GroundColor);
            AssertStandIn(_stage.Backdrop.Find(Stage.BodyName), Stage.BackdropColor);
            AssertStandIn(_stage.Player.Find(Stage.BodyName), null);
            Assert.That(_stage.Player.Find(Stage.FacingName), Is.Not.Null, "the stand-in capsule shows which way it faces");
            AssertStandIn(_stage.Player.Find(Stage.BarName).Find(Stage.BodyName), Stage.BarColor);
            Assert.That(_stage.EnemyCount, Is.EqualTo(game.Enemies.Count));
            Assert.That(_stage.EnemyCount, Is.GreaterThan(0), "the first section sends its first wave on the first step");
            for (var i = 0; i < _stage.EnemyCount; i++)
            {
                AssertStandIn(_stage.Enemy(i).Find(Stage.BodyName), null);
            }

            Assert.That(_stage.Props, Has.Count.EqualTo(game.Props.Count));
            AssertStandIn(_stage.Props[0].Find(Stage.BodyName), Stage.PropColor);
        }

        [Test]
        public void TheStandInBarTakesItsSizeAndGapFromTheView()
        {
            var game = Fought();
            var size = new HealthBarSpec(width: 2f, height: 0.2f, depth: 0.3f, gap: 1f);

            _stage = Stage.Create(game, new Look(), new ViewSpec(healthBar: size));
            _stage.Sync(game);

            var bar = _stage.Player.Find(Stage.BarName);
            Assert.That(bar.Find(Stage.BodyName).localScale, Is.EqualTo(new Vector3(2f, 0.2f, 0.3f)));
            Assert.That(bar.position.y - _stage.Player.position.y, Is.EqualTo(game.Content.Tuning.BodyHeight + 1f).Within(1e-4f));
        }

        [Test]
        public void WithoutASizeTheBarKeepsTheBrawlerDefault()
        {
            var game = Fought();

            _stage = Stage.Create(game, new Look());

            var body = _stage.Player.Find(Stage.BarName).Find(Stage.BodyName);
            var size = ViewSpec.DefaultHealthBar;
            Assert.That(body.localScale, Is.EqualTo(new Vector3(size.Width, size.Height, size.Depth)));
        }

        [Test]
        public void EverySetPrefabIsUsedInsteadOfTheStandInShape()
        {
            var ground = Prefab("CustomGround");
            var backdrop = Prefab("CustomBackdrop");
            var player = Prefab("CustomPlayer");
            var enemy = Prefab("CustomEnemy");
            var prop = Prefab("CustomProp");
            var bar = Prefab("CustomBar");
            var look = new Look(ground, backdrop, player, enemy, prop: prop, healthBar: bar);
            var game = Fought();

            _stage = Stage.Create(game, look);

            AssertSwappedIn(_stage.Ground.Find(Stage.BodyName));
            AssertSwappedIn(_stage.Backdrop.Find(Stage.BodyName));
            AssertSwappedIn(_stage.Player.Find(Stage.BodyName));
            Assert.That(_stage.Player.Find(Stage.FacingName), Is.Null, "the facing mark is only added to the stand-in capsule");
            AssertSwappedIn(_stage.Player.Find(Stage.BarName).Find(Stage.BodyName));
            for (var i = 0; i < _stage.EnemyCount; i++)
            {
                AssertSwappedIn(_stage.Enemy(i).Find(Stage.BodyName));
            }

            AssertSwappedIn(_stage.Props[0].Find(Stage.BodyName));
        }

        [Test]
        public void AnEnemyIsLookedUpByItsIdAndFallsBackToTheSharedPrefab()
        {
            var shared = Prefab("SharedEnemy");
            var grunt = Prefab("CustomGrunt");
            var look = new Look(
                enemy: shared,
                enemies: new[] { null, new LookEntry<GameObject>("brute", null), new LookEntry<GameObject>("grunt", grunt) });

            Assert.That(look.EnemyPrefab("grunt"), Is.SameAs(grunt));
            Assert.That(look.EnemyPrefab("brute"), Is.SameAs(shared), "an entry with no prefab does not hide the shared one");
            Assert.That(look.EnemyPrefab("GRUNT"), Is.SameAs(shared), "ids are matched exactly");
            Assert.That(look.EnemyPrefab(string.Empty), Is.SameAs(shared));

            var game = Fought();
            _stage = Stage.Create(game, look);
            for (var i = 0; i < game.Enemies.Count; i++)
            {
                var body = _stage.Enemy(i).Find(Stage.BodyName);
                Assert.That(body.Find(game.Enemies[i].Spec.Id == "grunt" ? MarkerName + "CustomGrunt" : MarkerName + "SharedEnemy"), Is.Not.Null, game.Enemies[i].Spec.Id);
            }
        }

        [Test]
        public void AnItemIsLookedUpByItsId()
        {
            var shared = Prefab("SharedItem");
            var food = Prefab("CustomFood");
            var look = new Look(item: shared, items: new[] { new LookEntry<GameObject>("food", food) });

            Assert.That(look.ItemPrefab("food"), Is.SameAs(food));
            Assert.That(look.ItemPrefab("coin"), Is.SameAs(shared));
        }

        [Test]
        public void ASetMaterialIsPutOnTheStandInShapes()
        {
            var material = new Material(Shader.Find("Hidden/InternalErrorShader")) { name = "CustomMaterial" };
            _made.Add(material);

            _stage = Stage.Create(Fought(), new Look(material: material));

            Assert.That(_stage.Ground.Find(Stage.BodyName).GetComponent<MeshRenderer>().sharedMaterial, Is.SameAs(material));
            Assert.That(_stage.Player.Find(Stage.BodyName).GetComponent<MeshRenderer>().sharedMaterial, Is.SameAs(material));
        }

        [Test]
        public void ADestroyedPrefabCountsAsEmpty()
        {
            var player = Prefab("GonePlayer");
            var look = new Look(player: player);
            Object.DestroyImmediate(player);

            _stage = Stage.Create(Fought(), look);

            Assert.That(look.Player.IsSet, Is.False);
            AssertStandIn(_stage.Player.Find(Stage.BodyName), null);
        }

        [Test]
        public void ThePiecesStandWhereTheGamePutsThem()
        {
            var game = Fought();

            _stage = Stage.Create(game, new Look());

            var fighter = game.PlayerFighter;
            Assert.That(_stage.Player.localPosition, Is.EqualTo(new Vector3(fighter.X, fighter.Y, fighter.Z)));
            var enemy = game.Brawl.Fighters[game.Enemies[0].Fighter];
            Assert.That(_stage.Enemy(0).localPosition, Is.EqualTo(new Vector3(enemy.X, enemy.Y, enemy.Z)));
            Assert.That(_stage.Props[0].localPosition, Is.EqualTo(new Vector3(game.Props[0].Spec.X, 0f, game.Props[0].Spec.Z)));
            var stage = game.Stage;
            Assert.That(_stage.Ground.localScale.x, Is.EqualTo(stage.Right - stage.Left));
            Assert.That(_stage.Ground.localPosition.x, Is.EqualTo((stage.Left + stage.Right) / 2f));
        }

        [Test]
        public void AFighterFacingLeftIsTurnedAroundAndAFallenOneLiesDown()
        {
            Assert.That(Stage.Facing(1), Is.EqualTo(Quaternion.identity));
            Assert.That(Quaternion.Angle(Stage.Facing(-1), Quaternion.Euler(0f, 180f, 0f)), Is.LessThan(0.01f));
            var view = ViewSpec.Default;
            Assert.That(Stage.Pose(FighterState.Idle, 1, view), Is.EqualTo(Quaternion.identity));

            // 右を向いて倒れると、頭 (上) が左 (-X) へ倒れる。
            var up = Stage.Pose(FighterState.Down, 1, view) * Vector3.up;
            Assert.That(up.x, Is.EqualTo(-1f).Within(1e-4f));
            Assert.That(up.y, Is.EqualTo(0f).Within(1e-4f));
            var upLeft = Stage.Pose(FighterState.Defeated, -1, view) * Vector3.up;
            Assert.That(upLeft.x, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(Quaternion.Angle(Stage.Pose(FighterState.Launched, 1, view), Quaternion.identity), Is.EqualTo(ViewSpec.DefaultLaunchedTilt).Within(0.01f));
        }

        [Test]
        public void TheTiltsComeFromTheView()
        {
            var view = new ViewSpec(downTilt: 60f, launchedTilt: 20f);

            Assert.That(Quaternion.Angle(Stage.Pose(FighterState.Down, 1, view), Quaternion.identity), Is.EqualTo(60f).Within(0.01f));
            Assert.That(Quaternion.Angle(Stage.Pose(FighterState.Launched, -1, view), Stage.Facing(-1)), Is.EqualTo(20f).Within(0.01f));
            Assert.Throws<System.ArgumentNullException>(() => Stage.Pose(FighterState.Down, 1, null));

            var game = Fought();
            _stage = Stage.Create(game, new Look(), view);
            Assert.That(_stage.View, Is.SameAs(view));
        }

        [Test]
        public void TheGroundBackdropAndPropSizesComeFromTheView()
        {
            var game = Fought();
            var view = new ViewSpec(groundThickness: 0.4f, groundFront: 2f, backdropGap: 1f, backdropHeight: 6f, propSize: 1.5f);

            _stage = Stage.Create(game, new Look(), view);

            var lane = game.Content.Tuning.LaneDepth;
            Assert.That(_stage.Ground.localScale.y, Is.EqualTo(0.4f));
            Assert.That(_stage.Ground.localScale.z, Is.EqualTo(lane + 2f + 1f).Within(1e-4f));
            Assert.That(_stage.Ground.localPosition.y, Is.EqualTo(-0.2f).Within(1e-4f));
            Assert.That(_stage.Backdrop.localScale.y, Is.EqualTo(6f));
            Assert.That(_stage.Backdrop.localPosition.y, Is.EqualTo(3f));
            Assert.That(_stage.Backdrop.localPosition.z, Is.EqualTo(lane + 1f + (Stage.BackdropThickness / 2f)).Within(1e-4f));
            Assert.That(_stage.Props[0].Find(Stage.BodyName).localScale, Is.EqualTo(new Vector3(1.5f, 1.5f, 1.5f)));
        }

        [Test]
        public void TheStandInColorTellsTheState()
        {
            Assert.That(Stage.Tint(FighterState.Idle, Stage.PlayerColor), Is.EqualTo(Stage.PlayerColor));
            Assert.That(Stage.Tint(FighterState.Walking, Stage.EnemyColor), Is.EqualTo(Stage.EnemyColor));
            Assert.That(Stage.Tint(FighterState.Attacking, Stage.PlayerColor), Is.EqualTo(Stage.AttackColor));
            Assert.That(Stage.Tint(FighterState.Hitstun, Stage.PlayerColor), Is.EqualTo(Stage.HurtColor));
            Assert.That(Stage.Tint(FighterState.Held, Stage.EnemyColor), Is.EqualTo(Stage.HeldColor));
            Assert.That(Stage.Tint(FighterState.GettingUp, Stage.EnemyColor), Is.EqualTo(Stage.RecoverColor));
        }

        [Test]
        public void AFlipbookInTheSwappedInBodyPlaysTheClipOfTheState()
        {
            var light = MoveCatalog.Default.Light.Id;
            var view = new ViewSpec(flipbook: new FlipbookStateMap(
                new[]
                {
                    new FlipbookStateClip(FighterClips.IdleKey, "stand"),
                    new FlipbookStateClip(FighterClips.AttackKey, "punch"),
                    new FlipbookStateClip(FighterClips.AttackKeyFor(light), "jab"),
                }));
            var player = FlipbookPrefab("FlipbookPlayer", "stand", "punch", "jab");
            var game = new Game(Content.Default, StageCatalog.Default.Stages[0].Id, new HitStop(HitStopSpec.Default, new TimeScaleArbitration()), SlowMotion.On, false);
            var events = new List<GameEvent>();
            game.Step(InputFrame.None, events);

            _stage = Stage.Create(game, new Look(player: player), view);

            Assert.That(_stage.PlayerFlipbook, Is.Not.Null);
            Assert.That(game.PlayerFighter.State, Is.EqualTo(FighterState.Idle));
            Assert.That(_stage.PlayerFlipbook.ClipId, Is.EqualTo("stand"));

            game.Step(new InputFrame(0f, 0f, attack: true), events);
            _stage.Sync(game);

            Assert.That(game.PlayerFighter.State, Is.EqualTo(FighterState.Attacking));
            Assert.That(game.PlayerFighter.Move.Id, Is.EqualTo(light));
            Assert.That(_stage.PlayerFlipbook.ClipId, Is.EqualTo("jab"), "an attack plays the clip of its move");
        }

        [Test]
        public void AStandInShapeOrABodyWithoutAFlipbookHasNoFlipbook()
        {
            var game = Fought();

            _stage = Stage.Create(game, new Look(enemy: Prefab("PlainEnemy")));

            Assert.That(_stage.PlayerFlipbook, Is.Null);
            Assert.That(_stage.EnemyFlipbook(0), Is.Null);
            Assert.That(_stage.EnemyFlipbook(-1), Is.Null);
            Assert.That(_stage.EnemyFlipbook(_stage.EnemyCount), Is.Null);
        }

        [Test]
        public void WithoutAFacingTheBarIsKeptLevelWithTheWorld()
        {
            var game = Fought();
            _stage = Stage.Create(game, new Look());
            var bar = _stage.Player.Find(Stage.BarName);
            bar.rotation = Quaternion.Euler(30f, 40f, 0f);

            _stage.Sync(game);

            Assert.That(Quaternion.Angle(bar.rotation, Quaternion.identity), Is.LessThan(0.01f));
            Assert.That(bar.GetComponent<FaceCamera>(), Is.Null);
        }

        [Test]
        public void WithAFacingTheBarIsLeftToFaceCamera()
        {
            var game = Fought();
            var view = new ViewSpec(healthBar: new HealthBarSpec(facing: CameraFacing.YAxis));
            _stage = Stage.Create(game, new Look(), view);
            var bar = _stage.Player.Find(Stage.BarName);
            var turned = Quaternion.Euler(30f, 40f, 0f);
            bar.rotation = turned;

            _stage.Sync(game);

            Assert.That(Quaternion.Angle(bar.rotation, turned), Is.LessThan(0.01f), "the bar is not turned back each frame");
            Assert.That(bar.GetComponent<FaceCamera>().Facing, Is.EqualTo(CameraFacing.YAxis));
        }

        [Test]
        public void ABrokenPropIsHiddenAndItsDropAppears()
        {
            // 自機のすぐ右に物を置き、敵のいない最初の区画で殴る。
            var stages = new StageCatalog(
                new[]
                {
                    new StageSpec(
                        "test",
                        new[]
                        {
                            new SectionSpec("open", 6f, new WaveSpec[0], new[] { new PropSpec(StageSpec.DefaultPlayerX + 0.6f, StageSpec.DefaultPlayerZ, drop: "food") }),
                            new SectionSpec("end", 12f, new[] { new WaveSpec(new[] { new SpawnSpec("boss", 11f, 1.5f, true) }) }),
                        }),
                },
                StageCatalog.Default.Items);
            var content = new Content(Tuning.Default, MoveCatalog.Default, EnemyCatalog.Default, stages);
            var game = new Game(content, "test", new HitStop(HitStopSpec.Default, new TimeScaleArbitration()), SlowMotion.On, false);
            var events = new List<GameEvent>();
            game.Step(InputFrame.None, events);
            _stage = Stage.Create(game, new Look());
            Assert.That(_stage.Props[0].gameObject.activeSelf, Is.True);

            game.Step(new InputFrame(0f, 0f, attack: true), events);
            for (var i = 0; i < 20; i++)
            {
                game.Step(InputFrame.None, events);
            }

            Assert.That(game.Props[0].IsBroken, Is.True);
            _stage.Sync(game);

            Assert.That(_stage.Props[0].gameObject.activeSelf, Is.False);
            Assert.That(_stage.Pickups, Has.Count.EqualTo(1));
            Assert.That(_stage.Pickups[0].gameObject.activeSelf, Is.True, "the dropped food lies out of the player's reach");
            Assert.That(_stage.Pickups[0].localPosition, Is.EqualTo(new Vector3(game.Pickups[0].X, 0f, game.Pickups[0].Z)));
            AssertStandIn(_stage.Pickups[0].Find(Stage.BodyName), Stage.ItemColor);
        }

        // 最初の区画に入り、最初の波を出させた Game。
        private static Game Fought()
        {
            var game = new Game(Content.Default, StageCatalog.Default.Stages[0].Id, new HitStop(HitStopSpec.Default, new TimeScaleArbitration()), SlowMotion.On, false);
            game.Step(InputFrame.None, new List<GameEvent>());
            return game;
        }

        private GameObject Prefab(string name)
        {
            var prefab = new GameObject(name);
            new GameObject(MarkerName + name).transform.SetParent(prefab.transform, false);
            _made.Add(prefab);
            return prefab;
        }

        // 絵を替える SpriteRenderer を子に置き、Stage が体の下から探せることも確かめる。
        private GameObject FlipbookPrefab(string name, params string[] clipIds)
        {
            var prefab = new GameObject(name);
            _made.Add(prefab);
            var sprite = new GameObject(MarkerName + name);
            sprite.transform.SetParent(prefab.transform, false);
            var renderer = sprite.AddComponent<SpriteRenderer>();
            var flipbook = sprite.AddComponent<SpriteFlipbook>();
            flipbook.Renderer = renderer;
            foreach (var clipId in clipIds)
            {
                var texture = new Texture2D(2, 2);
                _made.Add(texture);
                var frame = Sprite.Create(texture, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f));
                frame.name = clipId;
                _made.Add(frame);
                flipbook.SetFrames(clipId, new[] { frame });
            }

            return prefab;
        }

        private static void AssertStandIn(Transform body, Color? color)
        {
            Assert.That(body, Is.Not.Null);
            var tint = body.GetComponent<StandInTint>();
            Assert.That(tint, Is.Not.Null, body.parent.name);
            if (color.HasValue)
            {
                Assert.That(tint.Color, Is.EqualTo(color.Value), body.parent.name);
            }

            Assert.That(body.childCount, Is.Zero, body.parent.name + " is not a copy of a prefab");
        }

        private static void AssertSwappedIn(Transform body)
        {
            Assert.That(body, Is.Not.Null);
            Assert.That(body.GetComponent<StandInTint>(), Is.Null, body.parent.name);
            Assert.That(body.childCount, Is.EqualTo(1), body.parent.name + " is a copy of the set prefab");
            Assert.That(body.GetChild(0).name, Does.StartWith(MarkerName), body.parent.name);
        }
    }
}
