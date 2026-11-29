using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TopDown.Core;
using TopDown.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TopDown.Tests
{
    public sealed class TopDownResourcesTests
    {
        private static readonly string[] _contentPaths =
        {
            TopDownResources.TuningPath,
            TopDownResources.StaminaPath,
            TopDownResources.EnemiesPath,
            TopDownResources.BehaviorsPath,
            TopDownResources.RoomsPath,
        };

        private TextAsset _tuning;

        [TearDown]
        public void TearDown()
        {
            if (_tuning != null)
            {
                Object.DestroyImmediate(_tuning);
            }
        }

        [Test]
        public void EveryPathIsADistinctFileInTheKitFolder()
        {
            var paths = _contentPaths.Append(TopDownResources.InputActionsPath).ToArray();

            Assert.That(paths, Is.Unique);
            foreach (var path in paths)
            {
                Assert.That(path, Does.StartWith(TopDownResources.Folder + "/"));
                Assert.That(path, Does.Not.EndWith(".json"), "Resources.Load takes the path without its extension");
            }
        }

        [Test]
        public void WithNoReferenceTheKitJsonIsReadFromResources()
        {
            var problems = new List<string>();

            var content = TopDownBootstrap.LoadContentFromResources(problems);

            Assert.That(problems, Is.Empty);
            var tuning = Resources.Load<TextAsset>(TopDownResources.TuningPath);
            Assert.That(content.Spec.MoveSpeed, Is.EqualTo(TopDownSpecJson.Parse(tuning.text, tuning.name).MoveSpeed));
            Assert.That(content.Layout.Rooms.Count, Is.EqualTo(3), "rooms.json has entry, hall and den");
            Assert.That(content.Layout.Rooms[0].Id, Is.EqualTo("entry"));
        }

        [Test]
        public void AMissingFileIsNamedByItsResourcesPathAndFallsBackToTheDefaults()
        {
            var problems = new List<string>();

            var content = TopDownBootstrap.LoadContent(null, null, null, null, null, problems);

            Assert.That(problems, Is.EqualTo(_contentPaths.Select(p => TopDownLog.SourceMissing("Resources/" + p + ".json"))));
            Assert.That(content.Spec.MoveSpeed, Is.EqualTo(TopDownSpec.DefaultMoveSpeed));
            Assert.That(content.Layout.Rooms.Count, Is.EqualTo(TopDownLayoutSpec.DefaultRooms.Count));
        }

        [Test]
        public void ASetReferenceIsReadInsteadOfItsResourcesPath()
        {
            _tuning = new TextAsset("{ \"moveSpeed\": 9.5 }") { name = "custom-tuning" };
            var problems = new List<string>();

            var content = TopDownBootstrap.LoadContent(_tuning, null, null, null, null, problems);

            Assert.That(content.Spec.MoveSpeed, Is.EqualTo(9.5f));
            Assert.That(problems, Has.None.Contains(TopDownResources.TuningPath));
            Assert.That(problems, Has.Count.EqualTo(_contentPaths.Length - 1), "the other files are still looked for under Resources");
        }
    }
}
