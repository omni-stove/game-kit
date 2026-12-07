using System;
using GameKit.Runtime;
using NUnit.Framework;
using Rts.Runtime;
using UnityEngine;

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
