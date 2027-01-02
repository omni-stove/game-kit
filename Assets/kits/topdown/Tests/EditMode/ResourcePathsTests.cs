using System.Collections.Generic;
using System.Linq;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using TopDown.Core;
using TopDown.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TopDown.Tests
{
    public sealed class ResourcePathsTests
    {
        private static readonly string[] _contentPaths =
        {
            ResourcePaths.TuningPath,
            ResourcePaths.StaminaPath,
            ResourcePaths.EnemiesPath,
            ResourcePaths.BehaviorsPath,
            ResourcePaths.RoomsPath,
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

        private static readonly string[] _presentationPaths =
        {
            ResourcePaths.FeedbackPath,
            ResourcePaths.SoundsPath,
            ResourcePaths.TouchControlsPath,
            ResourcePaths.InputActionsPath,
        };

        [Test]
        public void EveryPathIsADistinctFileInTheKitFolder()
        {
            var paths = _contentPaths.Concat(_presentationPaths).ToArray();

            Assert.That(paths, Is.Unique);
            foreach (var path in paths)
            {
                Assert.That(path, Does.StartWith(ResourcePaths.Folder + "/"));
                Assert.That(path, Does.Not.EndWith(".json"), "Resources.Load takes the path without its extension");
            }
        }

        [Test]
        public void TheFileNamesAreTheLastPartOfEachPath()
        {
            var paths = _contentPaths.Concat(_presentationPaths).ToArray();

            Assert.That(ResourcePaths.FileNames.Select(name => ResourcePaths.Folder + "/" + name), Is.EqualTo(paths));
            Assert.That(ResourcePaths.NewFiles().Names, Is.EqualTo(ResourcePaths.FileNames));
        }

        [Test]
        public void WithNoReferenceTheKitJsonIsReadFromResources()
        {
            var problems = new List<string>();

            var content = Bootstrap.LoadContentFromResources(problems);

            Assert.That(problems, Is.Empty);
            var tuning = Resources.Load<TextAsset>(ResourcePaths.TuningPath);
            Assert.That(content.Spec.MoveSpeed, Is.EqualTo(SpecJson.Parse(tuning.text, tuning.name).MoveSpeed));
            Assert.That(content.Layout.Rooms.Count, Is.EqualTo(3), "rooms.json has entry, hall and den");
            Assert.That(content.Layout.Rooms[0].Id, Is.EqualTo("entry"));
        }

        [Test]
        public void AMissingFileIsNamedByItsResourcesPathAndFallsBackToTheDefaults()
        {
            var problems = new List<string>();

            var content = ContentJson.Read(
                KitDataPaths.Source(null, ResourcePaths.TuningPath),
                KitDataPaths.Source(null, ResourcePaths.StaminaPath),
                KitDataPaths.Source(null, ResourcePaths.EnemiesPath),
                KitDataPaths.Source(null, ResourcePaths.BehaviorsPath),
                KitDataPaths.Source(null, ResourcePaths.RoomsPath),
                problems);

            Assert.That(problems, Is.EqualTo(_contentPaths.Select(p => "[TopDown] no 'Resources/" + p + ".json' was found; using the built-in defaults")));
            Assert.That(problems, Is.EqualTo(_contentPaths.Select(p => ContentLog.SourceMissing(Log.Tag, "Resources/" + p + ".json"))));
            Assert.That(content.Spec.MoveSpeed, Is.EqualTo(Spec.DefaultMoveSpeed));
            Assert.That(content.Layout.Rooms.Count, Is.EqualTo(LayoutSpec.DefaultRooms.Count));
        }

        [Test]
        public void ASetReferenceIsReadInsteadOfItsResourcesPath()
        {
            _tuning = new TextAsset("{ \"moveSpeed\": 9.5 }") { name = "custom-tuning" };
            var problems = new List<string>();

            var content = Bootstrap.LoadContent(ResourcePaths.NewFiles().Set(ResourcePaths.TuningFile, _tuning), problems);

            Assert.That(content.Spec.MoveSpeed, Is.EqualTo(9.5f));
            Assert.That(problems, Is.Empty, "the other files are still read from Resources");
            Assert.That(content.Layout.Rooms[0].Id, Is.EqualTo("entry"));
        }
    }
}
