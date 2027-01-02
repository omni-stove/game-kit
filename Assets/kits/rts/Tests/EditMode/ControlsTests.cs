using System;
using GameKit.Runtime;
using NUnit.Framework;
using Rts.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rts.Tests
{
    public sealed class ControlsTests
    {
        [Test]
        public void TheShippedInputHasEveryAction()
        {
            var json = Resources.Load<TextAsset>(KitDataPaths.PathIn(ResourcePaths.Folder, ResourcePaths.InputActionsFile));
            Assert.That(json, Is.Not.Null);

            var controls = Controls.Load(json.text);
            try
            {
                foreach (var name in Controls.ActionNames)
                {
                    Assert.That(controls.Actions.FindAction(Controls.MapName + "/" + name, false), Is.Not.Null, name);
                }
            }
            finally
            {
                controls.Dispose();
            }
        }

        [Test]
        public void TheActionsCoverTheMouseTheCameraTheOrdersAndNineGroups()
        {
            Assert.That(Controls.ActionNames, Has.Count.EqualTo(15 + Controls.GroupCount));
            Assert.That(Controls.ActionNames, Does.Contain("Group1").And.Contain("Group9"));
            Assert.That(Controls.GroupName(3), Is.EqualTo("Group3"));
            Assert.Throws<ArgumentOutOfRangeException>(() => Controls.GroupName(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Controls.GroupName(10));
        }

        [Test]
        public void AnInputWithoutPauseStillLoads()
        {
            var json = Resources.Load<TextAsset>(KitDataPaths.PathIn(ResourcePaths.Folder, ResourcePaths.InputActionsFile));
            var actions = Controls.Parse(json.text);
            try
            {
                actions.FindActionMap(Controls.MapName, true).FindAction(Controls.PauseAction, true).RemoveAction();
                var controls = Controls.Load(actions.ToJson());
                try
                {
                    Assert.That(controls.Pause, Is.Null);
                    Assert.That(controls.Actions.FindAction(Controls.MapName + "/" + Controls.CancelAction, false), Is.Not.Null);
                }
                finally
                {
                    controls.Dispose();
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(actions);
            }
        }

        [Test]
        public void AMapWithoutAnActionIsRefused()
        {
            const string json = "{ \"maps\": [ { \"name\": \"Rts\", \"actions\": [ { \"name\": \"Point\", \"type\": \"PassThrough\" } ], \"bindings\": [] } ] }";

            Assert.Throws<ArgumentException>(() => Controls.Load(json));
        }

        [Test]
        public void UnreadableJsonIsAFormatError()
        {
            Assert.Throws<FormatException>(() => Controls.Load("{ not json"));
        }
    }
}
