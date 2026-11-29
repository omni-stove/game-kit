using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Runtime;
using Shooter.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    // Edit Mode では Start/Update が走らないので、Bot の口 (BeginHold) と Tick・Advance を直接呼ぶ。
    public sealed class CoopDoorDefinitionTests
    {
        private readonly List<Object> _created = new List<Object>();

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
        }

        [Test]
        public void ANewDefinitionHasTheDoorDefaults()
        {
            var definition = CreateDefinition("Defaults");

            Assert.That(definition.OpenOffset, Is.EqualTo(CoopDoor.DefaultOpenOffset));
            Assert.That(definition.OpenSeconds, Is.EqualTo(CoopDoor.DefaultOpenSeconds));
            Assert.DoesNotThrow(() => definition.Validate());
        }

        [Test]
        public void AnInvalidDefinitionNamesTheAsset()
        {
            var definition = CreateDefinition("BrokenVault");

            definition.OpenSeconds = -1f;
            Assert.That(Assert.Throws<InvalidOperationException>(() => definition.Validate()).Message, Does.Contain("BrokenVault"));

            definition.OpenSeconds = float.PositiveInfinity;
            Assert.Throws<InvalidOperationException>(() => definition.Validate());

            definition.OpenSeconds = 1f;
            definition.OpenOffset = new Vector3(float.NaN, 0f, 0f);
            Assert.That(Assert.Throws<InvalidOperationException>(() => definition.Validate()).Message, Does.Contain("BrokenVault"));
        }

        [Test]
        public void TheDoorOpensByTheDefinitionInsteadOfItsOwnValues()
        {
            var interactable = CreateArea("CoopArea", 1, 0f);
            var definition = CreateDefinition("SideDoor");
            definition.OpenOffset = new Vector3(2f, 0f, 0f);
            definition.OpenSeconds = 2f;
            var door = CreateDoor(interactable, definition);
            var panel = door.Panel;
            door.OpenOffset = new Vector3(0f, 3f, 0f);
            door.OpenSeconds = 1f;
            Assert.That(door.Bind(), Is.True);
            Assert.That(door.OpenOffset, Is.EqualTo(new Vector3(2f, 0f, 0f)), "the door reports the value it opens by");
            Assert.That(door.OpenSeconds, Is.EqualTo(2f));

            interactable.BeginHold(CreateBot("Bot"));
            interactable.Tick(0f);
            Assert.That(door.IsOpening, Is.True);

            door.Advance(1f);
            Assert.That(door.IsOpen, Is.False, "the definition's 2 seconds, not the door's 1 second");
            Assert.That(panel.localPosition, Is.EqualTo(new Vector3(1f, 0f, 0f)));

            door.Advance(1f);
            Assert.That(door.IsOpen, Is.True);
            Assert.That(panel.localPosition, Is.EqualTo(new Vector3(2f, 0f, 0f)));
        }

        [Test]
        public void TheDoorUsesItsOwnValuesWithoutADefinition()
        {
            var interactable = CreateArea("CoopArea", 2, 1f);
            var door = CreateDoor(interactable, null);
            door.OpenOffset = new Vector3(0f, 3f, 0f);
            door.OpenSeconds = 0f;
            Assert.That(door.Bind(), Is.True);
            Assert.That(door.Definition, Is.Null);

            Assert.That(door.Open(), Is.True);
            Assert.That(door.Panel.localPosition, Is.EqualTo(new Vector3(0f, 3f, 0f)));
        }

        [Test]
        public void ADoorBehindAnInvalidDefinitionRefusesToBindAndOpen()
        {
            var interactable = CreateArea("CoopArea", 2, 1f);
            var definition = CreateDefinition("BrokenDoor");
            definition.OpenSeconds = -1f;
            var door = CreateDoor(interactable, definition);

            LogAssert.Expect(LogType.Error, new Regex(Regex.Escape(CoopDoor.LogTag) + ".*CoopArea.*BrokenDoor"));
            Assert.That(door.Bind(), Is.False);

            LogAssert.Expect(LogType.Error, new Regex(Regex.Escape(CoopDoor.LogTag) + ".*CoopArea.*BrokenDoor"));
            Assert.That(door.Open(), Is.False);
            Assert.That(door.IsOpening, Is.False);
            Assert.That(door.Panel.localPosition, Is.EqualTo(Vector3.zero));
        }

        private CoopDoorDefinition CreateDefinition(string definitionName)
        {
            var definition = ScriptableObject.CreateInstance<CoopDoorDefinition>();
            definition.name = definitionName;
            return Track(definition);
        }

        private GroupHoldInteractable CreateArea(string areaName, int requiredCount, float holdSeconds)
        {
            var area = Track(new GameObject(areaName));
            var trigger = area.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(4f, 2.5f, 4f);
            trigger.center = new Vector3(0f, 1.25f, 0f);
            var interactable = area.AddComponent<GroupHoldInteractable>();
            interactable.Configure(new GroupHoldSpec(requiredCount, holdSeconds));
            Physics.SyncTransforms();
            return interactable;
        }

        // Definition の欄を SerializedObject で書くのは、Inspector で配線したときと同じ欄の名前で読まれることを確かめるため。
        private CoopDoor CreateDoor(GroupHoldInteractable interactable, CoopDoorDefinition definition)
        {
            var door = interactable.gameObject.AddComponent<CoopDoor>();
            door.Panel = Track(new GameObject("DoorPanel")).transform;
            if (definition != null)
            {
                var serialized = new SerializedObject(door);
                serialized.FindProperty("_definition").objectReferenceValue = definition;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(door.Definition, Is.SameAs(definition));
            }

            return door;
        }

        private GameObject CreateBot(string botName)
        {
            var bot = Track(new GameObject(botName));
            bot.transform.position = Vector3.zero;
            Physics.SyncTransforms();
            return bot;
        }

        private T Track<T>(T obj)
            where T : Object
        {
            _created.Add(obj);
            return obj;
        }
    }
}
