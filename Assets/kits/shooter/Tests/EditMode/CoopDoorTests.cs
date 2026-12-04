using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Runtime;
using Shooter.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    // 押す人数と秒数の数え方は core の GroupHoldInteractableTests で確かめるので、ここでは扉と、shooter のプレイヤーで押す口を確かめる。
    // Edit Mode では Start/Update/OnTrigger* が走らず入力も読まないので、Bot の口 (BeginHold/EndHold) と Tick・UpdateClaim を直接呼ぶ。
    public sealed class CoopDoorTests
    {
        private const float HoldSeconds = 1f;

        private readonly List<Object> _created = new List<Object>();
        private GroupHoldInteractable _interactable;
        private PlayerGroupHoldPresser _presser;
        private GameObject _botA;
        private GameObject _botB;

        [SetUp]
        public void SetUp()
        {
            KeySharing.Reset();
            var area = Track(new GameObject("CoopArea"));
            var trigger = area.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(4f, 2.5f, 4f);
            trigger.center = new Vector3(0f, 1.25f, 0f);

            _interactable = area.AddComponent<GroupHoldInteractable>();
            _interactable.Configure(new GroupHoldSpec(2, HoldSeconds));
            _presser = area.AddComponent<PlayerGroupHoldPresser>();

            _botA = CreateBot("BotA", new Vector3(-1f, 0f, 0f));
            _botB = CreateBot("BotB", new Vector3(1f, 0f, 0f));
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            for (var i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null)
                {
                    Object.DestroyImmediate(_created[i]);
                }
            }

            _created.Clear();
            KeySharing.Reset();
        }

        [Test]
        public void TheDoorLogsWithTheTagOfTheGroupHold()
        {
            Assert.That(CoopDoor.LogTag, Is.EqualTo(GroupHoldLog.Tag));
            Assert.That(PlayerGroupHoldPresser.DefaultPlayerTag, Is.EqualTo(GameBootstrap.PlayerTag));
        }

        [Test]
        public void OnlyAColliderWithThePlayerTagIsAPresser()
        {
            var player = Track(GameObject.CreatePrimitive(PrimitiveType.Capsule));
            player.tag = PlayerGroupHoldPresser.DefaultPlayerTag;
            var untagged = Track(GameObject.CreatePrimitive(PrimitiveType.Capsule));

            Assert.That(_interactable.HandleEnter(untagged.GetComponent<Collider>()), Is.False, "a collider without the player tag does not use this terminal's key");
            Assert.That(_interactable.OffersInteract, Is.False);

            Assert.That(_interactable.HandleEnter(player.GetComponent<Collider>()), Is.True);
            Assert.That(_interactable.OffersInteract, Is.True);

            _interactable.HandleExit(player.GetComponent<Collider>());
            Assert.That(_interactable.OffersInteract, Is.False);
        }

        [Test]
        public void ThePresserIsTheBodyThatOwnsTheCollider()
        {
            var body = Track(new GameObject("PlayerBody"));
            body.AddComponent<Rigidbody>().isKinematic = true;
            var part = Track(new GameObject("PlayerPart"));
            part.transform.SetParent(body.transform, false);
            part.AddComponent<SphereCollider>();
            part.tag = PlayerGroupHoldPresser.DefaultPlayerTag;

            Assert.That(_presser.TryResolvePresser(part.GetComponent<Collider>(), out var presser), Is.True);
            Assert.That(presser, Is.SameAs(body), "two colliders of one player count as one presser");
        }

        [Test]
        public void AnEmptyPlayerTagResolvesNoPresser()
        {
            var player = Track(GameObject.CreatePrimitive(PrimitiveType.Capsule));
            player.tag = PlayerGroupHoldPresser.DefaultPlayerTag;
            _presser.PlayerTag = string.Empty;

            Assert.That(_presser.TryResolvePresser(player.GetComponent<Collider>(), out var presser), Is.False);
            Assert.That(presser, Is.Null);
            Assert.That(_presser.TryResolvePresser(null, out _), Is.False);
        }

        [Test]
        public void ThePresserClaimsTheInteractKeyOnlyWhileAPlayerIsInside()
        {
            var player = Track(GameObject.CreatePrimitive(PrimitiveType.Capsule));
            player.tag = PlayerGroupHoldPresser.DefaultPlayerTag;

            _presser.UpdateClaim();
            Assert.That(KeySharing.IsClaimed(InputActionPaths.Interact), Is.False);

            _interactable.HandleEnter(player.GetComponent<Collider>());
            _presser.UpdateClaim();
            Assert.That(_presser.ClaimsInteract, Is.True);
            Assert.That(KeySharing.IsClaimed(InputActionPaths.Interact), Is.True, "melee and reload on the same key yield while a player can press this");

            _interactable.HandleExit(player.GetComponent<Collider>());
            _presser.UpdateClaim();
            Assert.That(_presser.ClaimsInteract, Is.False);
            Assert.That(KeySharing.IsClaimed(InputActionPaths.Interact), Is.False);
        }

        [Test]
        public void ThePresserLetsTheKeyGoOnceCompletedOrDisabled()
        {
            var player = Track(GameObject.CreatePrimitive(PrimitiveType.Capsule));
            player.tag = PlayerGroupHoldPresser.DefaultPlayerTag;
            _interactable.HandleEnter(player.GetComponent<Collider>());
            _presser.UpdateClaim();
            Assert.That(KeySharing.IsClaimed(InputActionPaths.Interact), Is.True);

            _interactable.enabled = false;
            _presser.UpdateClaim();
            Assert.That(KeySharing.IsClaimed(InputActionPaths.Interact), Is.False, "a disabled one cannot be pressed");

            _interactable.enabled = true;
            _presser.UpdateClaim();
            Assert.That(KeySharing.IsClaimed(InputActionPaths.Interact), Is.True);

            _interactable.BeginHold(_botA);
            _interactable.BeginHold(_botB);
            _interactable.Tick(HoldSeconds);
            Assert.That(_interactable.IsCompleted, Is.True);
            _presser.UpdateClaim();
            Assert.That(KeySharing.IsClaimed(InputActionPaths.Interact), Is.False, "a completed one no longer takes the key");
        }

        [Test]
        public void AHolderReachesForTheDoorsGripPointOnlyWhileHolding()
        {
            var grip = Track(new GameObject("Grip")).AddComponent<HandGripPoint>();
            grip.transform.SetParent(_interactable.transform, false);
            grip.transform.localPosition = new Vector3(0f, 1f, 0.5f);
            var reachA = _botA.AddComponent<CharacterReach>();
            var reachB = _botB.AddComponent<CharacterReach>();

            _presser.UpdateReach();
            Assert.That(IsReaching(reachA, grip), Is.False, "nobody holds yet");

            _interactable.BeginHold(_botA);
            Assert.That(_interactable.IsHeldBy(_botA), Is.True);
            _presser.UpdateReach();
            Assert.That(IsReaching(reachA, grip), Is.True);
            Assert.That(IsReaching(reachB, grip), Is.False, "only the one who holds reaches");

            reachA.Tick(10f);
            Assert.That(IsReaching(reachA, grip), Is.True, "the hand stays while holding");

            _interactable.EndHold(_botA);
            _presser.UpdateReach();
            Assert.That(IsReaching(reachA, grip), Is.False, "letting go takes the hand back");

            _interactable.BeginHold(_botA);
            _interactable.BeginHold(_botB);
            _presser.UpdateReach();
            Assert.That(IsReaching(reachA, grip) && IsReaching(reachB, grip), Is.True);
            _interactable.Tick(HoldSeconds);
            Assert.That(_interactable.IsCompleted, Is.True);
            _presser.UpdateReach();
            Assert.That(IsReaching(reachA, grip) || IsReaching(reachB, grip), Is.False, "the hands leave once the door is done");
        }

        [Test]
        public void ADoorWithoutAGripPointTakesNoHandAndHoldingIsUnchanged()
        {
            var reach = _botA.AddComponent<CharacterReach>();

            Assert.That(_interactable.BeginHold(_botA), Is.True);
            _presser.UpdateReach();

            Assert.That(reach.IsReaching(true) || reach.IsReaching(false), Is.False);
            _interactable.Tick(0f);
            Assert.That(_interactable.HoldingCount, Is.EqualTo(1));
        }

        [Test]
        public void TheGripPointsHandLeavesWhenThePresserIsDisabled()
        {
            var grip = Track(new GameObject("Grip")).AddComponent<HandGripPoint>();
            grip.transform.SetParent(_interactable.transform, false);
            var reach = _botA.AddComponent<CharacterReach>();
            _interactable.BeginHold(_botA);
            _presser.UpdateReach();
            Assert.That(IsReaching(reach, grip), Is.True);

            _interactable.enabled = false;
            _presser.UpdateReach();
            Assert.That(IsReaching(reach, grip), Is.False, "a disabled door is not held");
        }

        [Test]
        public void TheDoorOpensWhenTwoHoldersComplete()
        {
            var door = _interactable.gameObject.AddComponent<CoopDoor>();
            var panel = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            panel.name = "DoorPanel";
            panel.transform.localPosition = new Vector3(0f, 1.5f, 3f);
            door.Panel = panel.transform;
            door.OpenOffset = new Vector3(0f, 3f, 0f);
            door.OpenSeconds = 1f;
            Assert.That(door.Bind(), Is.True);
            Assert.That(door.Interactable, Is.SameAs(_interactable), "an empty Interactable binds to the one on the same GameObject");

            _interactable.BeginHold(_botA);
            _interactable.Tick(HoldSeconds);
            Assert.That(door.IsOpening, Is.False, "one holder alone does not open the door");

            ExpectDoor("door 'CoopArea' opening");
            ExpectDoor("door 'CoopArea' opened");

            _interactable.BeginHold(_botB);
            _interactable.Tick(HoldSeconds);
            Assert.That(door.IsOpening, Is.True);
            Assert.That(door.IsOpen, Is.False);

            door.Advance(0.5f);
            Assert.That(panel.transform.localPosition.y, Is.EqualTo(3f).Within(1e-4f));

            door.Advance(0.5f);
            Assert.That(door.IsOpen, Is.True);
            Assert.That(panel.transform.localPosition, Is.EqualTo(new Vector3(0f, 4.5f, 3f)));
            Assert.That(door.Open(), Is.False, "opening twice does nothing");
        }

        [Test]
        public void TheDoorFollowsTheCountAndSecondsOfTheGroupHoldDefinition()
        {
            var definition = Track(ScriptableObject.CreateInstance<GroupHoldDefinition>());
            definition.name = "Solo";
            definition.RequiredCount = 1;
            definition.HoldSeconds = 0f;
            _interactable.Configure(definition);
            var door = _interactable.gameObject.AddComponent<CoopDoor>();
            door.Panel = Track(new GameObject("DoorPanel")).transform;
            door.OpenSeconds = 0f;
            Assert.That(door.Bind(), Is.True);

            _interactable.BeginHold(_botA);
            _interactable.Tick(0f);

            Assert.That(door.IsOpen, Is.True, "one holder is enough for the definition");
        }

        [Test]
        public void TheDoorWithoutAPanelRefusesToBind()
        {
            var door = _interactable.gameObject.AddComponent<CoopDoor>();
            LogAssert.Expect(LogType.Error, new Regex(Regex.Escape(CoopDoor.LogTag) + ".*Panel"));

            Assert.That(door.Bind(), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => door.OpenSeconds = -1f);
        }

        [Test]
        public void TheDoorWithoutAGroupHoldRefusesToBind()
        {
            var door = Track(new GameObject("LoneDoor")).AddComponent<CoopDoor>();
            door.Panel = Track(new GameObject("DoorPanel")).transform;
            LogAssert.Expect(LogType.Error, new Regex(Regex.Escape(CoopDoor.LogTag) + ".*LoneDoor.*" + nameof(GroupHoldInteractable)));

            Assert.That(door.Bind(), Is.False);
        }

        [Test]
        public void TheDoorWithZeroSecondsOpensAtOnce()
        {
            var door = _interactable.gameObject.AddComponent<CoopDoor>();
            var panel = Track(new GameObject("DoorPanel"));
            door.Panel = panel.transform;
            door.OpenOffset = Vector3.up;
            door.OpenSeconds = 0f;

            Assert.That(door.Open(), Is.True);
            Assert.That(door.IsOpen, Is.True);
            Assert.That(panel.transform.localPosition, Is.EqualTo(Vector3.up));
        }

        private GameObject CreateBot(string botName, Vector3 position)
        {
            var bot = Track(new GameObject(botName));
            bot.transform.position = position;
            return bot;
        }

        private static bool IsReaching(CharacterReach reach, HandGripPoint point)
        {
            return reach.PointOf(true) == point || reach.PointOf(false) == point;
        }

        private static void ExpectDoor(string message)
        {
            LogAssert.Expect(LogType.Log, new Regex("^" + Regex.Escape(CoopDoor.LogTag + " " + message) + "$"));
        }

        private T Track<T>(T obj)
            where T : Object
        {
            _created.Add(obj);
            return obj;
        }
    }
}
